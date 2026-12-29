using BitStream;
using System;
using System.Text;
using Team17.Online.Multiplayer.Messaging;

namespace OC2DIYLevel.Networking
{
    // 已发布的编号和握手的基础字段需要保持不变。
    public enum DIYLevelMessageType : byte
    {
        Handshake = 0,
        LevelSetCheck = 1,
    }

    public sealed class DIYLevelMessage : Serialisable
    {
        public const MessageType GameMessageType = (MessageType)119;

        public DIYLevelMessageType Type { get; private set; }
        public Serialisable Payload { get; private set; }

        public DIYLevelMessage() { }

        public DIYLevelMessage(DIYLevelMessageType type, Serialisable payload)
        {
            if (payload == null) throw new ArgumentNullException("payload");
            Type = type;
            Payload = payload;
        }

        public void Serialise(BitStreamWriter writer)
        {
            // 外层 Message.Serialise 已经写入 119。
            writer.Write((byte)Type, 8);
            Payload.Serialise(writer);
        }

        public bool Deserialise(BitStreamReader reader)
        {
            Payload = null;
            Type = (DIYLevelMessageType)reader.ReadByte(8);

            Serialisable payload;
            switch (Type)
            {
                case DIYLevelMessageType.Handshake:
                    payload = new DIYLevelHandshakeMessage();
                    break;
                case DIYLevelMessageType.LevelSetCheck:
                    payload = new DIYLevelSetCheckMessage();
                    break;
                default:
                    return false;
            }

            if (!payload.Deserialise(reader)) return false;
            Payload = payload;
            return true;
        }
    }

    public sealed class DIYLevelHandshakeMessage : Serialisable
    {
        public enum HandshakeType : byte
        {
            Request = 0,
            Reply = 1
        }

        public HandshakeType Type { get; private set; }
        public Version Version { get; private set; }
        public Version MinCompatibleVersion { get; private set; }

        public DIYLevelHandshakeMessage() { }

        public DIYLevelHandshakeMessage(Version version, Version minCompatibleVersion, HandshakeType type)
        {
            Type = type;
            Version = version;
            MinCompatibleVersion = minCompatibleVersion;
        }

        public bool IsCompatibleWith(DIYLevelHandshakeMessage other)
        {
            return other != null && Version != null && other.Version != null
                && Compare(Version, other.MinCompatibleVersion) >= 0
                && Compare(other.Version, MinCompatibleVersion) >= 0;
        }

        // 保留原始版本号的显示格式，比较时将省略的末尾分量视为 0。
        private static int Compare(Version a, Version b)
        {
            int result = a.Major.CompareTo(b.Major);
            if (result == 0) result = a.Minor.CompareTo(b.Minor);
            if (result == 0) result = Math.Max(0, a.Build).CompareTo(Math.Max(0, b.Build));
            if (result == 0) result = Math.Max(0, a.Revision).CompareTo(Math.Max(0, b.Revision));
            return result;
        }

        public void Serialise(BitStreamWriter writer)
        {
            writer.Write((byte)Type, 8);
            WriteVersion(writer, Version);
            WriteVersion(writer, MinCompatibleVersion);
        }

        public bool Deserialise(BitStreamReader reader)
        {
            Version = null;
            MinCompatibleVersion = null;
            Type = (HandshakeType)reader.ReadByte(8);
            if (Type != HandshakeType.Request && Type != HandshakeType.Reply)
                return false;

            Version current = ReadVersion(reader);
            Version minimum = ReadVersion(reader);
            if (current == null || minimum == null || Compare(current, minimum) < 0)
                return false;

            Version = current;
            MinCompatibleVersion = minimum;
            return true;
        }

        private static void WriteVersion(BitStreamWriter writer, Version version)
        {
            writer.Write((uint)version.Major, 32);
            writer.Write((uint)version.Minor, 32);
            writer.Write(unchecked((uint)version.Build), 32);
            writer.Write(unchecked((uint)version.Revision), 32);
        }

        private static Version ReadVersion(BitStreamReader reader)
        {
            int major = unchecked((int)reader.ReadUInt32(32));
            int minor = unchecked((int)reader.ReadUInt32(32));
            int build = unchecked((int)reader.ReadUInt32(32));
            int revision = unchecked((int)reader.ReadUInt32(32));
            if (major < 0 || minor < 0 || build < -1 || revision < -1) return null;
            if (build == -1) return revision == -1 ? new Version(major, minor) : null;
            if (revision == -1) return new Version(major, minor, build);
            return new Version(major, minor, build, revision);
        }
    }

    public sealed class DIYLevelSetCheckMessage : Serialisable
    {
        public enum CheckType : byte { Request = 0, Reply = 1 }

        public CheckType Type;
        public Guid UID; // 回复原样带回请求的 UID
        public Guid BaseUID;
        public DIYLevelSetStatusInfo Result;

        public void Serialise(BitStreamWriter writer)
        {
            writer.Write((byte)Type, 8);
            foreach (byte b in UID.ToByteArray()) writer.Write(b, 8);
            if (Type == CheckType.Request)
            {
                foreach (byte b in BaseUID.ToByteArray()) writer.Write(b, 8);
                return;
            }

            writer.Write((byte)Result.Status, 8);
            if (Result.Status != DIYLevelSetStatus.Missing)
                WriteText(writer, Result.Version);
        }

        private static void WriteText(BitStreamWriter writer, string value)
        {
            // 游戏的字符串长度占 10 位。超长时省略辅助文本，避免截断后错误地匹配同名。
            if (value == null || Encoding.UTF8.GetByteCount(value) > 1023) value = string.Empty;
            writer.Write(value, Encoding.UTF8);
        }

        public bool Deserialise(BitStreamReader reader)
        {
            Type = (CheckType)reader.ReadByte(8);
            if (Type != CheckType.Request && Type != CheckType.Reply) return false;
            var bytes = new byte[16];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = reader.ReadByte(8);
            UID = new Guid(bytes);

            if (Type == CheckType.Request)
            {
                bytes = new byte[16];
                for (int i = 0; i < bytes.Length; i++) bytes[i] = reader.ReadByte(8);
                BaseUID = new Guid(bytes);
                return true;
            }

            Result = new DIYLevelSetStatusInfo { Status = (DIYLevelSetStatus)reader.ReadByte(8) };
            if (Result.Status == DIYLevelSetStatus.Missing) return true;
            if (Result.Status != DIYLevelSetStatus.Installed && Result.Status != DIYLevelSetStatus.DifferentUID)
                return false;
            Result.Version = reader.ReadString(Encoding.UTF8);
            return true;
        }
    }
}
