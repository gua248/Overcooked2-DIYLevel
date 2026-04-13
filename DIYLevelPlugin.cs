using BepInEx;
using HarmonyLib;
using InControl;
using OC2DIYLevel.Extension;
using System.Collections;
using UnityEngine;


namespace OC2DIYLevel
{
    [BepInPlugin("dev.gua.overcooked.diylevel", "Overcooked2 DIYLevel Plugin", VERSION)]
    [BepInProcess("Overcooked2.exe")]
    public class DIYLevelPlugin : BaseUnityPlugin
    {
        public const string VERSION = "0.7";
        static DIYLevelPlugin pluginInstance;
        static Harmony patcher;

        public void Awake()
        {
            pluginInstance = this;
            patcher = new Harmony("dev.gua.overcooked.diylevel");
            patcher.PatchAll(typeof(Patch));
            ServerMessengerPatch.Patch(patcher);
            foreach (var patched in patcher.GetPatchedMethods())
                Log("Patched: " + patched.FullDescription());

            RuntimePrefabManager.Init();
        }

        //void Update()
        //{
        //    if (Input.GetKeyDown(KeyCode.Alpha0))
        //    {
        //    }
        //    else if (Input.GetKeyDown(KeyCode.BackQuote))
        //    {
        //        ServerGameSetup.Mode = GameMode.OnlineKitchen;
        //        ServerMessengerPublicizer.LoadLevel("StartScreen", GameState.MainMenu, true, GameState.NotSet);
        //    }
        //}

        //void OnGUI()
        //{
        //}

        public static void Log(string msg) { pluginInstance.Logger.LogInfo(msg); }
    }
}
