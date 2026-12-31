using GameModes;
using HarmonyLib;
using LevelEditorStub;
using OC2DIYLevel.Extension;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Xml.Linq;
using Team17.Online;
using Team17.Online.Multiplayer.Messaging;
using UnityEngine;
using OC2DIYLevel.LevelSetBundles;

namespace OC2DIYLevel.CustomArcade
{
    public static class Patch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamOnlineMultiplayerSessionCoordinator), "OnSteamLobbyCreated")]
        private static void SteamOnlineMultiplayerSessionCoordinator_OnSteamLobbyCreated_Patch(LobbyCreated_t param)
        {
            SteamLobbyGUI.AddLog("我的大厅: " + param.m_ulSteamIDLobby.ToString());
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamMatchmaking), "SetLobbyData")]
        private static void SteamMatchmaking_SetLobbyData_Patch(CSteamID steamIDLobby, string pchKey, string pchValue)
        {
            SteamLobbyGUI.AddLog($"SetLobbyData: id {steamIDLobby}, key {pchKey}, value {pchValue}");
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamMatchmaking), "SetLobbyType")]
        private static void SteamMatchmaking_SetLobbyType_Patch(CSteamID steamIDLobby, ELobbyType eLobbyType)
        {
            SteamLobbyGUI.AddLog($"SetLobbyType: id {steamIDLobby}, type {eLobbyType}");
        }







        [HarmonyPrefix]
        [HarmonyPatch(typeof(LoadingScreenUIController), "Setup")]
        private static bool LoadingScreenUIController_Setup_Patch(LoadingScreenUIController __instance)
        {
            if (__instance.gameObject.RequireComponent<LoadingScreenFlow>().NextScene == "Lobbies")
            {
                __instance.GetType()
                    .GetField("m_loadingScreenFlow", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(__instance, __instance.gameObject.RequireComponent<LoadingScreenFlow>());
                __instance.GetType()
                    .GetField("m_gameSession", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(__instance, GameUtils.GetGameSession());
                __instance.GetType()
                    .GetMethod("SetupGenericLoad", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(__instance, null);
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ServerLobbyFlowController), "SelectTheme")]
        private static void ServerLobbyFlowController_SelectTheme_Patch(ServerLobbyFlowController __instance)
        {
            int memberLimit = GetLobbyMemberLimit();
            if (memberLimit == 4) return;
            bool b_AllUsersSelected = (bool)__instance.GetType()
                .GetMethod("AllUsersSelected", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(__instance, null);
            if (b_AllUsersSelected && ServerUserSystem.m_Users.Count == memberLimit)
            {
                LobbyFlowController.LobbyState m_state = (LobbyFlowController.LobbyState)__instance.GetType()
                    .GetField("m_state", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(__instance);
                var method_SetState = __instance.GetType().GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic);
                if (m_state == LobbyFlowController.LobbyState.LocalThemeSelection)
                {
                    method_SetState.Invoke(__instance, new object[] { LobbyFlowController.LobbyState.LocalThemeSelected });
                }
                else if (m_state == LobbyFlowController.LobbyState.OnlineThemeSelection)
                {
                    method_SetState.Invoke(__instance, new object[] { LobbyFlowController.LobbyState.OnlineThemeSelected });
                }
            }
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(UIPlayerRootMenu), "ReCreateUIPlayers")]
        private static IEnumerable<CodeInstruction> UIPlayerRootMenu_ReCreateUIPlayers_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var newInstructions = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch), nameof(GetLobbyMemberLimit))),
                new CodeInstruction(OpCodes.Stloc_3)
            };

            codes.InsertRange(43, newInstructions);

            return codes.AsEnumerable();
        }

        private static int GetLobbyMemberLimit()
        {
            if (SteamLobbyManager.isHosting) return CustomArcadeConfig.myConfig.memberLimit;
            else if (SteamLobbyManager.isJoining) return SteamLobbyManager.lobbyToJoinConfig.memberLimit;
            else return 4;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerLobbyFlowController), "PickLevel")]
        private static bool ServerLobbyFlowController_PickLevel_Patch(ServerLobbyFlowController __instance)
        {
            if (!SteamLobbyManager.isHosting) return true;
            string levelSetUID = CustomArcadeConfig.myConfig.levelSetUID;
            string sceneName;
            if (levelSetUID == "classic") return true;
            else
            {
                int index = DIYLevelAssetBundleManager.levelSetInfos.FindIndex(x => x.Value.uid == levelSetUID);
                if (index >= 0)
                {
                    LevelMetadata[] levels = DIYLevelAssetBundleManager.levelSetInfos[index].Value.levelInfos;
                    int levelIndex = UnityEngine.Random.Range(0, levels.Length);
                    sceneName = levels[levelIndex].sceneName;
                }
                else
                {
                    return true;
                }
            }
            var m_delayedLevelLoad = __instance.StartCoroutine(ServerLobbyFlowControllerDelayedLevelLoadPatch(__instance, sceneName));
            __instance.GetType()
                .GetField("m_delayedLevelLoad", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(__instance, m_delayedLevelLoad);
            return false;
        }

        private static IEnumerator ServerLobbyFlowControllerDelayedLevelLoadPatch(ServerLobbyFlowController instance, string _levelName)
        {
            var m_lobbyFlow = (LobbyFlowController)instance.GetType()
                .GetField("m_lobbyFlow", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(instance);
            IEnumerator delay = CoroutineUtils.TimerRoutine(m_lobbyFlow.m_themeSelectionDuration + 1f, instance.gameObject.layer);
            while (delay.MoveNext())
            {
                yield return null;
            }
            if (InviteMonitor.CheckStatus(InviteMonitor.StatusFlags.HandlerIsWaitingOnUserInput))
            {
                InviteMonitor.SwitchHandlerType(InviteMonitor.HandlerType.None);
            }
            else if (!InviteMonitor.CheckStatus(InviteMonitor.StatusFlags.HandlerIsValid | InviteMonitor.StatusFlags.HandlerIsIdle) || ServerGameSetup.Mode == GameMode.OnlineKitchen)
            {
                instance.GetType()
                    .GetField("m_delayedLevelLoad", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(instance, null);
                yield break;
            }
            DIYLevelAssetBundleManager.LoadLevelServer(_levelName);
            yield break;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CarouselRootMenu), "Awake")]
        private static void CarouselRootMenu_Awake_Patch(CarouselRootMenu __instance)
        {
            if (!SteamLobbyManager.isHosting && !SteamLobbyManager.isJoining) return;
            if (SteamLobbyManager.isHosting && CustomArcadeConfig.myConfig.levelSetUID == "classic") return;
            if (SteamLobbyManager.isJoining && SteamLobbyManager.lobbyToJoinConfig.levelSetUID == "classic") return;
            if (__instance is ThemeSelectRootMenu themeSelectRootMenu)
            {
                for (int i = __instance.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = __instance.transform.GetChild(i);
                    if (child.name != "Random_Theme")
                        GameObject.DestroyImmediate(child.gameObject);
                }

                GameObject obj = __instance.transform.Find("Random_Theme").gameObject;
                for (int i = 0; i < 6; i++)
                {
                    GameObject obj1 = GameObject.Instantiate(obj);
                    obj1.transform.SetParent(__instance.transform, false);
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ClientLobbyFlowController), "OnRequestConnectionStateJoinComplete")]
        private static bool ClientLobbyFlowController_OnRequestConnectionStateJoinComplete_Patch(
            ClientLobbyFlowController __instance, IConnectionModeSwitchStatus status)
        {
            if (!SteamLobbyManager.isJoining) return true;
            if (status.GetResult() == eConnectionModeSwitchResult.Success)
            {
                SteamLobbyGUI.AddLog($"<color=#4CAF50>加入成功：</color> {SteamLobbyManager.lobbyToJoinConfig.lobbyID}");
                return true;
            }
            else
            {
                SteamLobbyGUI.AddLog($"<color=red>加入失败：</color> {SteamLobbyManager.lobbyToJoinConfig.lobbyID}");
                GenericVoid<IConnectionModeSwitchStatus> OnRequestOfflineStateFollowingFailureComplete = (_) =>
                {
                    string message = UIUtils.GetLocalizedText("Failed to Join Lobby", "加入大厅失败");
                    typeof(NetworkErrorDialog)
                        .GetMethod("ShowDialog", BindingFlags.NonPublic | BindingFlags.Static, null, new Type[] { typeof(string), typeof(bool) }, null)
                        .Invoke(null, new object[] { message, false });
                };
                ConnectionModeSwitcher.RequestConnectionState(NetConnectionState.Offline, null, OnRequestOfflineStateFollowingFailureComplete);
                return false;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SearchTask), "Start")]
        private static bool SearchTask_Start_Patch(SearchTask __instance, object startData)
        {
            if (!SteamLobbyManager.isJoining) return true;
            __instance.GetType()
                .GetField("m_LocalUser", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(__instance, startData as OnlineMultiplayerLocalUserId);
            List<OnlineMultiplayerSessionEnumeratedRoom> availableSessions = new List<OnlineMultiplayerSessionEnumeratedRoom>
            {
                new OnlineMultiplayerSessionEnumeratedRoom { m_steamLobbyId = SteamLobbyManager.lobbyToJoinConfig.lobbyID }
            };
            __instance.GetType()
                .GetMethod("OnlineMultiplayerSessionEnumerateCallback", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(__instance, new object[] { availableSessions, true });
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ClientLobbyFlowController), "TryJoinGame")]
        private static bool ClientLobbyFlowController_TryJoinGame_Patch(ClientLobbyFlowController __instance)
        {
            if (!SteamLobbyManager.isHosting)
                return true;

            typeof(ClientLobbyFlowController)
                .GetMethod("HostGame", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(__instance, null);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamOnlineMultiplayerSessionCoordinator), "Modify")]
        private static void SteamOnlineMultiplayerSessionCoordinator_Modify_Patch(
            SteamOnlineMultiplayerSessionCoordinator __instance,
            ref List<OnlineMultiplayerSessionPropertyValue> sessionProperties)
        {
            if (SteamLobbyManager.isHosting)
            {
                bool m_leaveRequested = (bool)__instance.GetType().GetField("m_leaveRequested", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__instance);
                CSteamID lobbyID = (CSteamID)__instance.GetType().GetField("m_lobbyId", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__instance);
                if (!m_leaveRequested && __instance.IsHost())
                {
                    try
                    {
                        SteamLobbyManager.SetSteamLobbyData(lobbyID, CustomArcadeConfig.myConfig);
                        // not found by non-modded players
                        SteamMatchmaking.SetLobbyData(lobbyID, "eVersion", "418");
                        sessionProperties = sessionProperties.Where(x => x.m_property.Name != "eVersion").ToList();
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FrontendOptionsMenu), "Hide")]
        private static void FrontendOptionsMenu_Hide_Patch(FrontendOptionsMenu __instance)
        {
            if (__instance != null)
            {
                if (__instance == CustomArcadeEntryUI.customArcadeSettingsMenu || __instance == CustomArcadeEntryUI.customArcadeLobbyListMenu)
                {
                    SteamLobbyManager.Reset();
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(FrontendRootMenu), "DoNavigateOnUICancel")]
        private static bool FrontendRootMenu_DoNavigateOnUICancel_Patch()
        {
            foreach (var menu in UIUtils.allMenus)
            {
                if (menu != null && 
                    menu.gameObject != null && 
                    menu.gameObject.activeInHierarchy && 
                    menu.InvokeNavigateOnUICancel())
                {
                    return false;
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SelectorOption), "OnLeftPressed")]
        private static bool SelectorOptionOnLeftPressed(SelectorOption __instance)
        {
            foreach (var option in UIUtils.allSelectors)
            {
                if (__instance == option.selectorOption)
                {
                    option.LeftPressed();
                    option.SetText();
                    return false;
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SelectorOption), "OnRightPressed")]
        private static bool SelectorOptionOnRightPressed(SelectorOption __instance)
        {
            foreach (var option in UIUtils.allSelectors)
            {
                if (__instance == option.selectorOption)
                {
                    option.RightPressed();
                    option.SetText();
                    return false;
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SelectorOption), "SyncUIWithOption")]
        private static bool SelectorOptionSyncUIWithOptionPatch(SelectorOption __instance)
        {
            foreach (var option in UIUtils.allSelectors)
            {
                if (__instance == option.selectorOption)
                {
                    option.SetText();
                    return false;
                }
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "OnTabSelected")]
        private static void T17TabPanel_OnTabSelected_Patch()
        {
            if (DIYLevelAssetBundleManager.IsInitialized) CustomArcadeEntryUI.AddUI();
        }
    }
}
