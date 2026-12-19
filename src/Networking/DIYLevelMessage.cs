using System;
using BitStream;
using Team17.Online.Multiplayer.Messaging;

namespace OC2DIYLevel.Networking
{
    // 已发布的编号和握手的基础字段需要保持不变。
    public enum DIYLevelMessageType : byte
    {
        Handshake = 0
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
}
