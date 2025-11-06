using AssetBundles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using LevelEditorStub;
using OC2DIYLevel.Extension;
using Team17.Online;


namespace OC2DIYLevel
{
    public class DIYLevelAssetBundleManager : MonoBehaviour
    {
        const string commonBundleName = "common";
        const string rootLevelFolderName = "levels";

        private static DIYLevelAssetBundleManager Instance;

        private static AssetBundle commonBundle;
        private static Sprite diyLevelCover;
        private static GameObject diyLevelGameSessionPrefab;
        private static PseudoPrefabSO configTemplateSO;

        public static List<KeyValuePair<string, LevelSetInfoSO>> levelSetInfos;

        public static bool IsInitialized { get { return commonBundle != null; } }

        public static Sprite GetCover() { return diyLevelCover; }

        public static void Initialize()
        {
            GameObject gameObject = new GameObject("DIYLevelAssetBundleManager", new Type[]
            {
                typeof(DIYLevelAssetBundleManager)
            });
            DontDestroyOnLoad(gameObject);
            if (Instance != null && Instance.gameObject != gameObject)
            {
                Instance.gameObject.Destroy();
                Instance = null;
            }
            Instance = gameObject.GetComponent<DIYLevelAssetBundleManager>();

            string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string path = Path.Combine(dir, commonBundleName);
            if (!File.Exists(path))
            {
                DIYLevelPlugin.Log(string.Format("missing file: {0}", path));
                return;
            }

            commonBundle = AssetBundle.LoadFromFile(path);
            diyLevelCover = commonBundle.LoadAsset<Sprite>("diylevelcover");
            diyLevelGameSessionPrefab = commonBundle.LoadAsset<GameObject>("DIYLevelGameSession");
            configTemplateSO = commonBundle.LoadAsset<PseudoPrefabSO>("LevelConfigTemplateSO");

            path = Path.Combine(dir, rootLevelFolderName);
            DirectoryInfo rootLevelFolder = new DirectoryInfo(path);
            levelSetInfos = new List<KeyValuePair<string, LevelSetInfoSO>>();
            foreach (DirectoryInfo levelSetFolder in rootLevelFolder.GetDirectories())
            {
                var infoFile = levelSetFolder.GetFiles("info*");
                if (infoFile.Length == 0)
                {
                    DIYLevelPlugin.Log(string.Format("missing file: {0}/info", levelSetFolder.Name));
                    continue;
                }

                AssetBundle infoBundle = AssetBundle.LoadFromFile(infoFile[0].FullName);
                if (infoBundle == null)
                {
                    DIYLevelPlugin.Log(string.Format("failed loading file: {0}", infoFile[0].FullName));
                    continue;
                }
                LevelSetInfoSO levelSetInfoSO = infoBundle.LoadAsset<LevelSetInfoSO>("LevelSetInfo");
                if (levelSetInfoSO == null)
                {
                    DIYLevelPlugin.Log(string.Format("missing info asset: {0}/LevelSetInfo", infoFile[0].Name));
                    continue;
                }
                levelSetInfos.Add(new KeyValuePair<string, LevelSetInfoSO>(levelSetFolder.FullName, levelSetInfoSO));
            }
        }

        public static SceneDirectoryData SetupSceneDirectoryData(LevelSetInfoSO levelSetInfo)
        {
            var diyLevelSceneDirectoryData = LevelConfigSetup.SetupSceneDirectoryData(configTemplateSO, levelSetInfo);
            return diyLevelSceneDirectoryData;
        }

        public static void LoadLevelServer(string sceneName)
        {
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession != null)
            {
                DestroyImmediate(gameSession.gameObject);
            }
            ServerGameSetup.Mode = GameMode.Campaign;
            ServerMessengerPublicizer.LoadLevel(sceneName, GameState.LoadKitchen, true, GameState.RunKitchen);
        }

        public static void LoadLevelClientPatch(LevelSetInfoSO levelSetInfo, string sceneName)
        {
            GameSession gameSession = StartEmptySession();
            typeof(GameProgress)
                .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(gameSession.Progress, SetupSceneDirectoryData(levelSetInfo));
            typeof(GameProgress)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(gameSession.Progress, null);
            gameSession.Progress.SetNGPlusDialogShown(gameSession.Progress.SaveableData);
            foreach (var level in gameSession.Progress.SaveableData.Levels)
            {
                level.NGPEnabled = true;
            }
            gameSession.Progress.LoadFromNetwork(gameSession.Progress.SaveableData);

            int playerCount = ClientUserSystem.m_Users.Count;
            int levelID = gameSession.Progress.GetSceneDirectory().Scenes.FindIndex_Predicate(x => x.GetSceneVarient(playerCount).SceneName == sceneName);
            if (levelID >= 0)
            {
                gameSession.LevelSettings = new GameSession.GameLevelSettings
                {
                    SceneDirectoryVarientEntry = gameSession.Progress.GetSceneDirectory().Scenes[levelID].GetSceneVarient(playerCount)
                };
            }
        }

        public static void LoadLevelServer(LevelSetInfoSO levelSet, LevelInfoSO level, int playerCount)
        {
            //string levelFullName = string.Format("DIYLevel/{0}/{1}", levelSet.levelSetName, level.sceneName);
            LoadLevelServer(level.sceneName);
        }

        private static GameSession StartEmptySession()
        {
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession != null)
            {
                DestroyImmediate(gameSession.gameObject);
            }
            GameObject obj = diyLevelGameSessionPrefab.InstantiateOnParent(null, true);
            GameSession gameSession1 = obj.GetComponent<GameSession>();
            gameSession1.SaveSlot = -1;
            return gameSession1;
        }
    }
}
