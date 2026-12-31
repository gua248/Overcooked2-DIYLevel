using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace OC2DIYLevel.LevelSetBundles
{
    public static class LevelSetLoadingPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(StartScreenFlow), "StartLoadProfile")]
        private static void StartScreenFlow_StartLoadProfile_Patch(ref CallbackVoid onComplete)
        {
            if (onComplete == null) return;
            CallbackVoid original = onComplete;
            onComplete = () => DIYLevelAssetBundleManager.FinishProfile(original);
        }

        // Only wrap the callback that opens the Loading scene. Leave the network acknowledgement
        // and the game's disconnect handlers at their normal points in LoadScene.
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(LoadingScreenFlow), "LoadScene")]
        private static IEnumerable<CodeInstruction> LoadingScreenFlow_LoadScene_Patch(
            IEnumerable<CodeInstruction> instructions)
        {
            var transition = AccessTools.Method(typeof(ScreenTransitionManager), "StartTransitionUp");
            var wrap = AccessTools.Method(typeof(LevelSetLoadingPatch), nameof(WrapTransition));
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Callvirt && transition.Equals(instruction.operand))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, wrap);
                }
                yield return instruction;
            }
        }

        private static bool includeInfoProgress;

        private static CallbackVoid WrapTransition(CallbackVoid original, string scene)
        {
            includeInfoProgress = false;
            var loader = LevelSetLoader.Current;
            if (loader == null || loader.Ready || loader.IsMap(scene) || !loader.Contains(scene))
                return original;

            // Direct kitchen entry (legacy host or Arcade) needs screenshots in Loading.Awake.
            loader.Begin();
            return () => DIYLevelAssetBundleManager.Instance.StartCoroutine(OpenLoading(loader, original, scene));
        }

        private static IEnumerator OpenLoading(LevelSetLoader loader, CallbackVoid original, string scene)
        {
            while (loader == LevelSetLoader.Current && !loader.Finished)
                yield return null;

            var next = AccessTools.Field(typeof(LoadingScreenFlow), "s_nextScene");
            if (loader != LevelSetLoader.Current || (string)next.GetValue(null) != scene) yield break;
            if (!loader.Ready || LoadingScreenFlow.IsAbortingLoad)
            {
                // SceneLoaderHelper does not exist yet. Let the original transition create it.
                RequestReturn();
                LevelSetLoader.Release();
                next.SetValue(null, "StartScreen");
                AccessTools.Field(typeof(LoadingScreenFlow), "s_gameState").SetValue(null, GameState.NotSet);
                AccessTools.Field(typeof(LoadingScreenFlow), "m_abortBackToStartScreen").SetValue(null, false);
            }
            original();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(LoadingScreenFlow), "StartLoading")]
        private static bool LoadingScreenFlow_StartLoading_Patch(string activeScene,
            string ___s_nextScene, ref bool ___m_loading)
        {
            var loader = LevelSetLoader.Current;
            if (loader == null || loader.Ready || !loader.Contains(___s_nextScene)) return true;
            // A world map uses the generic Loading UI, so we can load the info bundle here.
            includeInfoProgress = loader.IsMap(___s_nextScene);
            ___m_loading = true;
            loader.Begin();
            DIYLevelAssetBundleManager.Instance.StartCoroutine(WaitForMap(loader, activeScene, ___s_nextScene));
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LoadingScreenFlow), "get_Progress")]
        private static void LoadingScreenFlow_get_Progress_Patch(LoadingScreenFlow __instance, ref float __result)
        {
            var loader = LevelSetLoader.Current;
            if (!includeInfoProgress || loader == null || LoadingScreenFlow.IsAbortingLoad || !loader.IsMap(__instance.NextScene))
                return;

            const float weight = 0.4f;
            __result = loader.Ready ? Mathf.Lerp(weight, 1f, __result) : weight * loader.PreparationProgress;
        }

        private static IEnumerator WaitForMap(LevelSetLoader loader, string activeScene, string target)
        {
            while (loader == LevelSetLoader.Current && !loader.Finished)
                yield return null;

            if (loader != LevelSetLoader.Current ||
                (string)AccessTools.Field(typeof(LoadingScreenFlow), "s_nextScene").GetValue(null) != target)
                yield break;
            if (loader.Ready && !LoadingScreenFlow.IsAbortingLoad)
            {
                // Re-enter the original method, including same-scene unload and activation logic.
                AccessTools.Method(typeof(LoadingScreenFlow), "StartLoading").Invoke(null, new object[] { activeScene });
            }
            else
            {
                RequestReturn();
                LevelSetLoader.Release();
                AccessTools.Method(typeof(LoadingScreenFlow), "LoadStartScreen").Invoke(null, null);
            }
        }

        private static bool showError;

        public static void RejectMissingMap(LevelLoadByNameMessage message)
        {
            DIYLevelPlugin.Log("Missing level set for " + message.m_Scene);
            RequestReturn();
            message.m_Scene = "StartScreen";
            message.m_StartLoadGameState = GameState.MainMenu;
            message.m_HideLoadingScreenGameState = GameState.NotSet;
            message.UseLoadingScreen = true;
        }

        private static void RequestReturn()
        {
            if (LoadingScreenFlow.IsAbortingLoad) return;
            showError = true;
            AccessTools.Method(typeof(LoadingScreenFlow), "RequestReturnToStartScreen").Invoke(null, null);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LoadingScreenFlow), "Finish")]
        private static void LoadingScreenFlow_Finish_Patch(LoadingScreenFlow __instance)
        {
            if (!showError || __instance.NextScene != "StartScreen") return;
            showError = false;
            UIUtils.ShowWarningDialog(UIUtils.GetLocalizedText(
                "Could not load the level set. Check the files and restart the game.",
                "关卡集加载失败，请检查文件并重启游戏。"));
        }
    }
}
