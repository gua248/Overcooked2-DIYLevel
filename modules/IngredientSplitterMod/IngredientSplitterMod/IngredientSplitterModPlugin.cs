using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx;
using HarmonyLib;

namespace OC2DIYLevel.Modules.IngredientSplitterMod
{
    [BepInPlugin("dev.gua.overcooked.diylevel.ingredientsplittermod", "Overcooked2 DIYLevel Ingredient Splitter Module", VERSION)]
    [BepInProcess("Overcooked2.exe")]
    public class IngredientSplitterModPlugin : BaseUnityPlugin
    {
        public const string VERSION = "0.1.0";
        static IngredientSplitterModPlugin pluginInstance;
        static Harmony patcher;

        public void Awake()
        {
            pluginInstance = this;
            patcher = new Harmony("dev.gua.overcooked.diylevel.ingredientsplittermod");
            patcher.PatchAll(typeof(Patch));
            //ServerMessengerPatch.Patch(patcher);
            //ReversePatch.Patch(patcher);
            foreach (var patched in patcher.GetPatchedMethods())
                Log("Patched: " + patched.FullDescription());
        }

        void Update()
        {
        }

        void Start()
        {
        }

        void OnGUI()
        {
        }

        public static void Log(string msg) { pluginInstance.Logger.LogInfo(msg); }
    }
}
