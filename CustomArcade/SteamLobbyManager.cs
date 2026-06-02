using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace OC2DIYLevel.CustomArcade
{
    public static class SteamLobbyManager
    {
        private static CallResult<LobbyMatchList_t> m_LobbyMatchListCallResult;
        
        public static event Action<List<CSteamID>> OnLobbyListRefreshed;

        public static bool isHosting = false;
        public static bool isJoining = false;
        public static CustomArcadeConfig lobbyToJoinConfig = null;

        public static void Reset()
        {
            isHosting = false;
            isJoining = false;
            lobbyToJoinConfig = null;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "StartScreen")
            {
                Reset();
            }
        }

        public static void Init()
        {
            m_LobbyMatchListCallResult = CallResult<LobbyMatchList_t>.Create(OnLobbyMatchList);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static void RefreshLobbies()
        {
            SteamLobbyGUI.AddLog("[CustomArcade] 正在请求 Steam 列表...");

            // 搜索全球房间
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);

            SteamMatchmaking.AddRequestLobbyListStringFilter(
                CustomArcadeConfig.ConfigKey.CustomArcadeVersion.ToString(),
                CustomArcadeConfig.version.ToString(),
                ELobbyComparison.k_ELobbyComparisonEqual);
            if (CustomArcadeConfig.myConfig.levelSetUID != "any")
            {
                SteamMatchmaking.AddRequestLobbyListStringFilter(
                    CustomArcadeConfig.ConfigKey.CustomArcadeLevelSet.ToString(),
                    CustomArcadeConfig.myConfig.levelSetUID,
                    ELobbyComparison.k_ELobbyComparisonEqual);
            }
            if (CustomArcadeConfig.myConfig.tier != CustomArcadeConfig.TierLevel.None)
            {
                SteamMatchmaking.AddRequestLobbyListStringFilter(
                    CustomArcadeConfig.ConfigKey.CustomArcadeTier.ToString(),
                    ((int)CustomArcadeConfig.myConfig.tier).ToString(),
                    ELobbyComparison.k_ELobbyComparisonEqual);
            }

            // 仅搜索没满的房间
            SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);

            SteamAPICall_t handle = SteamMatchmaking.RequestLobbyList();
            m_LobbyMatchListCallResult.Set(handle);
        }

        private static void OnLobbyMatchList(LobbyMatchList_t pCallback, bool bIOFailure)
        {
            if (bIOFailure)
            {
                SteamLobbyGUI.AddLog($"[CustomArcade] <color=red>bIOFailure");
                OnLobbyListRefreshed?.Invoke(null);
                return;
            }
            int count = (int)pCallback.m_nLobbiesMatching;
            SteamLobbyGUI.AddLog($"[CustomArcade] <color=yellow>搜索完成：</color> 找到 {count} 个匹配房间");

            List<CSteamID> lobbyIDs = new List<CSteamID>();
            for (int i = 0; i < count; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                lobbyIDs.Add(id);
                //SteamMatchmaking.RequestLobbyData(id);
            }
            OnLobbyListRefreshed?.Invoke(lobbyIDs);
        }

        public static void JoinLobby(CustomArcadeConfig lobbyConfig)
        {
            SteamLobbyGUI.AddLog($"[CustomArcade] <color=cyan>尝试加入：</color> {lobbyConfig.lobbyID}");
            FrontendCoopTabOptions coopTab = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/WorldSpaceCanvas/Safezone_Rootmenu/RootTab/CoopOptions")?.GetComponent<FrontendCoopTabOptions>();
            if (coopTab != null)
            {
                isHosting = false;
                lobbyToJoinConfig = lobbyConfig;
                isJoining = true;
                coopTab.GetType()
                    .GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(coopTab, null);
                coopTab.OnOnlinePublicClicked();
            }
        }

        public static void HostLobby()
        {
            FrontendCoopTabOptions coopTab = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/WorldSpaceCanvas/Safezone_Rootmenu/RootTab/CoopOptions")?.GetComponent<FrontendCoopTabOptions>();
            if (coopTab != null)
            {
                lobbyToJoinConfig = null;
                isJoining = false;
                isHosting = true;
                coopTab.GetType()
                    .GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(coopTab, null);
                coopTab.OnOnlinePublicClicked();
            }
        }

        public static void SetSteamLobbyData(CSteamID lobbyID, CustomArcadeConfig config)
        {
            SteamMatchmaking.SetLobbyMemberLimit(lobbyID, config.memberLimit);
            SteamMatchmaking.SetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeVersion.ToString(), CustomArcadeConfig.version.ToString());
            config.hostName = SteamFriends.GetPersonaName();
            SteamMatchmaking.SetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeHostName.ToString(), config.hostName);
            SteamMatchmaking.SetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeTier.ToString(), ((int)config.tier).ToString());
            SteamMatchmaking.SetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeLevelSet.ToString(), config.levelSetUID);
        }

        public static CustomArcadeConfig GetConfigFromSteamLobbyData(CSteamID lobbyID)
        {
            var config = new CustomArcadeConfig();
            string value;
            value = SteamMatchmaking.GetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeHostName.ToString());
            config.hostName = value;
            value = SteamMatchmaking.GetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeTier.ToString());
            config.tier = string.IsNullOrEmpty(value) ? CustomArcadeConfig.TierLevel.None : (CustomArcadeConfig.TierLevel)int.Parse(value);
            value = SteamMatchmaking.GetLobbyData(lobbyID, CustomArcadeConfig.ConfigKey.CustomArcadeLevelSet.ToString());
            config.levelSetUID = value;
            config.memberLimit = SteamMatchmaking.GetLobbyMemberLimit(lobbyID);
            config.memberCount = SteamMatchmaking.GetNumLobbyMembers(lobbyID);
            config.lobbyID = lobbyID;
            return config;
        }
    }
}
