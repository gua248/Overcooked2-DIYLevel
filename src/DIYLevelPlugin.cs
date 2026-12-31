using BepInEx;
using HarmonyLib;
using InControl;
using OC2DIYLevel.CustomArcade;
using OC2DIYLevel.Modules;
using OC2DIYLevel.Networking;
using System;
using System.Collections;
using UnityEngine;
using OC2DIYLevel.LevelSetBundles;

namespace OC2DIYLevel
{
    [BepInPlugin("dev.gua.overcooked.diylevel", "Overcooked2 DIYLevel Plugin", VERSION)]
    [BepInProcess("Overcooked2.exe")]
    public class DIYLevelPlugin : BaseUnityPlugin
    {
        public const string VERSION = "0.12.0";
        public const string MINCOMPATIBLEVERSION = "0.12.0";
        static DIYLevelPlugin pluginInstance;
        static Harmony patcher;

        public void Awake()
        {
            pluginInstance = this;
            patcher = new Harmony("dev.gua.overcooked.diylevel");
            patcher.PatchAll(typeof(Patch));
            patcher.PatchAll(typeof(LevelSetLoadingPatch));
            Patch.ServerMessengerPatch.Patch(patcher);
            patcher.PatchAll(typeof(LevelEditorPatch));
            ReversePatch.Patch(patcher);

            patcher.PatchAll(typeof(CustomArcade.Patch));

            patcher.PatchAll(typeof(Modules.Patch));
            MultiplayerControllerPatch.Patch(patcher);

            patcher.PatchAll(typeof(DIYLevelCommunicationPatch));
            DIYLevelCommunication.Initialize(new Version(VERSION), new Version(MINCOMPATIBLEVERSION), 3);
            
            foreach (var patched in patcher.GetPatchedMethods())
                Log("Patched: " + patched.FullDescription());

            //DIYLevelCommunication.PlayersChanged += RefreshPlayers;
            //RefreshPlayers();
        }

        //private void RefreshPlayers()
        //{
        //    Debug.Log("-----PlayerInfo-----");
        //    DIYLevelPlayerInfo[] players = DIYLevelCommunication.GetPlayers();
        //    foreach (var player in players)
        //    {
        //        string version = player.Version == null ? "—" : player.Version.ToString();
        //        Debug.Log($"P{player.PlayerNumber}  {player.DisplayName}  {version}  {player.Status}");
        //    }
        //    Debug.Log("--------------------");
        //}

        void Update()
        {
            SteamLobbyGUI.Update();
            DIYLevelCommunication.Update();
        }

        void Start()
        {
            SteamLobbyGUI.Start();

            RuntimePrefabManager.Init();
            DIYLevelAssetBundleManager.RegisterSceneEvents();
            UIUtils.Init();
            SteamLobbyManager.Init();
            CustomArcadeEntryUI.Init();
            CustomRecipeOptionalRegister.Init();
        }

        void OnGUI()
        {
            SteamLobbyGUI.OnGUI();
        }

        public static void Log(string msg) { pluginInstance.Logger.LogInfo(msg); }
    }
}
