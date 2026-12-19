using System;
using Team17.Online;
using Team17.Online.Multiplayer.Connection;

namespace OC2DIYLevel.Networking
{
    public enum DIYLevelConnectionStatus
    {
        Unknown,        // 例如客机查看其他客机，双方没有握手。
        Local,
        Pending,
        NoMod,          // 等待超时，同一连接仍然可以收到迟到的握手。
        Compatible,
        Incompatible
    }

    // UI 读取的快照。原游戏会复用 User，并且有人离开后槽位可能发生变化。
    public sealed class DIYLevelPlayerInfo
    {
        public int PlayerNumber { get; private set; }
        public string DisplayName { get; private set; }
        public Version Version { get; private set; }
        public DIYLevelConnectionStatus Status { get; private set; }
        public bool IsLocal { get; private set; }
        public bool IsHost { get; private set; }

        internal DIYLevelPlayerInfo(int number, User user, Version version,
            DIYLevelConnectionStatus status)
        {
            PlayerNumber = number;
            DisplayName = user.DisplayName ?? string.Empty;
            Version = version;
            Status = status;
            IsLocal = user.IsLocal;
            IsHost = user.Machine == User.MachineID.One;
        }
    }

    // 每条远端连接对应一个实例，同机多个玩家共享。
    internal sealed class DIYLevelPeerInfo
    {
        internal readonly NetworkConnection Connection;
        private readonly double deadline;

        internal DIYLevelConnectionStatus Status { get; private set; }
        internal DIYLevelHandshakeMessage Handshake { get; private set; }

        internal DIYLevelPeerInfo(NetworkConnection connection, double deadline)
        {
            Connection = connection;
            this.deadline = deadline;
            Status = DIYLevelConnectionStatus.Pending;
        }

        internal bool CheckTimeout(double now)
        {
            if (Status != DIYLevelConnectionStatus.Pending || now < deadline) return false;
            Status = DIYLevelConnectionStatus.NoMod;
            return true;
        }

        internal void Accept(DIYLevelHandshakeMessage local, DIYLevelHandshakeMessage remote)
        {
            Handshake = remote;
            Status = local.IsCompatibleWith(remote)
                ? DIYLevelConnectionStatus.Compatible
                : DIYLevelConnectionStatus.Incompatible;
        }
    }
}
