using AssetBundles;
using HarmonyLib;
using OC2DIYLevel.CustomArcade;
using OC2DIYLevel.Extension;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Team17.Online;
using Team17.Online.Multiplayer.Messaging;
using UnityEngine;

namespace OC2DIYLevel
{
    public static class Patch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerCampaignFlowController), "GetNextScene")]
        private static bool ServerFlowControllerBase_GetNextScene_Patch(ref GameState o_loadState, ref GameState o_loadEndState, ref bool o_useLoadingScreen, ref string __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            if (!SteamLobbyManager.isHosting) return true;

            o_useLoadingScreen = true;
            if (ServerGameSetup.Mode == GameMode.Party)
            {
                o_loadState = GameState.PartyLobby;
                o_loadEndState = GameState.NotSet;
                __result = "Lobbies";
            }
            else
            {
                o_loadState = GameState.NotSet;
                o_loadEndState = GameState.NotSet;
                __result = string.Empty;
            }
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerFlowControllerBase), "UpdateSynchronising")]
        private static bool ServerFlowControllerBase_UpdateSynchronising_Patch(ServerFlowControllerBase __instance,
            ref GameState ___m_State)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession == null || gameSession.DLC != DIYLevelAssetBundleManager.diyLevelDLCId) return true;
            if (gameSession.TypeSettings.WorldMapScene != "WorldMap") return true;

            if (___m_State == GameState.RunLevelOutro)
            {
                if (UserSystemUtils.AreAllUsersInGameState(ServerUserSystem.m_Users, GameState.RanLevelOutro))
                {
                    object[] parameters = new object[] { null, null, null };
                    string nextScene = (string)typeof(ServerFlowControllerBase)
                        .GetMethod("GetNextScene", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(__instance, parameters);
                    if (nextScene == "StartScreen")
                    {
                        ___m_State = GameState.RanLevelOutro;
                        MultiplayerController multiplayerController = GameUtils.RequireManager<MultiplayerController>();
                        multiplayerController.StopSynchronisation();

                        ServerGameSetup.Mode = GameMode.OnlineKitchen;
                        if (ConnectionStatusPublicizer.IsInSession())
                        {
                            ServerOptions serverOptions = (ServerOptions)ConnectionModeSwitcher.GetAgentData();
                            serverOptions.gameMode = GameMode.OnlineKitchen;
                            serverOptions.visibility = OnlineMultiplayerSessionVisibility.ePrivate;
                            ConnectionModeSwitcher.RequestConnectionState(NetConnectionState.Server, serverOptions, null);
                        }
                        ServerMessengerPublicizer.LoadLevel("StartScreen", GameState.MainMenu, true, GameState.NotSet);
                        return false;
                    }
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameUtils), "QuitLevel")]
        private static bool GameUtils_QuitLevel_Patch()
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession == null || gameSession.DLC != DIYLevelAssetBundleManager.diyLevelDLCId) return true;
            if (gameSession.TypeSettings.WorldMapScene != "WorldMap") return true;

            if (ConnectionStatusPublicizer.IsHost())
            {
                if (!SteamLobbyManager.isHosting)
                {
                    ServerGameSetup.Mode = GameMode.OnlineKitchen;
                    ServerOptions serverOptions = (ServerOptions)ConnectionModeSwitcher.GetAgentData();
                    serverOptions.gameMode = GameMode.OnlineKitchen;
                    serverOptions.visibility = OnlineMultiplayerSessionVisibility.ePrivate;
                    ConnectionModeSwitcher.RequestConnectionState(NetConnectionState.Server, serverOptions, null);
                    ServerMessengerPublicizer.LoadLevel("StartScreen", GameState.MainMenu, true, GameState.NotSet);
                    return false;
                }
                else
                {
                    ServerUserSystem.RemoveMatchmadeUsers();
                    bool flag = false;
                    for (int i = 0; i < ServerUserSystem.m_Users.Count; i++)
                    {
                        if (!ServerUserSystem.m_Users._items[i].IsLocal)
                        {
                            flag = true;
                            break;
                        }
                    }
                    if (flag)
                    {
                        ServerGameSetup.Mode = GameMode.OnlineKitchen;
                        ServerOptions serverOptions3 = (ServerOptions)ConnectionModeSwitcher.GetAgentData();
                        serverOptions3.gameMode = GameMode.OnlineKitchen;
                        serverOptions3.visibility = OnlineMultiplayerSessionVisibility.ePrivate;
                        ConnectionModeSwitcher.RequestConnectionState(NetConnectionState.Server, serverOptions3, null);
                    }
                    else
                    {
                        NetConnectionState state = NetConnectionState.Offline;
                        var callback = new GenericVoid<IConnectionModeSwitchStatus>(GameUtils.OnQuitLevelOfflineRequestResult);
                        ConnectionModeSwitcher.RequestConnectionState(state, null, callback);
                    }
                    ServerMessengerPublicizer.LoadLevel("StartScreen", GameState.MainMenu, true, GameState.NotSet);
                }
            }
            else if (!ConnectionStatusPublicizer.IsInSession())
            {
                ServerGameSetup.Mode = GameMode.OnlineKitchen;
                ServerMessengerPublicizer.LoadLevel("StartScreen", GameState.MainMenu, true, GameState.NotSet);
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveSlotElement), "ServerLoadCampaign")]
        private static bool SaveSlotElement_ServerLoadCampaign_Patch(SaveSlotElement __instance, GameSession session,
            ref bool ___m_bTriggeredLoad)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            if (session.DLC != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            DIYLevelAssetBundleManager.LoadWorldMapServer(DIYLevelAssetBundleManager.selectedLevelSet);

            if (T17FrontendFlow.Instance != null)
            {
                T17FrontendFlow.Instance.HideWaitingForPlayers();
            }
            ___m_bTriggeredLoad = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameProgress.GameProgressData), "FarthestProgressedLevel")]
        private static bool GameProgressData_FarthestProgressedLevel_Patch(GameProgress.GameProgressData __instance, ref int __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession.DLC != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = __instance.LastLevelEntered;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PCSaveManager), "GetFileAddress")]
        private static bool PCSaveManager_GetFileAddress_Patch(object _type, int _slot, int _dlcNumber, ref string __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            Type type = AccessTools.TypeByName("PCSaveManager+Type");
            if ((int)Enum.Parse(type, "Meta") == (int)_type) return true;
            if (_dlcNumber != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = DIYLevelSaveManager.GetFileAddress(DIYLevelAssetBundleManager.selectedLevelSet, _slot);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PCSaveManager), "LoadData")]
        private static bool PCSaveManager_LoadData_Patch(int _dlcNumber, ref SaveLoadResult __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            if (_dlcNumber != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = DIYLevelSaveManager.LoadData(DIYLevelAssetBundleManager.selectedLevelSet);
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PCSaveManager), "HasSaveFile")]
        private static IEnumerator PCSaveManager_HasSaveFile_Patch(IEnumerator __result, SaveMode _mode, int _slot, int _dlcNumber, ReturnValue<SaveLoadResult> _result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized ||
                _dlcNumber != DIYLevelAssetBundleManager.diyLevelDLCId)
            {
                while (__result.MoveNext())
                    yield return __result.Current;
                yield break;
            }

            string path = DIYLevelSaveManager.GetFileAddress(DIYLevelAssetBundleManager.selectedLevelSet, _slot);
            _result.Value = SaveLoadResult.Exists;
            if (!File.Exists(path))
            {
                path = DIYLevelSaveManager.GetFileAddress(null, _slot);
                if (!File.Exists(path))
                {
                    _result.Value = SaveLoadResult.NotExist;
                }
            }

            if (_result.Value == SaveLoadResult.Exists)
            {
                try
                {
                    byte[] array = File.ReadAllBytes(path);
                    string text = Encoding.UTF8.GetString(array);
                    DIYLevelSaveManager.DIYLevelSaveData data = JsonUtility.FromJson<DIYLevelSaveManager.DIYLevelSaveData>(text);
                    DIYLevelSaveManager.LevelData[] levelDatas = data.levelDataJson.Select(x => JsonUtility.FromJson<DIYLevelSaveManager.LevelData>(x)).ToArray();
                }
                catch (Exception)
                {
                    _result.Value = SaveLoadResult.Corrupted;
                }
            }
            yield break;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SelectSaveDialog), "CreateFreshGameSessionForSlot")]
        private static bool SelectSaveDialog_CreateFreshGameSessionForSlot_Patch(int _dlcNum, int _slotNum, ref GameSession __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            if (_dlcNum != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = DIYLevelAssetBundleManager.StartEmptySession(_slotNum, DIYLevelAssetBundleManager.selectedLevelSet);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SelectSaveDialog), "GetDLCFrontendData")]
        private static bool SelectSaveDialog_GetDLCFrontendData_Patch(int dlcNum, ref DLCFrontendData __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            if (dlcNum != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = DIYLevelAssetBundleManager.diyDLCFrontendData;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CoopStarRatingUIController), "SetScoreData")]
        private static void CoopStarRatingUIController_SetScoreData_Patch()
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return;
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession.DLC != DIYLevelAssetBundleManager.diyLevelDLCId) return;

            gameSession.SaveSession();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PCSaveManager), "SaveFile")]
        private static bool PCSaveManager_SaveFile_Patch(object _type, int _slot, int _dlcNumber, ref SaveLoadResult __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            Type type = AccessTools.TypeByName("PCSaveManager+Type");
            if ((int)Enum.Parse(type, "Meta") == (int)_type) return true;
            if (_dlcNumber != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = DIYLevelSaveManager.SaveFile(DIYLevelAssetBundleManager.selectedLevelSet);
            return false;
        }

        private static string diyLevelPath = string.Empty;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(AssetBundleManager), "LoadAssetBundleInternal")]
        private static void AssetBundleManager_LoadAssetBundleInternal_Patch(string assetBundleName)
        {
            diyLevelPath = string.Empty;
            if (!DIYLevelAssetBundleManager.IsInitialized) return;
            if (File.Exists(AssetBundleManager.GetStreamingAssetsPath() + "/" + assetBundleName)) return;

            if (assetBundleName == DIYLevelAssetBundleManager.defaultWorldMap)
            {
                diyLevelPath = DIYLevelAssetBundleManager.defaultWorldMapPath;
                return;
            }

            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
                if (kv.Value.worldMapInfo != null && kv.Value.worldMapInfo.sceneName.ToLowerInvariant() == assetBundleName)
                {
                    diyLevelPath = kv.Key;
                    return;
                }
                int index = kv.Value.levelInfos.FindIndex_Predicate(x => x.sceneName.ToLowerInvariant() == assetBundleName);
                if (index != -1)
                {
                    diyLevelPath = kv.Key;
                    return;
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(AssetBundleManager), "LoadDependencies")]
        private static bool AssetBundleManager_LoadDependencies_Patch(string assetBundleName, bool async,
            AssetBundleManifest ___m_AssetBundleManifest, Dictionary<string, string[]> ___m_Dependencies)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            string[] dependencies = null;
            if (assetBundleName == DIYLevelAssetBundleManager.defaultWorldMap)
            {
                dependencies = DIYLevelAssetBundleManager.defaultWorldMapDependencies;
            }
            else
            {
                foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
                {
                    if (kv.Value.worldMapInfo != null && kv.Value.worldMapInfo.sceneName.ToLowerInvariant() == assetBundleName)
                    {
                        dependencies = kv.Value.worldMapInfo.dependencies;
                        break;
                    }
                    int index = kv.Value.levelInfos.FindIndex_Predicate(x => x.sceneName.ToLowerInvariant() == assetBundleName);
                    if (index != -1)
                    {
                        dependencies = kv.Value.levelInfos[index].dependencies;
                        break;
                    }
                }
            }

            if (dependencies != null)
            {
                string[] allDependencies = dependencies
                    .SelectMany(x => ___m_AssetBundleManifest.GetAllDependencies(x))
                    .Concat(dependencies)
                    .Distinct().ToArray();
                if (!___m_Dependencies.ContainsKey(assetBundleName))
                {
                    ___m_Dependencies.Add(assetBundleName, allDependencies);
                }
                for (int j = 0; j < allDependencies.Length; j++)
                {
                    typeof(AssetBundleManager)
                        .GetMethod("LoadAssetBundleInternal", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(null, new object[] { allDependencies[j], async, false });
                }
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(AssetBundleManager), "GetStreamingAssetsPath")]
        private static bool AssetBundleManager_GetStreamingAssetsPath_Patch(ref string __result)
        {
            if (diyLevelPath != string.Empty)
            {
                __result = diyLevelPath;
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(NetworkUtils), "LevelLoadByName")]
        private static void NetworkUtils_LevelLoadByName_Patch(Serialisable message)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return;
            LevelLoadByNameMessage levelLoadByNameMessage = (LevelLoadByNameMessage)message;
            string assetBundleName = levelLoadByNameMessage.m_Scene;

            if (assetBundleName == DIYLevelAssetBundleManager.defaultWorldMap)
                return;

            if (assetBundleName.StartsWith(DIYLevelAssetBundleManager.defaultWorldMap + "_"))
            {
                string uid = assetBundleName.Substring(DIYLevelAssetBundleManager.defaultWorldMap.Length + 1);
                foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
                {
                    if (kv.Value.uid == uid)
                    {
                        levelLoadByNameMessage.m_Scene = DIYLevelAssetBundleManager.defaultWorldMap;
                        DIYLevelAssetBundleManager.LoadWorldMapClientPatch(kv.Value);
                        return;
                    }
                }
            }

            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
                if (kv.Value.worldMapInfo != null && kv.Value.worldMapInfo.sceneName == assetBundleName)
                {
                    DIYLevelAssetBundleManager.LoadWorldMapClientPatch(kv.Value);
                    return;
                }
                if (kv.Value.levelInfos.Contains(x => x.sceneName == assetBundleName))
                {
                    DIYLevelAssetBundleManager.LoadLevelClientPatch(assetBundleName);
                    return;
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MetaGameProgress), "ByteLoad")]
        private static void MetaGameProgress_ByteLoad_Patch()
        {
            DIYLevelAssetBundleManager.Initialize();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FrontendDLCMenu), "RefreshDLCButtons")]
        private static void FrontendDLCMenu_RefreshDLCButtons_Patch()
        {
            if (DIYLevelAssetBundleManager.IsInitialized)
            {
                DIYLevelEntryUI.AddUI();
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MetaGameProgress), "GetLastSaveSlot")]
        private static bool MetaGameProgress_GetLastSaveSlot_Patch(int _dlcNum, ref int __result)
        {
            if (_dlcNum != DIYLevelAssetBundleManager.diyLevelDLCId) return true;
            __result = -1;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MetaGameProgress), "SetLastSaveSlot")]
        private static bool MetaGameProgress_SetLastSaveSlot_Patch(int _dlcNum)
        {
            if (_dlcNum != DIYLevelAssetBundleManager.diyLevelDLCId) return true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MetaGameProgress), "GetDLCSeen")]
        private static bool MetaGameProgress_GetDLCSeen_Patch(DLCFrontendData _data, ref bool __result)
        {
            if (_data == DIYLevelAssetBundleManager.diyDLCFrontendData && _data != null)
            {
                __result = true;
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MetaGameProgress), "SetDLCSeen")]
        private static bool MetaGameProgress_SetDLCSeen_Patch(DLCFrontendData _data)
        {
            if (_data == DIYLevelAssetBundleManager.diyDLCFrontendData && _data != null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(FrontendDLCMenu), "OnLoadGameButtonPressed")]
        //[HarmonyPatch(typeof(FrontendDLCMenu), "OnNewGameButtonPressed")]
        private static bool FrontendDLCMenu_OnLoadGameButtonPressed_Patch(DLCFrontendData dlcData)
        {
            if (dlcData == DIYLevelAssetBundleManager.diyDLCFrontendData && dlcData != null
                && AnalyticsPublicizer.IsServer())
            {
                DIYLevelEntryUI.ShowLevelSetSelectionMenuWithCheck();
                return false;
            }
            return true;
        }

        public static class ServerMessengerPatch
        {
            public static void Patch(Harmony harmony)
            {
                harmony.Patch(
                    AccessTools.Method("ServerMessenger:LoadLevel", new Type[] { typeof(string), typeof(GameState), typeof(bool), typeof(GameState) }),
                    new HarmonyMethod(typeof(ServerMessengerPatch).GetMethod("LoadLevel_Patch", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)));
            }

            private static bool LoadLevel_Patch(string sceneName, ref GameState setAtLoadingBegin, ref GameState waitForHide, bool bUseLoadingScreen)
            {
                if (!DIYLevelAssetBundleManager.IsInitialized) return true;
                if (sceneName == "StartScreen")
                {
                    setAtLoadingBegin = GameState.MainMenu;
                    waitForHide = GameState.NotSet;
                    return true;
                }

                GameSession gameSession = GameUtils.GetGameSession();
                if (gameSession == null || gameSession.DLC != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

                ServerUserSystem.LockEngagement();
                InviteMonitor.SwitchHandlerType(InviteMonitor.HandlerType.None);
                ServerMessengerPublicizer.get_m_LevelLoadByName().Initialise(setAtLoadingBegin, waitForHide, sceneName, bUseLoadingScreen);
                if (ServerMessengerPublicizer.get_m_LocalServer() != null)
                {
                    ServerMessengerPublicizer.get_m_LocalServer().BroadcastMessageToAll(MessageType.LevelLoadByName, ServerMessengerPublicizer.get_m_LevelLoadByName(), true);
                    ServerMessengerPublicizer.set_m_deferredLoadLevelState(ServerMessengerPublicizer.DeferredLoadLevelState.eInvalid);
                }
                else
                {
                    ServerMessengerPublicizer.set_m_deferredLoadLevelState(ServerMessengerPublicizer.DeferredLoadLevelState.eLoadByName);
                }
                return false;
            }
        }
    }
}
