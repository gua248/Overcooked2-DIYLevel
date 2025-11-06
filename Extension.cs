using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;


namespace OC2DIYLevel.Extension
{
    public static class ServerMessengerPublicizer
    {
        private static MethodInfo methodInfo_ServerMessenger_LoadLevel_Index = AccessTools.Method(
            "ServerMessenger:LoadLevel",
            new Type[] { typeof(uint), typeof(uint), typeof(GameState), typeof(GameState) });
        private static MethodInfo methodInfo_ServerMessenger_LoadLevel_Name = AccessTools.Method(
            "ServerMessenger:LoadLevel",
            new Type[] { typeof(string), typeof(GameState), typeof(bool), typeof(GameState) });

        public static void LoadLevel(uint uLevelIndex, uint players, GameState setAtLoadingBegin, GameState waitForHide = GameState.NotSet)
        {
            methodInfo_ServerMessenger_LoadLevel_Index.Invoke(null, new object[] { uLevelIndex, players, setAtLoadingBegin, waitForHide });
        }

        public static void LoadLevel(string sceneName, GameState setAtLoadingBegin, bool bUseLoadingScreen, GameState waitForHide = GameState.NotSet)
        {
            methodInfo_ServerMessenger_LoadLevel_Name.Invoke(null, new object[] { sceneName, setAtLoadingBegin, bUseLoadingScreen, waitForHide });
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
}
