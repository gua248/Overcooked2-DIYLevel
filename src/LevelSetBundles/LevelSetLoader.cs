using AssetBundles;
using HarmonyLib;
using LevelEditorStub;
using OC2DIYLevel.CustomArcade;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OC2DIYLevel.LevelSetBundles
{
    // One loader per play session. The metadata used for save selection can remain null on legacy clients.
    public sealed class LevelSetLoader
    {
        public static LevelSetLoader Current { get; private set; }
        public readonly LevelSetMetadata LevelSet;
        public readonly string Folder;
        public bool Ready { get; private set; }
        public bool Finished { get; private set; }
        private readonly InfoBundle source = new InfoBundle();
        private readonly List<SceneDirectoryData.SceneDirectoryEntry> populated =
            new List<SceneDirectoryData.SceneDirectoryEntry>();
        private bool started;
        private static bool reading;

        private LevelSetLoader(LevelSetMetadata set)
        {
            LevelSet = set;
            Folder = DIYLevelAssetBundleManager.levelSetInfos.First(pair => pair.Value == set).Key;
        }

        public float PreparationProgress
        {
            get
            {
                if (Ready) return 1f;

                var request = source.CurrentRequest;
                if (request is AssetBundleCreateRequest)
                    return Mathf.Lerp(0.05f, 0.5f, request.progress);
                if (request is AssetBundleRequest)
                    return Mathf.Lerp(0.5f, 0.75f, request.progress);
                if (source.Info == null) return 0f;

                int count = LevelSet.levelInfos.Length;
                return count == 0 ? 1f : Mathf.Lerp(0.75f, 1f, (float)populated.Count / count);
            }
        }

        public static void Select(LevelSetMetadata set)
        {
            if (Current != null && Current.LevelSet == set) return;
            Release();
            Current = new LevelSetLoader(set);
        }

        public static LevelSetMetadata Resolve(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return null;
            var selected = DIYLevelAssetBundleManager.selectedLevelSet;
            string prefix = DIYLevelAssetBundleManager.defaultWorldMap + "_";
            if (scene.StartsWith(prefix, StringComparison.Ordinal))
            {
                string uid = scene.Substring(prefix.Length);
                if (selected != null && selected.uid != uid) return null;
                return DIYLevelAssetBundleManager.levelSetInfos.Find(x => x.Value.uid == uid).Value;
            }

            // Arcade carries its own UID in the lobby. A legacy campaign host may send only a name.
            var arcade = 
                SteamLobbyManager.isHosting ? CustomArcadeConfig.myConfig :
                SteamLobbyManager.isJoining ? SteamLobbyManager.lobbyToJoinConfig : null;
            if (arcade != null)
            {
                var match = DIYLevelAssetBundleManager.levelSetInfos.Find(x => x.Value.uid == arcade.levelSetUID).Value;
                return match != null && match.HasScene(scene) ? match : null;
            }
            if (selected != null)
                return selected.HasScene(scene) ? selected : null;
            if (Current != null && Current.LevelSet.HasScene(scene)) return Current.LevelSet;
            var matches = DIYLevelAssetBundleManager.levelSetInfos.Where(x => x.Value.HasScene(scene)).Take(2).ToArray();
            if (matches.Length > 1)
                DIYLevelPlugin.Log("Ambiguous legacy scene " + scene + ", using " + matches[0].Key);
            return matches.Length == 0 ? null : matches[0].Value;
        }

        public bool IsMap(string scene)
        {
            return string.Equals(scene, string.IsNullOrEmpty(LevelSet.worldMapSceneName) ?
                DIYLevelAssetBundleManager.defaultWorldMap : LevelSet.worldMapSceneName, StringComparison.OrdinalIgnoreCase);
        }

        public bool Contains(string scene)
        {
            return IsMap(scene) || LevelSet.HasScene(scene);
        }

        public string[] Dependencies(string bundle)
        {
            if (IsMap(bundle))
                return source.Info.worldMapInfo == null ? DIYLevelAssetBundleManager.defaultWorldMapDependencies :
                    source.Info.worldMapInfo.dependencies;
            var level = Array.Find(source.Info.levelInfos,
                item => string.Equals(item.sceneName, bundle, StringComparison.OrdinalIgnoreCase));
            return level == null ? null : level.dependencies;
        }

        public void Begin()
        {
            if (started) return;
            started = true;
            DIYLevelAssetBundleManager.Instance.StartCoroutine(Prepare());
        }

        private IEnumerator Prepare()
        {
            // A cancelled Unity request must finish and release its bundle before it can be reopened.
            while (reading) yield return null;
            if (this != Current) yield break;
            reading = true;
            try
            {
                if (LoadingScreenFlow.IsAbortingLoad) yield break;
                string path = Path.Combine(Folder, LevelSet.infoBundleName);
                yield return source.Load(path);
                if (this != Current || LoadingScreenFlow.IsAbortingLoad) yield break;
                SceneDirectoryData directory;
                try
                {
                    if (source.Error != null) throw source.Error;
                    var actual = LevelSetMetadata.Create(source.Info, new FileInfo(path));
                    if (!LevelSet.Matches(actual))
                    {
                        LevelSetCatalog.TryWrite(Folder, actual);
                        throw new InvalidOperationException("Level set metadata does not match the info bundle.");
                    }
                    directory = GameUtils.GetGameSession().Progress.GetSceneDirectory();
                    if (DIYLevelAssetBundleManager.sessionLevelSet != LevelSet ||
                        directory.Scenes.Length != source.Info.levelInfos.Length)
                        throw new InvalidOperationException("Wrong level set for session");
                }
                catch (Exception ex)
                {
                    DIYLevelPlugin.Log(path + ": " + ex);
                    yield break;
                }

                float start = Time.realtimeSinceStartup;
                for (int i = 0; i < source.Info.levelInfos.Length; ++i)
                {
                    if (this != Current || LoadingScreenFlow.IsAbortingLoad) yield break;
                    try
                    {
                        var entry = directory.Scenes[i];
                        var level = source.Info.levelInfos[i];
                        if (entry.SceneVarients[0].SceneName != level.sceneName)
                            throw new InvalidOperationException("Unexpected scene order: " + level.sceneName);
                        populated.Add(entry);
                        LevelConfigSetup.Populate(entry, level);
                    }
                    catch (Exception ex)
                    {
                        DIYLevelPlugin.Log(path + ": " + ex);
                        yield break;
                    }
                    if (Time.realtimeSinceStartup - start > 0.006f)
                    {
                        yield return null;
                        start = Time.realtimeSinceStartup;
                    }
                }
                Ready = this == Current && !LoadingScreenFlow.IsAbortingLoad;
            }
            finally
            {
                reading = false;
                Finished = true;
                if (!Ready) DisposeResources();
            }
        }

        public static void Release()
        {
            var previous = Current;
            Current = null;
            // An in-flight Prepare owns its cleanup in finally.
            if (previous != null && previous.Ready) previous.DisposeResources();
        }

        private void DisposeResources()
        {
            Ready = false;
            // Drop all references to runtime configs and screenshots before unloading the info bundle.
            foreach (var entry in populated)
            {
                entry.LoadScreenOverride = null;
                foreach (var variant in entry.SceneVarients)
                {
                    variant.Screenshot = null;
                    variant.LevelConfig = null;
                }
            }
            populated.Clear();
            source.Dispose();
        }
    }
}
