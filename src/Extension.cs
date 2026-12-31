using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Team17.Online.Multiplayer;
using Team17.Online.Multiplayer.Messaging;


namespace OC2DIYLevel.Extension
{
    public static class MailboxPublicizer
    {
        private static FieldInfo fieldInfo_Mailbox_Client = AccessTools.Field(AccessTools.TypeByName("Mailbox"), "Client");
        private static MethodInfo methodInfo_Mailbox_RegisterForMessageType = AccessTools.Method(
            "Mailbox:RegisterForMessageType",
            new[] { typeof(MessageType), typeof(OrderedMessageReceivedCallback) });
        private static MethodInfo methodInfo_Mailbox_UnregisterForMessageType = AccessTools.Method(
            "Mailbox:UnregisterForMessageType",
            new[] { typeof(MessageType), typeof(OrderedMessageReceivedCallback) });

        public static void Client_RegisterForMessageType(MessageType type, OrderedMessageReceivedCallback func)
        {
            object client = fieldInfo_Mailbox_Client.GetValue(null);
            methodInfo_Mailbox_RegisterForMessageType.Invoke(client, new object[] { type, func });
        }

        public static void Client_UnregisterForMessageType(MessageType type, OrderedMessageReceivedCallback func)
        {
            object client = fieldInfo_Mailbox_Client.GetValue(null);
            methodInfo_Mailbox_UnregisterForMessageType.Invoke(client, new object[] { type, func });
        }
    }

    public static class ServerMessengerPublicizer
    {
        private static MethodInfo methodInfo_ServerMessenger_LoadLevel_Index = AccessTools.Method(
            "ServerMessenger:LoadLevel",
            new Type[] { typeof(uint), typeof(uint), typeof(GameState), typeof(GameState) });
        private static MethodInfo methodInfo_ServerMessenger_LoadLevel_Name = AccessTools.Method(
            "ServerMessenger:LoadLevel",
            new Type[] { typeof(string), typeof(GameState), typeof(bool), typeof(GameState) });
        private static FieldInfo fieldInfo_ServerMessenger_m_LevelLoadByName = AccessTools.Field(
            AccessTools.TypeByName("ServerMessenger"), "m_LevelLoadByName");
        private static FieldInfo fieldInfo_ServerMessenger_m_LocalServer = AccessTools.Field(
            AccessTools.TypeByName("ServerMessenger"), "m_LocalServer");
        private static FieldInfo fieldInfo_ServerMessenger_m_deferredLoadLevelState = AccessTools.Field(
            AccessTools.TypeByName("ServerMessenger"), "m_deferredLoadLevelState");
        private static Type type_DeferredLoadLevelState = AccessTools.TypeByName("ServerMessenger+DeferredLoadLevelState");
        private static readonly MethodInfo methodInfo_ServerMessenger_SetupCoopSession = AccessTools.Method("ServerMessenger:SetupCoopSession");

        public static void SetupCoopSession(GameSession session)
        {
            methodInfo_ServerMessenger_SetupCoopSession.Invoke(null, new object[]
            {
                session.DLC,
                session.Progress.SaveData,
                session.m_shownMetaDialogs,
                session.GameModeSessionConfig
            });
        }

        public static void LoadLevel(uint uLevelIndex, uint players, GameState setAtLoadingBegin, GameState waitForHide = GameState.NotSet)
        {
            methodInfo_ServerMessenger_LoadLevel_Index.Invoke(null, new object[] { uLevelIndex, players, setAtLoadingBegin, waitForHide });
        }

        public static void LoadLevel(string sceneName, GameState setAtLoadingBegin, bool bUseLoadingScreen, GameState waitForHide = GameState.NotSet)
        {
            methodInfo_ServerMessenger_LoadLevel_Name.Invoke(null, new object[] { sceneName, setAtLoadingBegin, bUseLoadingScreen, waitForHide });
        }

        public static LevelLoadByNameMessage get_m_LevelLoadByName()
        {
            return (LevelLoadByNameMessage)fieldInfo_ServerMessenger_m_LevelLoadByName.GetValue(null);
        }

        public static Server get_m_LocalServer()
        {
            return (Server)fieldInfo_ServerMessenger_m_LocalServer.GetValue(null);
        }

        public static void set_m_deferredLoadLevelState(DeferredLoadLevelState state)
        {
            fieldInfo_ServerMessenger_m_deferredLoadLevelState.SetValue(null, Enum.Parse(type_DeferredLoadLevelState, state.ToString()));
        }

        public enum DeferredLoadLevelState
        {
            eInvalid,
            eLoadByIndex,
            eLoadByName
        }
    }

    public static class AnalyticsPublicizer
    {
        private static MethodInfo methodInfo_Analytics_IsServer = AccessTools.Method("Analytics:IsServer");

        public static bool IsServer()
        {
            return (bool)methodInfo_Analytics_IsServer.Invoke(null, null);
        }
    }

    public static class ConnectionStatusPublicizer
    {
        private static MethodInfo methodInfo_ConnectionStatus_IsHost = AccessTools.Method("ConnectionStatus:IsHost");
        private static MethodInfo methodInfo_ConnectionStatus_IsInSession = AccessTools.Method("ConnectionStatus:IsInSession");

        public static bool IsHost()
        {
            return (bool)methodInfo_ConnectionStatus_IsHost.Invoke(null, null);
        }

        public static bool IsInSession()
        {
            return (bool)methodInfo_ConnectionStatus_IsInSession.Invoke(null, null);
        }
    }
}
