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
            host = null;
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

        public static DIYLevelPlayerInfo[] GetPlayers()
        {
            var users = ClientUserSystem.m_Users;
            var result = new DIYLevelPlayerInfo[users.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = GetPlayerInfo(i + 1, users._items[i]);
            return result;
        }

        public static bool TryGetPlayerInfo(int playerNumber, out DIYLevelPlayerInfo info)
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

        private static DIYLevelPlayerInfo GetPlayerInfo(int number, User user)
        {
            if (user.IsLocal)
                return new DIYLevelPlayerInfo(number, user, handShakeMessage.Version,
                    DIYLevelConnectionStatus.Local);

            DIYLevelPeerInfo peer = user.Machine == User.MachineID.One
                ? host : FindClient(user.Machine);
            if (peer == null)
                return new DIYLevelPlayerInfo(number, user, null, DIYLevelConnectionStatus.Unknown);

            return new DIYLevelPlayerInfo(number, user,
                peer.Handshake == null ? null : peer.Handshake.Version, peer.Status);
        }

        private static DIYLevelPeerInfo FindClient(User.MachineID machine)
        {
            // 主机收到副玩家时，游戏只给同机的首位玩家分配 SessionId。
            // 按当前列表查找，避免玩家重排或同一 MachineID 被重新分配后串号。
            if (clients.Count == 0) return null;
            var users = ClientUserSystem.m_Users;
            for (int i = 0; i < users.Count; i++)
            {
                User user = users._items[i];
                DIYLevelPeerInfo peer;
                if (user.Machine == machine && user.SessionId != null
                    && clients.TryGetValue(user.SessionId, out peer))
                    return peer;
            }
            return null;
        }

        internal static void JoinedServer(Client client, NetworkConnection connection)
        {
            if (connection == null || connection is LocalLoopbackConnection) return;
            if (host != null && ReferenceEquals(host.Connection, connection)) return;

            ResetServer();
            host = new DIYLevelPeerInfo(connection, Time.realtimeSinceStartup + timeout);
            client.SendMessageToServer(DIYLevelMessage.GameMessageType, MakeHandshake(DIYLevelHandshakeMessage.HandshakeType.Request), true);
        }

        internal static void ClientJoined(IOnlineMultiplayerSessionUserId id,
            NetworkConnection connection)
        {
            if (id == null || connection == null || connection is LocalLoopbackConnection)
                return;
            DIYLevelPeerInfo existing;
            if (clients.TryGetValue(id, out existing) && ReferenceEquals(existing.Connection, connection))
                return;

            clients[id] = new DIYLevelPeerInfo(connection, Time.realtimeSinceStartup + timeout);
            dirty = true;
        }

        internal static void ClientLeft(IOnlineMultiplayerSessionUserId id, NetworkConnection connection)
        {
            DIYLevelPeerInfo peer;
            if (id == null || !clients.TryGetValue(id, out peer)
                || !ReferenceEquals(peer.Connection, connection)) return;
            clients.Remove(id);
            dirty = true;
        }

        internal static void ResetServer()
        {
            clients.Clear();
            dirty = true;
        }

        internal static void ResetClient(NetworkConnection lostConnection = null)
        {
            if (lostConnection != null && (host == null || !ReferenceEquals(host.Connection, lostConnection)))
                return;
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
        internal static void Receive(PeerBase receiver, BitStreamReader reader,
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
                }
            }
            catch (Exception exception)
            {
                // 原方法对游戏回调的 try/catch 不覆盖自定义接收分支。
                UnityEngine.Debug.LogException(exception);
            }
        }
    }
}
