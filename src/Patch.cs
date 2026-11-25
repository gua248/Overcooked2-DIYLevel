using AssetBundles;
using HarmonyLib;
using LevelEditorStub;
using OC2DIYLevel.CustomArcade;
using OC2DIYLevel.Extension;
using OrderController;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using Team17.Online;
using Team17.Online.Multiplayer.Messaging;
using UnityEngine;
using static OC2DIYLevel.ReversePatch;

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

            DIYLevelAssetBundleManager.LoadLevelServer(DIYLevelEntryUI.selectedLevel);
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

            __result = DIYLevelSaveManager.GetFileAddress(_slot);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PCSaveManager), "LoadData")]
        private static bool PCSaveManager_LoadData_Patch(int _dlcNumber, ref SaveLoadResult __result)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            if (_dlcNumber != DIYLevelAssetBundleManager.diyLevelDLCId) return true;

            __result = DIYLevelSaveManager.LoadData();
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

            string path = DIYLevelSaveManager.GetFileAddress(_slot);
            _result.Value = (File.Exists(path) ? SaveLoadResult.Exists : SaveLoadResult.NotExist);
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

            __result = DIYLevelAssetBundleManager.StartEmptySession(_slotNum);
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

            __result = DIYLevelSaveManager.SaveFile();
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

            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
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
            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
                int index = kv.Value.levelInfos.FindIndex_Predicate(x => x.sceneName == assetBundleName);
                if (index != -1)
                {
                    string[] dependencies = kv.Value.levelInfos[index].dependencies;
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

            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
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
                DIYLevelEntryUI.ShowLevelSelectionMenu.Invoke();
                return false;
            }
            return true;
        }
    }

    public static class LevelEditorPatch
    {
        // feat: support animation on conveyor
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ServerTriggerAnimationOnConveyor), "StartSynchronising")]
        [HarmonyPatch(typeof(ClientTriggerAnimationOnConveyor), "StartSynchronising")]
        private static void TriggerAnimationOnConveyor_StartSynchronising_Patch(
            Component __instance, ref Animator ___m_animator)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;
            ___m_animator = __instance.GetComponent<Animator>();
            if (___m_animator == null)
            {
                Transform parent = __instance.transform.parent;
                if (parent != null && parent.GetComponent<PseudoPrefabConveyorStub>() != null)
                    ___m_animator = parent.GetComponent<Animator>();
            }
        }

        // fix: ensure capacity limit on plated preparation container food
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameUtils), "GetOrderPlatingPrefab",
            new Type[] { typeof(AssembledDefinitionNode), typeof(PlatingStepData) })]
        private static void GameUtils_GetOrderPlatingPrefab_Patch(ref GameObject __result, int ___s_LastMatchedOrderIndex,
            AssembledDefinitionNode _node)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;
            if (__result == null) return;

            OrderDefinitionNode[] allOrderNodes = GameUtils_GetAllOrderNodes();
            AssembledDefinitionNode simpleNode = _node.Simpilfy();
            int capacity = CustomRecipeOptionalRegister.GetMaxComposition(allOrderNodes[___s_LastMatchedOrderIndex]);
            if (capacity > 0)
            {
                CompositeAssembledNode compositeAssembledNode = simpleNode as CompositeAssembledNode;
                if (compositeAssembledNode != null && compositeAssembledNode.m_composition.Length > capacity)
                {
                    __result = null;
                    return;
                }
            }
        }

        [HarmonyTranspiler]
        [HarmonyPatch(
            typeof(ClientTray.TrayIngredientContainerAdapter), MethodType.Constructor,
            new Type[]
            {
                typeof(ClientIngredientContainer),
                typeof(IIngredientContents),
                typeof(OrderToPrefabLookup),
                typeof(bool),
                typeof(Tray)
            })]
        [HarmonyPatch(
            typeof(ServerTray.TrayIngredientContainerAdapter), MethodType.Constructor,
            new Type[]
            {
                typeof(ServerIngredientContainer),
                typeof(IIngredientContents),
                typeof(OrderToPrefabLookup),
                typeof(bool),
                typeof(Tray)
            })]
        private static IEnumerable<CodeInstruction> TrayIngredientContainerAdapter_Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);

            codes[55].opcode = OpCodes.Ldloc_0;
            codes[55].operand = null;

            codes[56].opcode = OpCodes.Call;
            codes[56].operand = AccessTools.Method(typeof(LevelEditorPatch), "HasNonMatch");

            // 删除原 57–60，保留原 61 的 brfalse。
            codes.RemoveRange(57, 4);

            return codes;
        }

        private static bool HasNonMatch(AssembledDefinitionNode composition, List<OrderContentRestriction> contentRestrictions)
        {
            return !contentRestrictions.Any(x => AssembledDefinitionNode.Matching(composition, x.m_content));
        }

        // fix: allow placing composite food onto a non-empty slot of a tray
        // called in ServerTray/ClientTray.GetIngredientContents
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Plate), "GetOrderComposition")]
        private static void Plate_GetOrderComposition_Patch(Plate __instance, ref AssembledDefinitionNode[] _contents)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;
            if (__instance is Tray &&
                _contents.Length >= 1 &&
                _contents[_contents.Length - 1].GetType() == typeof(CompositeAssembledNode))
            {
                CompositeAssembledNode node = _contents[_contents.Length - 1] as CompositeAssembledNode;
                _contents = _contents.Take(_contents.Length - 1).Concat(node.m_composition).ToArray();
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(T17Text), "SetNewLocalizationTag")]
        private static void T17Text_SetNewLocalizationTag_Patch(ref string newTag)
        {
            newTag = LocalizationParser.ParseText(newTag);
        }

        // fix: allow transferring cooked food of 2+ ingredients to PreparationContainer
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PreparationContainer), "GetOrderDefinitionOfCarriedItem")]
        private static bool PreparationContainer_GetOrderDefinitionOfCarriedItem_Patch(
            GameObject _carriedItem, IIngredientContents _itemContainer, ref AssembledDefinitionNode[] __result)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            if (_carriedItem.GetComponent<CookableContainer>() != null)
            {
                ClientIngredientContainer component = _carriedItem.GetComponent<ClientIngredientContainer>();
                IContainerTransferBehaviour containerTransferBehaviour = _carriedItem.RequireInterface<IContainerTransferBehaviour>();
                if (component.HasContents() && containerTransferBehaviour.CanTransferToContainer(_itemContainer))
                {
                    ClientCookableContainer component2 = _carriedItem.GetComponent<ClientCookableContainer>();
                    CookedCompositeAssembledNode cookedCompositeAssembledNode = component2.GetOrderComposition() as CookedCompositeAssembledNode;
                    __result = new AssembledDefinitionNode[1] { cookedCompositeAssembledNode };
                    return false;
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerPreparationContainer), "HandlePlacement")]
        private static bool ServerPreparationContainer_HandlePlacement_Patch(ServerPreparationContainer __instance, ICarrier _carrier)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            GameObject gameObject = _carrier.InspectCarriedItem();
            AssembledDefinitionNode[] orderDefinitionOfCarriedItem = ServerPreparationContainer_GetOrderDefinitionOfCarriedItem(__instance, gameObject);
            if (gameObject.GetComponent<CookableContainer>() != null)
            {
                ServerIngredientContainer component = gameObject.GetComponent<ServerIngredientContainer>();
                __instance.AddOrderContents(orderDefinitionOfCarriedItem);
                component.Empty();
                return false;
            }
            return true;
        }

        // fix: recipe entrance animation doesn't control 5th+ tiles
        [HarmonyPostfix]
        [HarmonyPatch(typeof(RecipeWidgetUIController), "OnCreateSubObjects")]
        private static void RecipeWidgetUIController_OnCreateSubObjects_Patch(RecipeWidgetUIController __instance,
            Animator ___m_widgetAnimator, List<RecipeWidgetTile> ___m_recipeTiles)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;

            ___m_recipeTiles.Sort(delegate (RecipeWidgetTile _t1, RecipeWidgetTile _t2)
            {
                RectTransform rectTransform2 = _t1.transform as RectTransform;
                RectTransform rectTransform3 = _t2.transform as RectTransform;
                if (rectTransform3.anchorMin.y < rectTransform2.anchorMin.y)
                {
                    return 1;
                }
                if (rectTransform3.anchorMin.y > rectTransform2.anchorMin.y)
                {
                    return -1;
                }
                return string.Compare(rectTransform2.name, rectTransform3.name, StringComparison.Ordinal);
            });
            for (int num = 0; num < ___m_recipeTiles.Count; num++)
            {
                ___m_recipeTiles[num].transform.SetSiblingIndex(num);
            }
            RecipeWidgetTileFollow follow = __instance.gameObject.AddComponent<RecipeWidgetTileFollow>();
            follow.SetTiles(___m_recipeTiles);
            follow.SetAnimator(___m_widgetAnimator);
        }

        // fix: a baffling bug that StateMachineBehaviour deserialization fails when set_runtimeAnimatorController
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ClientBellowsCosmeticDecisions), "AddAnimator")]
        private static bool ClientBellowsCosmeticDecisions_AddAnimator_Patch(ref Animator ___m_animator, BellowsCosmeticDecisions ___m_cosmetics)
        {
            ___m_animator = ___m_cosmetics.m_animTransform.gameObject.GetComponent<Animator>();
            if (___m_animator == null)
                ___m_animator = ___m_cosmetics.m_animTransform.gameObject.AddComponent<Animator>();
            ___m_animator.runtimeAnimatorController = ___m_cosmetics.m_animController;
            return false;
        }

        // fix: PreparationContainer (e.g. bun) can be added to cooking utensils
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerPreparationContainer), "CanTransferToContainer")]
        private static bool ServerPreparationContainer_CanTransferToContainer_Patch(IIngredientContents _container, ref bool __result,
            ServerIngredientContainer ___m_itemContainer, PreparationContainer ___m_preparationContainer)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            if (_container as MonoBehaviour != null)
            {
                GameObject container = (_container as MonoBehaviour).gameObject;
                if (container.RequestComponent<ServerMixableContainer>() != null ||
                    container.RequestComponent<ServerCookableContainer>() != null)
                {
                    if (___m_itemContainer.HasContents())
                    {
                        __result = false;
                        return false;
                    }
                    AssembledDefinitionNode assembledDefinitionNode = new IngredientAssembledNode(___m_preparationContainer.m_ingredientOrderNode);
                    __result = AssembledNodeTransfer.CanCombineWithContents(assembledDefinitionNode, _container);
                    return false;
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerPreparationContainer), "TransferToContainer")]
        private static bool ServerPreparationContainer_TransferToContainer_Patch(ICarrierPlacement _carrier, IIngredientContents _container, bool _dontRemove,
            ServerIngredientContainer ___m_itemContainer, PreparationContainer ___m_preparationContainer)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            if (_container as MonoBehaviour != null)
            {
                GameObject container = (_container as MonoBehaviour).gameObject;
                if (container.RequestComponent<ServerMixableContainer>() != null ||
                    container.RequestComponent<ServerCookableContainer>() != null)
                {
                    if (___m_itemContainer.HasContents())
                        return false;
                    AssembledDefinitionNode assembledDefinitionNode = new IngredientAssembledNode(___m_preparationContainer.m_ingredientOrderNode);
                    if (_dontRemove)
                    {
                        assembledDefinitionNode = assembledDefinitionNode.Simpilfy();
                    }
                    AssembledNodeTransfer.CombineWithContents(assembledDefinitionNode, _container, _dontRemove);
                    if (!_dontRemove)
                    {
                        _carrier.DestroyCarriedItem();
                    }
                    return false;
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerPlate), "CanTransferToContainer")]
        private static bool ServerPlate_CanTransferToContainer_Patch(ServerPlate __instance, IIngredientContents _container, ref bool __result,
             ServerIngredientContainer ___m_ingredientContainer)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            bool flag = false;
            if (_container as MonoBehaviour != null)
            {
                GameObject container = (_container as MonoBehaviour).gameObject;
                if (container.RequestComponent<ServerMixableContainer>() != null ||
                    container.RequestComponent<ServerCookableContainer>() != null)
                {
                    flag = true;
                }
            }
            if (!flag) return true;
            if (!__instance.IsReserved() && ___m_ingredientContainer.GetContentsCount() > 0 && _container.CanTakeContents(___m_ingredientContainer.GetContents()))
            {
                for (int i = 0; i < ___m_ingredientContainer.GetContentsCount(); i++)
                {
                    AssembledDefinitionNode contentsElement = ___m_ingredientContainer.GetContentsElement(i);
                    if (!AssembledNodeTransfer.CanCombineWithContents(contentsElement, _container))
                    {
                        __result = false;
                        return false;
                    }
                }
                __result = true;
                return false;
            }
            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerPlateStation), "GetReturnStation")]
        private static bool ServerPlateStation_GetReturnStation_Patch(ref ServerPlateReturnStation __result, PlatingStepData _plateType,
            ServerPlate ___m_plate, ServerPlateReturnStation[] ___m_serverReturnStations)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            bool isTray = ___m_plate != null && ___m_plate.GetComponent<Tray>() != null;
            int num = ___m_serverReturnStations.FindIndex_Predicate((ServerPlateReturnStation x) =>
            {
                if (x.GetPlatingStep() != _plateType) return false;
                PlateReturnStation plateReturnStation = x.GetComponent<PlateReturnStation>();
                if (plateReturnStation == null || plateReturnStation.m_stackPrefab == null) return false;
                PlateStackBase plateStackBase = plateReturnStation.m_stackPrefab.GetComponent<PlateStackBase>();
                if (plateStackBase == null) return false;
                GameObject plate = plateStackBase.m_platePrefab;
                if (plateStackBase is DirtyPlateStack)
                {
                    DirtyPlateStack dirtyPlateStack = plateStackBase as DirtyPlateStack;
                    if (dirtyPlateStack.m_washedPrefab != null)
                        plate = dirtyPlateStack.m_washedPrefab.GetComponent<CleanPlateStack>().m_platePrefab;
                }
                bool isTray2 = plate != null && plate.GetComponent<Tray>() != null;
                return isTray == isTray2;
            });
            if (num >= 0)
            {
                __result = ___m_serverReturnStations[num];
                return false;
            }
            __result = null;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BurritoCosmeticDecisions), "GetRenderPefabForNode")]
        private static void BurritoCosmeticDecisions_GetRenderPefabForNode_Patch(AssembledDefinitionNode _order,
            GameObject ___m_fullTortilla, GameObject ___m_emptyTortilla, OrderDefinitionNode ___m_tortillaOrderDefinition)
        {
            if (___m_emptyTortilla != ___m_fullTortilla) return;
            if (!AssembledDefinitionNode.Matching(_order, ___m_tortillaOrderDefinition)) return;
            ___m_emptyTortilla.SetActive(true);
        }

        // fix: allow toggle switch not using TriggerToggleOnAnimator
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClientTriggerToggleOnAnimator), "SetAnimatorState")]
        private static void ClientTriggerToggleOnAnimator_SetAnimatorState_Patch(bool _state,
            TriggerToggleOnAnimator ___m_triggerOnAnimator, ref bool ___m_currentValue)
        {
            if (___m_triggerOnAnimator.enabled && ___m_triggerOnAnimator.m_targetAnimator == null)
                ___m_currentValue = _state;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ServerTriggerToggleOnAnimator), "OnTrigger")]
        private static void ServerTriggerToggleOnAnimator_OnTrigger_Patch(ServerTriggerToggleOnAnimator __instance, string _trigger,
            TriggerToggleOnAnimator ___m_triggerOnAnimator, TriggerToggleOnAnimatorMessage ___m_data)
        {
            if (___m_triggerOnAnimator.enabled && ___m_triggerOnAnimator.m_targetAnimator == null && ___m_triggerOnAnimator.m_triggerToReceive == _trigger)
            {
                ___m_data.m_value = !___m_data.m_value;
                __instance.SendServerEvent(___m_data);
            }
        }

        // fix: roasting tray rotates wrong ingredient models
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RoastingTrayCosmeticDecisions), "RepositionRenderChildren")]
        private static bool RoastingTrayCosmeticDecisions_RepositionRenderChildren_Patch(
            RoastingTrayCosmeticDecisions __instance, List<GameObject> nodes, int _totalSections,
            Vector2 ___m_modelOffsetXZ)
        {
            if (nodes.Count <= 1)
            {
                return false;
            }
            Quaternion quaternion = Quaternion.Euler(0f, -360f / (float)_totalSections, 0f);
            Vector3 vector = new Vector3(___m_modelOffsetXZ.x, 0f, ___m_modelOffsetXZ.y);
            Quaternion quaternion2 = Quaternion.identity;
            for (int i = 0; i < nodes.Count; i++)
            {
                Transform child = nodes[i].transform;
                child.localPosition = vector;
                child.localRotation = quaternion2;
                vector = quaternion * vector;
                quaternion2 = quaternion * quaternion2;
            }
            return false;
        }

        // fix: collider may have been destroyed
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ServerCookingRegion), "UpdateSynchronising")]
        private static IEnumerable<CodeInstruction> ServerCookingRegion_UpdateSynchronising_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            object continueTarget = codes[40].operand;
            var instructionsToInject = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldloc_2), // 取出刚刚 stloc.2 存入的 collider
                new CodeInstruction(OpCodes.Ldnull),  // 压入 null
                // 调用 Unity 重载的 == 运算符
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(UnityEngine.Object), "op_Equality", new[] { typeof(UnityEngine.Object), typeof(UnityEngine.Object) })),
                new CodeInstruction(OpCodes.Brtrue, continueTarget) // 如果等于 null，跳转到 continue 的目标
            };
            codes.InsertRange(23, instructionsToInject);
            return codes;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ClientCookingRegion), "UpdateSynchronising")]
        private static IEnumerable<CodeInstruction> ClientCookingRegion_UpdateSynchronising_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            object continueTarget = codes[88].operand;
            var instructionsToInject = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldloc_S, (byte)4),
                new CodeInstruction(OpCodes.Ldnull),  // 压入 null
                // 调用 Unity 重载的 == 运算符
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(UnityEngine.Object), "op_Equality", new[] { typeof(UnityEngine.Object), typeof(UnityEngine.Object) })),
                new CodeInstruction(OpCodes.Brtrue, continueTarget) // 如果等于 null，跳转到 continue 的目标
            };
            codes.InsertRange(76, instructionsToInject);
            return codes;
        }

        // fix: can't wash clean stack or stack of wrong type
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerWashingStation), "OnItemAdded")]
        private static bool ServerWashingStation_OnItemAdded_Patch(ServerWashingStation __instance, IAttachment _attachment)
        {
            ServerHandlePickupReferral m_handlePickupReferral = __instance.GetComponent<ServerHandlePickupReferral>();
            WashingStation m_washingStation = __instance.GetComponent<WashingStation>();
            ServerAttachStation m_serverAttachStation = __instance.GetComponent<ServerAttachStation>();

            if (m_handlePickupReferral != null)
            {
                m_handlePickupReferral.SetHandlePickupReferree(null);
            }
            GameObject gameObject = (_attachment as MonoBehaviour).gameObject;
            DirtyPlateStack dirtyPlateStack = gameObject.GetComponent<DirtyPlateStack>();
            if (dirtyPlateStack != null)
            {
                GameObject m_stackPrefab = m_washingStation.m_dryingStation.m_stackPrefab;
                if (m_stackPrefab != null)
                {
                    GameObject m_platePrefab = m_stackPrefab.GetComponent<CleanPlateStack>().m_platePrefab;
                    if (m_platePrefab != null)
                    {
                        PlatingStepData platingStepData = m_platePrefab.GetComponent<Plate>().m_platingStep;
                        if (platingStepData != null && platingStepData != dirtyPlateStack.m_plateType)
                            return false;
                        GameObject plate1 = dirtyPlateStack.m_washedPrefab.GetComponent<CleanPlateStack>().m_platePrefab;
                        bool isTray1 = plate1 != null && plate1.GetComponent<Tray>() != null;
                        bool isTray2 = m_platePrefab.GetComponent<Tray>() != null;
                        if (isTray1 != isTray2)
                            return false;
                    }
                }
                return true;
            }
            return false;
        }

        // fix disconnection when sending a message of size 255
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MessageBatcher), "IsSizeSupported")]
        private static bool MessageBatcher_IsSizeSupported_Patch(ref bool __result, int size)
        {
            __result = size <= 254;
            return false;
        }

        // add min/maxOrderCount
        [HarmonyPostfix]
        [HarmonyPatch(
            typeof(ServerOrderControllerBase),
            MethodType.Constructor,
            new Type[] { typeof(RoundDataBase), typeof(int), typeof(VoidGeneric<OrderID>), typeof(VoidGeneric<OrderID>) })]
        private static void ServerOrderControllerBase_Constructor_Patch(ref int ___m_maxOrdersAllowed)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene || PseudoPrefabManager.stub == null) return;
            ___m_maxOrdersAllowed = PseudoPrefabManager.stub.levelInfo.maxOrderCount;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ServerOrderControllerBase), "Update")]
        private static IEnumerable<CodeInstruction> ServerOrderControllerBase_Update_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            MethodInfo targetMethod = AccessTools.Method(typeof(LevelEditorPatch), "GetMinOrderCount");
            int targetIndex = 71;
            if (targetIndex < codes.Count && codes[targetIndex].opcode == OpCodes.Ldc_I4_2)
            {
                codes[targetIndex].opcode = OpCodes.Call;
                codes[targetIndex].operand = targetMethod;
            }
            return codes;
        }

        private static int GetMinOrderCount()
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene || PseudoPrefabManager.stub == null) return 2;
            return PseudoPrefabManager.stub.levelInfo.minOrderCount;
        }

        // fix utensil content color of ingredients with multiple cooking steps
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ClientContentsCosmeticDecisions), "GetNewColour")]
        private static void ClientContentsCosmeticDecisions_GetNewColour_Patch(ref AssembledDefinitionNode[] _contents)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;

            List<IngredientAssembledNode> ingredients = new List<IngredientAssembledNode>();
            foreach (AssembledDefinitionNode node in _contents)
                ingredients.AddRange(GetAllIngredients(node));
            _contents = ingredients.ToArray();
        }

        private static List<IngredientAssembledNode> GetAllIngredients(AssembledDefinitionNode node)
        {
            List<IngredientAssembledNode> ingredients = new List<IngredientAssembledNode>();
            if (node is IngredientAssembledNode)
                ingredients.Add(node as IngredientAssembledNode);
            else if (node is CompositeAssembledNode)
            {
                foreach (AssembledDefinitionNode node1 in (node as CompositeAssembledNode).m_composition)
                    ingredients.AddRange(GetAllIngredients(node1));
            }
            return ingredients;
        }

        // fix glass has small capacity
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Plate), "Awake")]
        private static void Plate_Awake_Patch(Plate __instance)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;
            IngredientContainer ingredientContainer = __instance.GetComponent<IngredientContainer>();
            if (ingredientContainer != null)
            {
                ingredientContainer.m_capacity = 100;
            }
            // glass
            if (__instance.m_platingStep.name == "Glass" && __instance.m_platingStep.m_uID == 1740450)
            {
                BoxCollider collider = __instance.GetComponent<BoxCollider>();
                collider.center = new Vector3(0f, 0.36f, 0f);
                collider.size = new Vector3(0.5f, 0.73f, 0.5f);
            }
        }

        // fix large burgers' collider
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BurgerBunCosmeticDecisions), "LayoutContents")]
        private static void BurgerBunCosmeticDecisions_LayoutContents_Patch(BurgerBunCosmeticDecisions __instance, CompositeAssembledNode _composite)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return;
            float height = 0f;
            for (int i = 0; i < _composite.m_composition.Length; i++)
            {
                GameObject burgerPrefab = BurgerBunCosmeticDecisions_GetBurgerPrefab(__instance, _composite.m_composition[i]);
                if (burgerPrefab != null)
                {
                    MeshFilter meshFilter = burgerPrefab.RequireComponentRecursive<MeshFilter>();
                    float y = meshFilter.sharedMesh.bounds.size.y;
                    height += y * burgerPrefab.transform.localScale.y;
                }
            }
            Transform parent = __instance.transform.parent;
            if (parent != null && parent.GetComponent<PreparationContainer>() != null && parent.GetComponent<BoxCollider>() != null)
            {
                BoxCollider collider = parent.GetComponent<BoxCollider>();
                collider.size = collider.size.WithY(height + 0.35f);
                collider.center = collider.center.WithY(height / 2 + 0.175f);
            }
        }

        // allow multiple cooking steps (e.g., pot cooked -> fryingpan)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(AssembledNodeTransfer), "CanCombineWithContents")]
        private static bool AssembledNodeTransfer_CanCombineWithContents_Patch(AssembledDefinitionNode _ingredientToAdd, IIngredientContents _container, ref bool __result)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            if (_container as MonoBehaviour != null)
            {
                if ((_container as MonoBehaviour).gameObject.RequestComponent<ServerMixableContainer>() != null)
                {
                    ServerMixableContainer serverMixableContainer = (_container as MonoBehaviour).gameObject.RequestComponent<ServerMixableContainer>();
                    AssembledDefinitionNode assembledDefinitionNode = _ingredientToAdd.Simpilfy();
                    CookedCompositeAssembledNode cookedCompositeAssembledNode = assembledDefinitionNode as CookedCompositeAssembledNode;
                    if (cookedCompositeAssembledNode != null)
                    {
                        if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Burnt)
                        {
                            __result = false;
                            return false;
                        }
                        if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked)
                        {
                            __result = serverMixableContainer.CanTransferPremixedContents(new AssembledDefinitionNode[1] { cookedCompositeAssembledNode }, 0f);
                            return false;
                        }
                    }
                    return true;
                }
                // _container is not a mixbowl and _ingredientToAdd is unmixed
                if (_ingredientToAdd is MixedCompositeAssembledNode)
                {
                    MixedCompositeAssembledNode mixedCompositeAssembledNode = _ingredientToAdd as MixedCompositeAssembledNode;
                    if (mixedCompositeAssembledNode.m_progress != MixedCompositeOrderNode.MixingProgress.Mixed)
                    {
                        __result = false;
                        return false;
                    }
                }
                if ((_container as MonoBehaviour).gameObject.RequestComponent<ServerCookableContainer>() != null)
                {
                    ServerCookableContainer serverCookableContainer = (_container as MonoBehaviour).gameObject.RequestComponent<ServerCookableContainer>();
                    if (_ingredientToAdd is CookedCompositeAssembledNode)
                    {
                        CookedCompositeAssembledNode cookedCompositeAssembledNode = _ingredientToAdd as CookedCompositeAssembledNode;
                        ServerCookingHandler serverCookingHandler = serverCookableContainer.GetCookingHandler();
                        if (serverCookingHandler != null && cookedCompositeAssembledNode.m_cookingStep.m_uID != serverCookingHandler.AccessCookingType.m_uID)
                        {
                            if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Burnt)
                            {
                                __result = false;
                                return false;
                            }
                            if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked)
                            {
                                __result = serverCookableContainer.CanTransferPrecookedContents(new AssembledDefinitionNode[1] { _ingredientToAdd }, 0f);
                                return false;
                            }
                        }
                    }
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(AssembledNodeTransfer), "CombineWithContents")]
        private static bool AssembledNodeTransfer_CombineWithContents_Patch(AssembledDefinitionNode _ingredientToAdd, IIngredientContents _container, bool _dontUpdate)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;
            
            if (_container as MonoBehaviour != null && (_container as MonoBehaviour).gameObject.RequestComponent<ServerMixableContainer>() != null)
            {
                ServerMixableContainer serverMixableContainer = (_container as MonoBehaviour).gameObject.RequestComponent<ServerMixableContainer>();
                AssembledDefinitionNode assembledDefinitionNode = _ingredientToAdd.Simpilfy();
                CookedCompositeAssembledNode cookedCompositeAssembledNode = assembledDefinitionNode as CookedCompositeAssembledNode;
                if (cookedCompositeAssembledNode != null)
                {
                    if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Burnt)
                        return false;
                    if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked)
                    {
                        serverMixableContainer.TransferPremixedContents(new AssembledDefinitionNode[1] { cookedCompositeAssembledNode }, 0f);
                        return false;
                    }
                }
                return true;
            }
            if (_container as MonoBehaviour != null && (_container as MonoBehaviour).gameObject.RequestComponent<ServerCookableContainer>() != null)
            {
                ServerCookableContainer serverCookableContainer = (_container as MonoBehaviour).gameObject.RequestComponent<ServerCookableContainer>();
                if (_ingredientToAdd is CookedCompositeAssembledNode)
                {
                    // patch
                    CookedCompositeAssembledNode cookedCompositeAssembledNode = _ingredientToAdd as CookedCompositeAssembledNode;
                    ServerCookingHandler serverCookingHandler = serverCookableContainer.GetCookingHandler();
                    if (serverCookingHandler != null && cookedCompositeAssembledNode.m_cookingStep.m_uID != serverCookingHandler.AccessCookingType.m_uID)
                    {
                        if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Burnt)
                            return false;
                        if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked)
                        {
                            serverCookableContainer.TransferPrecookedContents(new AssembledDefinitionNode[1] { _ingredientToAdd }, 0f);
                            return false;
                        }
                        if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Raw)
                        {
                            AssembledDefinitionNode[] recookFromNode1 = AssembledNodeTransfer_GetRecookFromNode(cookedCompositeAssembledNode, out _);
                            serverCookableContainer.TransferPrecookedContents(recookFromNode1, 0f);
                            return false;
                        }
                        return false;
                    }
                }
            }
            return true;
        }

        // allow multiple cooking station types for one cooking utensil
        static CookingStationType targetType = CookingStationType.Invalid;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClientCookingHandler), "GetRequiredStationType")]
        [HarmonyPatch(typeof(ServerCookingHandler), "GetRequiredStationType")]
        private static void CookingHandler_GetRequiredStationType_Patch(Component __instance, ref CookingStationType __result)
        {
            if (targetType == CookingStationType.Invalid) return;
            MultiCookingStationTypes multiCookingStationTypes = __instance.GetComponent<MultiCookingStationTypes>();
            if (multiCookingStationTypes != null && multiCookingStationTypes.MatchType(targetType))
            {
                __result = targetType;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ClientFurnaceOvenCosmeticDecisions), "IsOccupantValid")]
        [HarmonyPatch(typeof(ClientOvenCosmeticDecisions), "IsOccupantValid")]
        private static void ClientOvenCosmeticDecisions_IsOccupantValid_Patch(Component __instance)
        {
            CookingStation cookingStation = __instance.GetComponent<CookingStation>();
            targetType = cookingStation.m_stationType;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CookingStation), "CanAddItem")]
        private static void CookingStation_CanAddItem_Patch(CookingStation __instance)
        {
            targetType = __instance.m_stationType;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ServerCookingStation), "OnItemAdded")]
        [HarmonyPatch(typeof(ServerCookingStation), "OnItemRemoved")]
        private static void ServerCookingStation_OnItemAdded_Patch(ServerCookingStation __instance)
        {
            targetType = __instance.StationType;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ServerCookingUtensilRespawnBehaviour), "InvalidStationFilter")]
        private static void ServerCookingUtensilRespawnBehaviour_InvalidStationFilter_Patch(ServerCookingUtensilRespawnBehaviour __instance, ServerAttachStation _station, ref bool __result)
        {
            MixingHandler mixingHandler = __instance.GetComponent<MixingHandler>();
            CookingHandler cookingHandler = __instance.GetComponent<CookingHandler>();
            if (mixingHandler == null && cookingHandler != null)
            {
                CookingStation cookingStation = _station.gameObject.RequestComponent<CookingStation>();
                if (cookingStation != null && cookingStation.m_stationType != cookingHandler.m_stationType)
                {
                    MultiCookingStationTypes multiCookingStationTypes = __instance.GetComponent<MultiCookingStationTypes>();
                    if (multiCookingStationTypes != null && multiCookingStationTypes.MatchType(cookingStation.m_stationType))
                    {
                        __result = false;
                    }
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClientToastingForkCosmeticDecisions), "OnSurfacePlacement")]
        [HarmonyPatch(typeof(ServerToastingForkCosmeticDecisions), "OnSurfacePlacement")]
        private static void ToastingForkCosmeticDecisions_OnSurfacePlacement_Patch(Component __instance, Component _station,
            ToastingForkCosmeticDecisions ___m_cosmeticDecisions, ref Dictionary<string, Vector3> ___m_originalPositions)
        {
            if (__instance is ClientToastingForkCosmeticDecisions && 
                (ConnectionStatusPublicizer.IsHost() || !ConnectionStatusPublicizer.IsInSession()))
            {
                return;
            }
            if (_station != null && _station.gameObject != null)
            {
                CookingStation cookingStation = _station.gameObject.RequestComponent<CookingStation>();
                CookingHandler cookingHandler = __instance.GetComponent<CookingHandler>();
                MultiCookingStationTypes multiCookingStationTypes = __instance.GetComponent<MultiCookingStationTypes>();
                if (cookingStation != null &&
                    cookingStation.m_stationType != cookingHandler.m_stationType && // prevent double execution
                    multiCookingStationTypes != null && 
                    multiCookingStationTypes.MatchType(cookingStation.m_stationType))
                {
                    ___m_cosmeticDecisions.ApplyPositionOffsetToChilden(new Vector3(___m_cosmeticDecisions.m_surfaceAttachedOffset, 0f, 0f), ref ___m_originalPositions);
                }
            }
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(ClientFurnaceOvenCosmeticDecisions), "IsOccupantValid")]
        [HarmonyPatch(typeof(ClientOvenCosmeticDecisions), "IsOccupantValid")]
        [HarmonyPatch(typeof(CookingStation), "CanAddItem")]
        [HarmonyPatch(typeof(ServerCookingStation), "OnItemAdded")]
        [HarmonyPatch(typeof(ServerCookingStation), "OnItemRemoved")]
        private static void MultiCookingStationTypes_Patch_Finalizer()
        {
            targetType = CookingStationType.Invalid;
        }

        // fix: wrong type of plate (glass) can be placed in the sink
        [HarmonyPrefix]
        [HarmonyPatch(typeof(WashingStation), "CanHandlePlacement")]
        private static bool WashingStation_CanHandlePlacement_Patch(WashingStation __instance, ICarrier _carrier, ref bool __result)
        {
            GameObject gameObject = _carrier.InspectCarriedItem();
            DirtyPlateStack dirtyPlateStack = gameObject?.GetComponent<DirtyPlateStack>();

            if (dirtyPlateStack != null)
            {
                GameObject m_stackPrefab = __instance.m_dryingStation.m_stackPrefab;
                if (m_stackPrefab != null)
                {
                    GameObject m_platePrefab = m_stackPrefab.GetComponent<CleanPlateStack>().m_platePrefab;
                    if (m_platePrefab != null)
                    {
                        PlatingStepData platingStepData = m_platePrefab.GetComponent<Plate>().m_platingStep;
                        if (platingStepData != null && platingStepData == dirtyPlateStack.m_plateType)
                        {
                            GameObject plate1 = dirtyPlateStack.m_washedPrefab.GetComponent<CleanPlateStack>().m_platePrefab;
                            bool isTray1 = plate1 != null && plate1.GetComponent<Tray>() != null;
                            bool isTray2 = m_platePrefab.GetComponent<Tray>() != null;
                            __result = isTray1 == isTray2;
                            return false;
                        }
                    }
                }
            }
            __result = false;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ServerFireHazardSpawner), "Burn")]
        private static void ServerFireHazardSpawner_Burn_Patch(ServerFireHazardSpawner __instance,
            Rigidbody ___m_Rigidbody)
        {
            GridManager gridManager = GameUtils.GetGridManager(__instance.transform);
            GridIndex gridLocationFromPos = gridManager.GetGridLocationFromPos(___m_Rigidbody.position);
            GameObject gridOccupant = gridManager.GetGridOccupant(gridLocationFromPos);

            if (gridOccupant != null && gridOccupant.RequestComponent<FireHazard>() == null && gridOccupant.RequestComponent<Flammable>() != null)
            {
                ServerFlammable serverFlammable = gridOccupant.RequestComponent<ServerFlammable>();
                serverFlammable.Ignite();
            }
        }

        // fix: 1p initial chef may change after a new build
        // because GameObject.FindGameObjectsWithTag doesn't guarantee the order of the returned array
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(PlayerSwitchingManager), "InitialiseAvatars")]
        private static IEnumerable<CodeInstruction> PlayerSwitchingManager_InitialiseAvatars_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            MethodInfo targetMethod = AccessTools.Method(typeof(LevelEditorPatch), "FindGameObjectsWithTagPlayerPatch");
            codes[0] = new CodeInstruction(OpCodes.Nop);
            codes[1] = new CodeInstruction(OpCodes.Call, targetMethod);
            return codes;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(ClientKitchenLoader), "AssignChefOwnershipFromNetwork")]
        private static void ClientKitchenLoader_AssignChefOwnershipFromNetwork_Patch()
        {
            gameObjectsWithTagPlayer = GameObject.FindGameObjectsWithTag("Player")
                .OrderBy(x => x.GetComponent<PlayerIDProvider>().GetID()).ToArray();
        }

        private static GameObject[] gameObjectsWithTagPlayer;

        private static GameObject[] FindGameObjectsWithTagPlayerPatch()
        {
            GameObject[] array = !PseudoPrefabManagerBase.IsInCustomScene ? 
                GameObject.FindGameObjectsWithTag("Player") : gameObjectsWithTagPlayer;
            gameObjectsWithTagPlayer = null;
            return array;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ClientTrayCosmeticDecisions), "OnOrderCompositionChanged")]
        private static IEnumerable<CodeInstruction> ClientTrayCosmeticDecisions_OnOrderCompositionChanged_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            codes.InsertRange(62, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(ClientTrayCosmeticDecisions), "m_containers")),
                new CodeInstruction(OpCodes.Ldloc_1),
                new CodeInstruction(OpCodes.Ldelem_Ref),
                new CodeInstruction(OpCodes.Ldc_I4_1),
                new CodeInstruction(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), "SetActive", new[] { typeof(bool) })),
            });
            return codes;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ClientCookableContainer), "StartSynchronising")]
        private static IEnumerable<CodeInstruction> ClientCookableContainer_StartSynchronising_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var instructionsToInsert = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldloc_1),
                new CodeInstruction(OpCodes.Ldc_I4_1),
                new CodeInstruction(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), "SetActive", new[] { typeof(bool) }))
            };
            codes.InsertRange(54, instructionsToInsert);
            return codes;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ClientAttachedOrderCosmeticDecisions), "OnOrderCompositionChanged")]
        private static IEnumerable<CodeInstruction> ClientAttachedOrderCosmeticDecisions_OnOrderCompositionChanged_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var instructionsToInsert = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldarg_0), 
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(ClientAttachedOrderCosmeticDecisions), "m_container")),
                new CodeInstruction(OpCodes.Ldc_I4_1), 
                new CodeInstruction(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), "SetActive", new[] { typeof(bool) }))
            };
            codes.InsertRange(50, instructionsToInsert);
            return codes;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(ClientPreparationContainer), "StartSynchronising")]
        private static IEnumerable<CodeInstruction> ClientPreparationContainer_StartSynchronising_Patch(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var instructionsToInsert = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldloc_1),
                new CodeInstruction(OpCodes.Ldc_I4_1),
                new CodeInstruction(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), "SetActive", new[] { typeof(bool) }))
            };
            codes.InsertRange(43, instructionsToInsert);
            return codes;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SpawnableEntityCollection), "SpawnEntity")]
        private static void SpawnableEntityCollection_SpawnEntity_Patch(GameObject __result)
        {
            if (!PseudoPrefabManager.isInCustomLevel) return;

            if (__result != null)
                __result.SetActive(true);
        }

        private static readonly FieldInfo fieldInfo_ClientTriggerZone_m_occupied = typeof(ClientTriggerZone).GetField("m_occupied", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClientSynchroniserBase), "ApplyServerEvent")]
        private static void ClientTriggerZone_Patch(ClientSynchroniserBase __instance, Serialisable serialisable)
        {
            if (__instance.GetType() == typeof(ClientTriggerZone))
            {
                var message = (TriggerZoneMessage)serialisable;
                fieldInfo_ClientTriggerZone_m_occupied.SetValue(__instance, message.m_occupied);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ServerTriggerZone), "OnTriggerEnter")]
        [HarmonyPatch(typeof(ServerTriggerZone), "OnTriggerExit")]
        private static void ServerTriggerZone_Patch(ServerTriggerZone __instance)
        {
            ServerTriggerZone_SyncOccupied(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MixableContainer), "AllowItemPlacement")]
        private static bool MixableContainer_AllowItemPlacement_Patch(MixableContainer __instance, ref bool __result, GameObject _object, PlacementContext _context, OrderDefinitionNode[] _orderDefinitionNodes, bool _overMixed, float _cookingProgress)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            if (_orderDefinitionNodes.IsEmpty() || _overMixed || _cookingProgress != 0f)
            {
                __result = false;
                return false;
            }
            IOrderDefinition orderDefinition = _object.RequestInterface<IOrderDefinition>();
            if (orderDefinition == null)
            {
                __result = false;
                return false;
            }

            // glass to blender -> false
            if (_object.GetComponent<Plate>() != null &&
                __instance.GetComponent<BlenderCosmeticDecisions>() != null)
            {
                __result = false;
                return false;
            }

            AssembledDefinitionNode assembledDefinitionNode = orderDefinition.GetOrderComposition();
            if (_object.RequestComponent<MixableContainer>() != null)
            {
                // IOrderDefinition is a ServerCookableContainer for mixbowl or ServerMixableContainer for blender 
                if (assembledDefinitionNode is CookedCompositeAssembledNode)
                {
                    CookedCompositeAssembledNode cookedCompositeAssembledNode = assembledDefinitionNode as CookedCompositeAssembledNode;
                    if (cookedCompositeAssembledNode.m_progress != CookedCompositeOrderNode.CookingProgress.Raw)
                    {
                        __result = false;
                        return false;
                    }
                    assembledDefinitionNode = cookedCompositeAssembledNode.m_composition[0];
                }
                if (assembledDefinitionNode is MixedCompositeAssembledNode)
                {
                    MixedCompositeAssembledNode mixedCompositeAssembledNode = assembledDefinitionNode as MixedCompositeAssembledNode;
                    if (mixedCompositeAssembledNode.m_progress == MixedCompositeOrderNode.MixingProgress.OverMixed)
                    {
                        __result = false;
                        return false;
                    }
                }
            }
            else if (
                __instance.transform.parent.GetComponentInParent<OvenCosmeticDecisions>() != null ||
                __instance.transform.parent.GetComponent<FurnaceOvenCosmeticDecisions>() != null)
            {
                __result = false;
                return false;
            }

            if (assembledDefinitionNode is CookedCompositeAssembledNode)
            {
                CookedCompositeAssembledNode cookedCompositeAssembledNode = assembledDefinitionNode as CookedCompositeAssembledNode;
                if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Burnt)
                {
                    __result = false;
                    return false;
                }
                if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked)
                {
                    for (int i = 0; i < _orderDefinitionNodes.Length; i++)
                    {
                        if (AssembledDefinitionNode.Matching(cookedCompositeAssembledNode, _orderDefinitionNodes[i]))
                        {
                            __result = true;
                            return false;
                        }
                    }
                    __result = false;
                    return false;
                }
            }
            if (assembledDefinitionNode is CompositeAssembledNode)
            {
                CompositeAssembledNode compositeAssembledNode = assembledDefinitionNode as CompositeAssembledNode;
                foreach (AssembledDefinitionNode composition in compositeAssembledNode.m_composition)
                {
                    bool flag = false;
                    for (int i = 0; i < _orderDefinitionNodes.Length; i++)
                    {
                        if (AssembledDefinitionNode.Matching(composition, _orderDefinitionNodes[i]))
                        {
                            flag = true;
                            break;
                        }
                    }
                    if (!flag)
                    {
                        __result = false;
                        return false;
                    }
                }
                __result = true;
                return false;
            }

            for (int i = 0; i < _orderDefinitionNodes.Length; i++)
            {
                if (AssembledDefinitionNode.Matching(assembledDefinitionNode, _orderDefinitionNodes[i]))
                {
                    __result = true;
                    return false;
                }
            }
            __result = false;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CookableContainer), "AllowItemPlacement")]
        private static bool CookableContainer_AllowItemPlacement_Patch(CookableContainer __instance, ref bool __result, GameObject _object, IBaseCookable _iCookingHandler)
        {
            if (!PseudoPrefabManagerBase.IsInCustomScene) return true;

            if (__instance.m_approvedContentsList == null || _iCookingHandler.IsBurning())
            {
                __result = false;
                return false;
            }
            IOrderDefinition orderDefinition = _object.RequestInterface<IOrderDefinition>();
            if (orderDefinition == null)
            {
                __result = false;
                return false;
            }

            // different utensil type && cooked -> false
            AssembledDefinitionNode assembledDefinitionNode = orderDefinition.GetOrderComposition();
            if (assembledDefinitionNode is CookedCompositeAssembledNode)
            {
                CookedCompositeAssembledNode cookedCompositeAssembledNode = assembledDefinitionNode as CookedCompositeAssembledNode;
                if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Burnt)
                {
                    __result = false;
                    return false;
                }
                // plated foods can't be returned to the utensil except for fryingpan
                // also except for hotpot
                if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked &&
                    _object.GetComponent<Plate>() != null &&
                    cookedCompositeAssembledNode.m_cookingStep.m_uID == _iCookingHandler.AccessCookingType.m_uID)
                {
                    if (__instance.m_cosmeticsPrefab == null || __instance.m_cosmeticsPrefab.GetComponent<WokCosmeticDecisions>() == null)
                    {
                        if (cookedCompositeAssembledNode.m_composition != null &&
                            cookedCompositeAssembledNode.m_composition.Length > 1)
                        {
                            __result = false;
                            return false;
                        }
                        if (__instance.m_cosmeticsPrefab == null || __instance.m_cosmeticsPrefab.GetComponent<FryingPanCosmeticDecisions>() == null)
                        {
                            __result = false;
                            return false;
                        }
                    }
                }
                // cooked cake can't transfer to another mixbowl
                if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked &&
                    cookedCompositeAssembledNode.m_cookingStep.m_uID == _iCookingHandler.AccessCookingType.m_uID &&
                    _object.GetComponent<MixableContainer>() != null)
                {
                    __result = false;
                    return false;
                }
                if (cookedCompositeAssembledNode.m_progress == CookedCompositeOrderNode.CookingProgress.Cooked &&
                    cookedCompositeAssembledNode.m_cookingStep.m_uID != _iCookingHandler.AccessCookingType.m_uID)
                {
                    __result = __instance.m_approvedContentsList.GetPrefabForNode(cookedCompositeAssembledNode) != null;
                    return false;
                }
            }
            if (assembledDefinitionNode is CompositeAssembledNode)
            {
                CompositeAssembledNode compositeAssembledNode = assembledDefinitionNode as CompositeAssembledNode;
                if (compositeAssembledNode.m_composition.Length == 0)
                {
                    __result = false;
                    return false;
                }
                foreach (AssembledDefinitionNode composition in compositeAssembledNode.m_composition)
                {
                    if (__instance.m_approvedContentsList.GetPrefabForNode(composition) == null)
                    {
                        __result = false;
                        return false;
                    }
                }
                __result = true;
                return false;
            }

            __result = __instance.m_approvedContentsList.GetPrefabForNode(orderDefinition.GetOrderComposition()) != null;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClientFryingContentsCosmeticDecisions), "StartSynchronising")]
        private static void ClientFryingContentsCosmeticDecisions_StartSynchronising_Patch(ClientFryingContentsCosmeticDecisions __instance,
            ref Renderer ___m_renderer)
        {
            ___m_renderer = __instance.gameObject.RequireComponentRecursive<Renderer>();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EntitySerialisationRegistry), "AddSynchronisedType", new Type[] { typeof(Type), typeof(SynchroniserConfig) })]
        private static bool EntitySerialisationRegistry_AddSynchronisedType_Patch(EntitySerialisationRegistry __instance, Type gameType)
        {
            if (gameType == typeof(HeldItemMeshVisibility))
            {
                __instance.AddSynchronisedType(
                    typeof(HeldItemMeshVisibility), new SynchroniserConfig[]
                    {
                        new SynchroniserConfig(InstancesPerGameObject.Single,
                        typeof(ServerHeldItemMeshVisibility),
                        typeof(ClientHeldItemMeshVisibility))
                    });
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MultiplayerController), "StartSynchronisation")]
        private static void MultiplayerController_StartSynchronisation_Patch()
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return;
            PseudoPrefabManagerBase.SetupAfterStartSynchronisingAllPseudoPrefabs();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SetupCustomPrefabStub), "Awake")]
        public static void SetupCustomPrefabStub_Awake_Patch(SetupCustomPrefabStub __instance)
        {
            if (__instance.GetType() == typeof(SetupCustomCounterStub) &&
                __instance.GetComponent<SetupCustomCounter>() == null)
                __instance.gameObject.AddComponent<SetupCustomCounter>();
            else if (__instance.GetType() == typeof(SetupCustomIngredientStub) &&
                __instance.GetComponent<SetupCustomIngredient>() == null)
                __instance.gameObject.AddComponent<SetupCustomIngredient>();
            else if (__instance.GetType() == typeof(SetupCustomSinkStub) &&
                __instance.GetComponent<SetupCustomSink>() == null)
                __instance.gameObject.AddComponent<SetupCustomSink>();
            else if (__instance.GetType() == typeof(SetupCustomTrayStub) &&
                __instance.GetComponent<SetupCustomTray>() == null)
                __instance.gameObject.AddComponent<SetupCustomTray>();
            else if (__instance.GetType() == typeof(SetupCustomUtensilStub) &&
                __instance.GetComponent<SetupCustomUtensil>() == null)
                __instance.gameObject.AddComponent<SetupCustomUtensil>();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(WorldMapPseudoPrefabManagerStub), "Awake")]
        private static void WorldMapPseudoPrefabManagerStub_Awake_Patch(WorldMapPseudoPrefabManagerStub __instance)
        {
            WorldMapPseudoPrefabManager.Awake(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(WorldMapPseudoPrefabManagerStub), "OnDestroy")]
        private static void WorldMapPseudoPrefabManagerStub_OnDestroy_Patch(WorldMapPseudoPrefabManagerStub __instance)
        {
            WorldMapPseudoPrefabManager.OnDestroy(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PseudoPrefabManagerStub), "Awake")]
        private static void PseudoPrefabManagerStub_Awake_Patch(PseudoPrefabManagerStub __instance)
        {
            PseudoPrefabManager.Awake(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PseudoPrefabManagerStub), "OnDestroy")]
        private static void PseudoPrefabManagerStub_OnDestroy_Patch(PseudoPrefabManagerStub __instance)
        {
            PseudoPrefabManager.OnDestroy(__instance);
        }

        // fix: clean plate flashes at (0,?,0) when a clean plate stack spawns it
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Stack), "RefreshStackTransforms")]
        private static bool Stack_RefreshStackTransforms_Patch(Stack __instance, ref List<GameObject> _objects)
        {
            _objects.RemoveAll((GameObject x) => x == null);
            float num = 0f;
            for (int i = 0; i < _objects.Count; i++)
            {
                GameObject gameObject = _objects[i];
                Transform transform = gameObject.transform;
                if (transform.parent == __instance.GetAttachPoint(gameObject))
                {
                    transform.localRotation = Quaternion.identity;
                    transform.localPosition = new Vector3(0f, num, 0f);
                }
                num += __instance.m_heightOffset;
            }
            return false;
        }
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

    public static class ReversePatch
    {
        public static void Patch(Harmony harmony)
        {
            List<ReversePatchPair> patches = new List<ReversePatchPair>
            {
                new ReversePatchPair(
                    AccessTools.Method(typeof(GameUtils), "GetAllOrderNodes"),
                    AccessTools.Method(typeof(ReversePatch), nameof(GameUtils_GetAllOrderNodes))),
                new ReversePatchPair(
                    AccessTools.Method(typeof(AssembledNodeTransfer), "GetRecookFromNode"),
                    AccessTools.Method(typeof(ReversePatch), nameof(AssembledNodeTransfer_GetRecookFromNode))),
                new ReversePatchPair(
                    AccessTools.Method(typeof(BurgerBunCosmeticDecisions), "GetBurgerPrefab"),
                    AccessTools.Method(typeof(ReversePatch), nameof(BurgerBunCosmeticDecisions_GetBurgerPrefab))),
                new ReversePatchPair(
                    AccessTools.Method(typeof(ServerTriggerZone), "SyncOccupied"),
                    AccessTools.Method(typeof(ReversePatch), nameof(ServerTriggerZone_SyncOccupied))),
                new ReversePatchPair(
                    AccessTools.Method(typeof(ServerPreparationContainer), "GetOrderDefinitionOfCarriedItem"),
                    AccessTools.Method(typeof(ReversePatch), nameof(ServerPreparationContainer_GetOrderDefinitionOfCarriedItem))),
            };

            foreach (var patch in patches)
            {
                harmony.CreateReversePatcher(patch.Original, patch.Stub).Patch();
                DIYLevelPlugin.Log("Reverse Patched: " + patch.Original.FullDescription() + " -> " +patch.Stub.FullDescription());
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static OrderDefinitionNode[] GameUtils_GetAllOrderNodes()
        {
            throw new NotImplementedException("It should be replaced by Harmony");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static AssembledDefinitionNode[] AssembledNodeTransfer_GetRecookFromNode(CookedCompositeAssembledNode _cookednode, out float _progress)
        {
            throw new NotImplementedException("It should be replaced by Harmony");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static GameObject BurgerBunCosmeticDecisions_GetBurgerPrefab(BurgerBunCosmeticDecisions instance, AssembledDefinitionNode _providedNode)
        {
            throw new NotImplementedException("It should be replaced by Harmony");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ServerTriggerZone_SyncOccupied(ServerTriggerZone instance)
        {
            throw new NotImplementedException("It should be replaced by Harmony");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static AssembledDefinitionNode[] ServerPreparationContainer_GetOrderDefinitionOfCarriedItem(
            ServerPreparationContainer instance, GameObject _carriedItem)
        {
            throw new NotImplementedException("It should be replaced by Harmony");
        }

        public class ReversePatchPair
        {
            public MethodInfo Original { get; }
            public MethodInfo Stub { get; }

            public ReversePatchPair(MethodInfo original, MethodInfo stub)
            {
                Original = original;
                Stub = stub;
            }
        }
    }
}
