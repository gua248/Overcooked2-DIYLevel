using BitStream;
using HarmonyLib;
using OC2DIYLevel.Extension;
using System;
using System.Collections.Generic;
using System.Reflection;
using Team17.Online;
using Team17.Online.Multiplayer;
using Team17.Online.Multiplayer.Connection;
using UnityEngine;
using OC2DIYLevel.LevelSetBundles;

namespace OC2DIYLevel.Networking
{
    public static class DIYLevelCommunication
    {
        private static readonly Dictionary<IOnlineMultiplayerSessionUserId, DIYLevelPeerInfo> clients =
            new Dictionary<IOnlineMultiplayerSessionUserId, DIYLevelPeerInfo>();

        // host != null means is client
        private static DIYLevelPeerInfo host;
        private static DIYLevelHandshakeMessage handShakeMessage;
        private static double timeout;
        private static bool dirty;

        // 在插件 Update 中集中通知，避免在收包时重入游戏的消息处理流程。
        public static event Action PlayersChanged;

        public static void Initialize(Version version, Version minCompatibleVersion,
            double timeoutSeconds = 3.0)
        {
            if (!(timeoutSeconds > 0) || double.IsInfinity(timeoutSeconds))
                throw new ArgumentOutOfRangeException("timeoutSeconds");

            ClientUserSystem.usersChanged += MarkDirty;
            handShakeMessage = new DIYLevelHandshakeMessage(version, minCompatibleVersion, DIYLevelHandshakeMessage.HandshakeType.Request);
            timeout = timeoutSeconds;
            ResetServer();
            ResetClient();
        }

        public static void Update()
        {
            if (host != null || clients.Count != 0)
            {
                double now = Time.realtimeSinceStartup;
                if (host != null && host.CheckTimeout(now)) dirty = true;
                foreach (var pair in clients)
                    if (pair.Value.CheckTimeout(now)) dirty = true;
            }

            // 关卡集检查不依赖 PlayersChanged，等待期间即使没有新消息也要处理超时。
            UpdateLevelSetCheck();
            
            if (!dirty) return;
            dirty = false;
            Action handler = PlayersChanged;
            if (handler != null) handler();
        }

        private static void MarkDirty()
        {
            dirty = true;
        }

        public static void RequestHandshake()
        {
            if (host != null || clients.Count == 0) return;

            Server localServer = ServerMessengerPublicizer.get_m_LocalServer();
            if (localServer == null) return;

            var request = MakeHandshake(DIYLevelHandshakeMessage.HandshakeType.Request);
            double deadline = Time.realtimeSinceStartup + timeout;

            // 发送失败可能同步触发 ClientLeft，先复制客机列表。
            foreach (var id in new List<IOnlineMultiplayerSessionUserId>(clients.Keys))
            {
                DIYLevelPeerInfo peer;
                if (!clients.TryGetValue(id, out peer)) continue;
                clients[id] = new DIYLevelPeerInfo(peer.Connection, deadline);
                localServer.SendMessageToClient(id, DIYLevelMessage.GameMessageType, request, true);
            }
            dirty = true;
        }

        public static DIYLevelConnectionStatus GetClientsStatus()
        {
            if (host != null)
                return DIYLevelConnectionStatus.Unknown;

            var result = DIYLevelConnectionStatus.Compatible;

            foreach (var pair in clients)
            {
                var status = pair.Value.Status;

                if (status == DIYLevelConnectionStatus.Pending)
                    return status;
                else if (status != DIYLevelConnectionStatus.Compatible && result == DIYLevelConnectionStatus.Compatible)
                    result = status;
            }

            return result;
        }

