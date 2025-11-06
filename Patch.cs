using AssetBundles;
using GameModes.Horde;
using HarmonyLib;
using LevelEditorStub;
using OC2DIYLevel.Extension;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using Team17.Online.Multiplayer;
using Team17.Online.Multiplayer.Messaging;
using UnityEngine;



namespace OC2DIYLevel
{
    public static class Patch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MetaGameProgress), "GetDLCSeen")]
        private static bool MetaGameProgress_GetDLCSeen_Patch(DLCFrontendData _data, ref bool __result)
        {
            if (_data == DIYLevelEntryUI.testDLCFrontendData && _data != null)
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
            if (_data == DIYLevelEntryUI.testDLCFrontendData && _data != null)
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(FrontendDLCMenu), "OnLoadGameButtonPressed")]
        [HarmonyPatch(typeof(FrontendDLCMenu), "OnNewGameButtonPressed")]
        private static bool FrontendDLCMenu_OnNewGameButtonPressed_Patch(DLCFrontendData dlcData)
        {
            if (dlcData == DIYLevelEntryUI.testDLCFrontendData && dlcData != null
                && AnalyticsPublicizer.IsServer())
            {
                DIYLevelEntryUI.ShowLevelSelectionMenu.Invoke();
                //DIYLevelAssetBundleManager.LoadLevelServer("s_test_level_2");
                return false;
            }
            return true;
        }







        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClientFryingContentsCosmeticDecisions), "StartSynchronising")]
        private static void ClientFryingContentsCosmeticDecisions_StartSynchronising_Patch(ClientFryingContentsCosmeticDecisions __instance)
        {
            typeof(ClientFryingContentsCosmeticDecisions)
                .GetField("m_renderer", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(__instance, __instance.gameObject.RequireComponentRecursive<Renderer>());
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
            PseudoPrefabManager.SetupAfterStartSynchronisingAllPseudoPrefabs();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PseudoPrefabManagerStub), "Awake")]
        private static void PseudoPrefabManagerStub_Awake_Patch(PseudoPrefabManagerStub __instance)
        {
            PseudoPrefabManager.Awake(__instance);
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
                int index = kv.Value.levelInfos.FindIndex_Predicate(x => x.sceneName == assetBundleName);
                if (index != -1)
                {
                    diyLevelPath = kv.Key;
                    return;
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(AssetBundleManager), "LoadDependencies")]
        private static bool AssetBundleManager_LoadDependencies_Patch(string assetBundleName, bool async)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return true;
            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
                int index = kv.Value.levelInfos.FindIndex_Predicate(x => x.sceneName == assetBundleName);
                if (index != -1)
                {
                    string[] dependencies = kv.Value.levelInfos[index].dependencies;
                    AssetBundleManifest m_AssetBundleManifest = (AssetBundleManifest)typeof(AssetBundleManager)
                        .GetField("m_AssetBundleManifest", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                        .GetValue(null);
                    Dictionary<string, string[]> m_Dependencies = (Dictionary<string, string[]>)typeof(AssetBundleManager)
                        .GetField("m_Dependencies", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                        .GetValue(null);
                    string[] allDependencies = dependencies.SelectMany(x => m_AssetBundleManifest.GetAllDependencies(x)).Distinct().ToArray();
                    if (!m_Dependencies.ContainsKey(assetBundleName))
                    {
                        m_Dependencies.Add(assetBundleName, allDependencies);
                    }
                    for (int j = 0; j < allDependencies.Length; j++)
                    {
                        typeof(AssetBundleManager)
                            .GetMethod("LoadAssetBundleInternal", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                            .Invoke(null, new object[] { allDependencies[j], async, false });
                    }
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
                    DIYLevelAssetBundleManager.LoadLevelClientPatch(kv.Value, assetBundleName);
                    return;
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MetaGameProgress), "ByteLoad")]
        public static void MetaGameProgress_ByteLoad_Patch()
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
    }

    public static class ServerMessengerPatch
    {
        public static void Patch(Harmony harmony)
        {
            harmony.Patch(
                AccessTools.Method("ServerMessenger:LoadLevel", new Type[] { typeof(string), typeof(GameState), typeof(bool), typeof(GameState) }),
                new HarmonyMethod(typeof(ServerMessengerPatch).GetMethod("LoadLevel_Patch")));
        }

        public static void LoadLevel_Patch(string sceneName, ref GameState setAtLoadingBegin, ref GameState waitForHide)
        {
            if (!DIYLevelAssetBundleManager.IsInitialized) return;
            if (sceneName == "StartScreen")
            {
                setAtLoadingBegin = GameState.MainMenu;
                waitForHide = GameState.NotSet;
            }
        }
    }
}