        public static DIYLevelPlayerStatusInfo[] GetPlayers()
        {
            var users = ClientUserSystem.m_Users;
            var result = new DIYLevelPlayerStatusInfo[users.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = GetPlayerInfo(i + 1, users._items[i]);
            return result;
        }

        public static bool TryGetPlayerInfo(int playerNumber, out DIYLevelPlayerStatusInfo info)
        {
            var users = ClientUserSystem.m_Users;
            if (playerNumber < 1 || playerNumber > users.Count)
            {
                info = null;
                return false;
            }

            info = GetPlayerInfo(playerNumber, users._items[playerNumber - 1]);
            return true;
        }

        private static DIYLevelPlayerStatusInfo GetPlayerInfo(int number, User user)
        {
            if (user.IsLocal)
                return new DIYLevelPlayerStatusInfo(number, user, handShakeMessage.Version,
                    DIYLevelConnectionStatus.Local);

            DIYLevelPeerInfo peer = user.Machine == User.MachineID.One
                ? host : FindClient(user.Machine);
            if (peer == null)
                return new DIYLevelPlayerStatusInfo(number, user, null, DIYLevelConnectionStatus.Unknown);

            return new DIYLevelPlayerStatusInfo(number, user,
                peer.Handshake == null ? null : peer.Handshake.Version, peer.Status);
        }

        private static DIYLevelPeerInfo FindClient(User.MachineID machine)
        {
            var id = FindClientId(machine);
            return id == null ? null : clients[id];
        }

        public static IOnlineMultiplayerSessionUserId GetPlayerSessionId(int playerNumber)
        {
            var users = ClientUserSystem.m_Users;
            if (playerNumber < 1 || playerNumber > users.Count) return null;
            return FindClientId(users._items[playerNumber - 1].Machine);
        }

        // 同机分屏的副玩家没有 SessionId，按机器找到当前连接的主玩家。
        private static IOnlineMultiplayerSessionUserId FindClientId(User.MachineID machine)
        {
            if (clients.Count == 0) return null;
            var users = ClientUserSystem.m_Users;
            for (int i = 0; i < users.Count; i++)
            {
                User user = users._items[i];
                if (user.Machine == machine && user.SessionId != null && clients.ContainsKey(user.SessionId))
                    return user.SessionId;
            }
            return null;
        }

        public static void JoinedServer(Client client, NetworkConnection connection)
        {
            if (connection == null || connection is LocalLoopbackConnection) return;
            if (host != null && ReferenceEquals(host.Connection, connection)) return;

            ResetServer();

            // 旧版主机不会发送关卡集检查请求，进入新房间时先恢复默认行为。
            DIYLevelAssetBundleManager.selectedLevelSet = null;

            host = new DIYLevelPeerInfo(connection, Time.realtimeSinceStartup + timeout);
            client.SendMessageToServer(DIYLevelMessage.GameMessageType, MakeHandshake(DIYLevelHandshakeMessage.HandshakeType.Request), true);
        }

        public static void ClientJoined(IOnlineMultiplayerSessionUserId id,
            NetworkConnection connection)
        {
            if (id == null || connection == null || connection is LocalLoopbackConnection)
                return;
            DIYLevelPeerInfo existing;
            if (clients.TryGetValue(id, out existing) && ReferenceEquals(existing.Connection, connection))
                return;

            // 如果原游戏已在点击前批准加入，不能沿用原名单的检查结果。
            if (IsCheckingLevelSet) EndLevelSetCheck();
            clients[id] = new DIYLevelPeerInfo(connection, Time.realtimeSinceStartup + timeout);
            dirty = true;
        }

        public static void ClientLeft(IOnlineMultiplayerSessionUserId id, NetworkConnection connection)
        {
            DIYLevelPeerInfo peer;
            if (id == null || !clients.TryGetValue(id, out peer)
                || !ReferenceEquals(peer.Connection, connection)) return;
            clients.Remove(id);
            if (levelSetCheck != null) levelSetCheck.Results.Remove(id);
            dirty = true;
        }

        public static void ResetServer()
        {
            clients.Clear();
            dirty = true;
            EndLevelSetCheck();
        }

        public static void ResetClient(NetworkConnection lostConnection = null)
        {
            if (lostConnection != null && (host == null || !ReferenceEquals(host.Connection, lostConnection)))
                return;
            // 本地主机也会调用 Client.Reset()，只清理客机从远程主机得到的选择。
            if (host != null) DIYLevelAssetBundleManager.selectedLevelSet = null;
            host = null;
            dirty = true;
        }

        private static DIYLevelMessage MakeHandshake(DIYLevelHandshakeMessage.HandshakeType type)
        {
            var payload = type == DIYLevelHandshakeMessage.HandshakeType.Request ? handShakeMessage
                : new DIYLevelHandshakeMessage(handShakeMessage.Version, handShakeMessage.MinCompatibleVersion, type);
            return new DIYLevelMessage(DIYLevelMessageType.Handshake, payload);
        }

        // 仅供 HandleReceivedGameMessage 的原版反序列化失败分支调用。
        public static void Receive(PeerBase receiver, BitStreamReader reader,
            NetworkConnection connection)
        {
            if (connection == null || connection is LocalLoopbackConnection) return;
            try
            {
                Server server = receiver as Server;
                IOnlineMultiplayerSessionUserId sender = connection.GetRemoteSessionUserId();
                DIYLevelPeerInfo peer;
                if (server != null)
                {
                    if (sender == null || !clients.TryGetValue(sender, out peer)) return;
                }
                else
                {
                    if (!(receiver is Client)) return;
                    peer = host;
                }

                // 只接收当前连接的消息。断线重连后即使使用同一用户 ID 也要重新握手。
                if (peer == null || !ReferenceEquals(peer.Connection, connection)) return;

                var message = new DIYLevelMessage();
                if (!message.Deserialise(reader)) return;
                switch (message.Type)
                {
                    case DIYLevelMessageType.Handshake:
                        var handshake = (DIYLevelHandshakeMessage)message.Payload;
                        peer.Accept(handShakeMessage, handshake);
                        dirty = true;

                        // 双方都记录最新的版本信息，只对请求回包。
                        if (handshake.Type == DIYLevelHandshakeMessage.HandshakeType.Request)
                        {
                            var reply = MakeHandshake(DIYLevelHandshakeMessage.HandshakeType.Reply);
                            if (server != null)
                                server.SendMessageToClient(sender, DIYLevelMessage.GameMessageType, reply, true);
                            else
                                ((Client)receiver).SendMessageToServer(DIYLevelMessage.GameMessageType, reply, true);
                        }
                        break;
                    case DIYLevelMessageType.LevelSetCheck:
                        ReceiveLevelSetCheck(receiver, sender, (DIYLevelSetCheckMessage)message.Payload);
                        break;
                }
            }
            catch (Exception exception)
            {
                // 原方法对游戏回调的 try/catch 不覆盖自定义接收分支。
                UnityEngine.Debug.LogException(exception);
            }
        }

        public sealed class LevelSetCheck
        {
            public Guid UID;
            public Guid BaseUID;
            public double Deadline;
            public bool Waiting;
            public readonly Dictionary<IOnlineMultiplayerSessionUserId, DIYLevelSetStatusInfo> Results =
                new Dictionary<IOnlineMultiplayerSessionUserId, DIYLevelSetStatusInfo>();

            public bool AllInstalled
            {
                get
                {
                    foreach (var result in Results.Values)
                        if (result.Status != DIYLevelSetStatus.Installed) return false;
                    return true;
                }
            }

            // 返回 true 表示结果菜单或存档菜单仍打开，继续禁止新客机加入。
            public Func<bool> OnChecked;
            public Action OnEnd;
        }

        public static LevelSetCheck levelSetCheck { get; private set; }

        public static bool BlockNewClients
        {
            get { return levelSetCheck != null; }
        }

        public static bool IsCheckingLevelSet
        {
            get { return levelSetCheck != null && levelSetCheck.Waiting; }
        }

        public static LevelSetMetadata FindLevelSet(Guid uid)
        {
            var infos = DIYLevelAssetBundleManager.levelSetInfos;
            if (infos == null || uid == Guid.Empty) return null;
            string id = uid.ToString();
            return infos.Find(kv => kv.Value != null && kv.Value.uid == id).Value;
        }

        private static DIYLevelSetStatusInfo CheckLocalLevelSet(Guid uid, Guid baseUid)
        {
            // 先查完整个索引，避免先遇到同名旧版本就误判。
            var exact = FindLevelSet(uid);
            // 在回复前保存本地资源。缺失或仅同名时用 null 覆盖上次的选择。
            DIYLevelAssetBundleManager.selectedLevelSet = exact;
            if (exact != null)
                return new DIYLevelSetStatusInfo { Status = DIYLevelSetStatus.Installed, Version = exact.version };

            var infos = DIYLevelAssetBundleManager.levelSetInfos;
            if (infos != null && baseUid != Guid.Empty)
            {
                var versions = new List<string>();
                foreach (var pair in infos)
                {
                    var info = pair.Value;
                    if (info == null || baseUid != new Guid(info.baseUID)) continue;
                    string version = string.IsNullOrEmpty(info.version) ? "N/A" : info.version;
                    if (!versions.Contains(version)) versions.Add(version);
                }
                if (versions.Count != 0)
                    return new DIYLevelSetStatusInfo
                    {
                        Status = DIYLevelSetStatus.DifferentUID,
                        Version = string.Join(" / ", versions.ToArray())
                    };
            }
            return new DIYLevelSetStatusInfo { Status = DIYLevelSetStatus.Missing };
        }

        public static void BeginLevelSetCheck(Guid uid, Guid baseUid, Func<bool> onChecked, Action onEnd)
        {
            if (levelSetCheck != null || GetClientsStatus() != DIYLevelConnectionStatus.Compatible) return;
            levelSetCheck = new LevelSetCheck { OnChecked = onChecked, OnEnd = onEnd };
            RequestLevelSetCheck(uid, baseUid);
        }

        public static void RequestLevelSetCheck(Guid uid, Guid baseUid)
        {
            var check = levelSetCheck;
            if (check == null || check.Waiting) return;
            check.UID = uid;
            check.BaseUID = baseUid;
            check.Results.Clear();
            check.Waiting = true;
            check.Deadline = Time.realtimeSinceStartup + timeout;

            if (clients.Count == 0)
            {
                UpdateLevelSetCheck();
                return;
            }

            Server server = ServerMessengerPublicizer.get_m_LocalServer();

            var request = new DIYLevelMessage(DIYLevelMessageType.LevelSetCheck,
                new DIYLevelSetCheckMessage
                {
                    Type = DIYLevelSetCheckMessage.CheckType.Request,
                    UID = uid,
                    BaseUID = baseUid,
                });

            foreach (var id in new List<IOnlineMultiplayerSessionUserId>(clients.Keys))
            {
                if (!clients.ContainsKey(id)) continue;

                check.Results.Add(id, new DIYLevelSetStatusInfo());
                server.SendMessageToClient(id, DIYLevelMessage.GameMessageType, request, true);
            }
        }

        private static void ReceiveLevelSetCheck(PeerBase receiver, IOnlineMultiplayerSessionUserId sender,
            DIYLevelSetCheckMessage message)
        {
            var client = receiver as Client;
            if (client != null && message.Type == DIYLevelSetCheckMessage.CheckType.Request)
            {
                var reply = new DIYLevelSetCheckMessage
                {
                    Type = DIYLevelSetCheckMessage.CheckType.Reply,
                    UID = message.UID,
                    Result = CheckLocalLevelSet(message.UID, message.BaseUID)
                };
                client.SendMessageToServer(DIYLevelMessage.GameMessageType,
                    new DIYLevelMessage(DIYLevelMessageType.LevelSetCheck, reply), true);
                return;
            }

            if (!(receiver is Server) || message.Type != DIYLevelSetCheckMessage.CheckType.Reply ||
                !IsCheckingLevelSet || levelSetCheck.UID != message.UID ||
                Time.realtimeSinceStartup >= levelSetCheck.Deadline) return;

            DIYLevelSetStatusInfo previous;
            if (levelSetCheck.Results.TryGetValue(sender, out previous) && previous.Status == DIYLevelSetStatus.Pending)
                levelSetCheck.Results[sender] = message.Result;
        }

        private static void UpdateLevelSetCheck()
        {
            if (!IsCheckingLevelSet) return;
            var check = levelSetCheck;
            if (GetClientsStatus() != DIYLevelConnectionStatus.Compatible || check.Results.Count != clients.Count)
            {
                EndLevelSetCheck();
                return;
            }

            foreach (var result in check.Results.Values)
            {
                if (result.Status != DIYLevelSetStatus.Pending) continue;
                if (Time.realtimeSinceStartup < check.Deadline) return;
                result.Status = DIYLevelSetStatus.Timeout;
            }

            check.Waiting = false;
            bool keepOpen = false;
            try
            {
                keepOpen = check.OnChecked();
            }
            finally
            {
                if (!keepOpen) EndLevelSetCheck();
            }
        }

        public static void EndLevelSetCheck()
        {
            var check = levelSetCheck;
            if (check == null) return;
            levelSetCheck = null;
            check.OnEnd();
        }
    }
}
