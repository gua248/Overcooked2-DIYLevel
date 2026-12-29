using LevelEditorStub;
using OC2DIYLevel.CustomArcade;
using OC2DIYLevel.Extension;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Team17.Online;
using UnityEngine;


namespace OC2DIYLevel
{
    public class DIYLevelAssetBundleManager : MonoBehaviour
    {
        public static DLCFrontendData diyDLCFrontendData;
        public const int diyLevelDLCId = 15;

        private static DIYLevelAssetBundleManager Instance;

        private static AssetBundle commonBundle;
        private static Sprite diyLevelCover;
        private static GameObject diyLevelGameSessionPrefab;
        public static PseudoPrefabSO configTemplateSO;
        public static PseudoPrefabSO hordeConfigTemplateSO;

        public static List<KeyValuePair<string, LevelSetInfoSO>> levelSetInfos;
        
        public static LevelSetInfoSO selectedLevelSet = null;

        public static readonly string defaultWorldMap = "worldmap_default";
        public static string defaultWorldMapPath;
        public static string[] defaultWorldMapDependencies = new[] { "bundle47" };

        public static LevelInfoSO[] GetAllLevelInfos()
        {
            return levelSetInfos.SelectMany(x => x.Value.levelInfos).ToArray();
        }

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

            string rootPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            defaultWorldMapPath = rootPath;

            string path = Path.Combine(rootPath, "common");
            if (!File.Exists(path))
            {
                DIYLevelPlugin.Log(string.Format("missing file: {0}", path));
                return;
            }

            commonBundle = AssetBundle.LoadFromFile(path);
            diyLevelCover = commonBundle.LoadAsset<Sprite>("diylevelcover");
            diyLevelGameSessionPrefab = commonBundle.LoadAsset<GameObject>("DIYLevelGameSession");

            configTemplateSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
            configTemplateSO.name = "LevelConfigTemplateSO";
            configTemplateSO.prefabName = "LevelConfigTemplate";
            configTemplateSO.bundleName = "bundle47";
            configTemplateSO.assetPath = "Assets/Resources/datafile/levelconfigs/overcooked_2/Sushi_1_3_4P.asset";
            hordeConfigTemplateSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
            hordeConfigTemplateSO.name = "HordeLevelConfigTemplateSO";
            hordeConfigTemplateSO.prefabName = "HordeLevelConfigTemplate";
            hordeConfigTemplateSO.bundleName = "bundle293";
            hordeConfigTemplateSO.assetPath = "Assets/downloadablecontent/dlc07/dlc_assets/data/levelconfigs/Battlements_01_4P.asset";

            DirectoryInfo rootDir = new DirectoryInfo(rootPath);
            foreach (var commonBundleFile in rootDir.GetFiles("common*"))
            {
                if (commonBundleFile.Name == "common") continue;
                AssetBundle commonAssetBundle = AssetBundle.LoadFromFile(commonBundleFile.FullName);
            }

            path = Path.Combine(rootPath, "levels");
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

            if (diyDLCFrontendData == null)
            {
                diyDLCFrontendData = ScriptableObject.CreateInstance<DLCFrontendData>();
                diyDLCFrontendData.name = "DLC_DIYLevel";
                diyDLCFrontendData.m_NameLocalizationKey = "\"More Levels\"";
                diyDLCFrontendData.m_DescriptionLocalizationKey = UIUtils.GetLocalizedText("\"Enjoy extra levels from the community!\"", "\"游玩来自玩家社区的更多关卡！\"");
                diyDLCFrontendData.m_PreviewImage = GetCover();
                //dlcFrontendData.m_PopupImage = null;
                //dlcFrontendData.m_PopupOrder = 0;
                diyDLCFrontendData.m_DLCID = diyLevelDLCId;
                diyDLCFrontendData.m_type = DLCType.Levels;
                diyDLCFrontendData.m_IsFreeDLC = true;
                diyDLCFrontendData.m_IsSeasonPassDLC = false;
            }
        }

        public static SceneDirectoryData SetupSceneDirectoryData(LevelSetInfoSO levelSet)
        {
            if (levelSet == null)
                return LevelConfigSetup.SetupSceneDirectoryData(GetAllLevelInfos());
            else
                return LevelConfigSetup.SetupSceneDirectoryData(levelSet);
        }

        public static void LoadWorldMapServer(LevelSetInfoSO levelSet)
        {
            string worldMapSceneName = levelSet.worldMapInfo == null ? defaultWorldMap : levelSet.worldMapInfo.sceneName;
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession == null ||
                gameSession.TypeSettings.WorldMapScene != worldMapSceneName)
            {
                gameSession = StartEmptySession(-1, levelSet);
            }
            gameSession.GameModeKind = GameModes.Kind.Campaign;
            gameSession.CommitGameModeSessionConfig();

            GameMode mode = SteamLobbyManager.isHosting ? GameMode.Party : GameMode.Campaign;
            ServerGameSetup.Mode = mode;
            string message = levelSet.worldMapInfo == null ? defaultWorldMap + "_" + levelSet.uid : worldMapSceneName;
            ServerMessengerPublicizer.LoadLevel(message, GameState.CampaignMap, true, GameState.RunMapUnfoldRoutine);
        }

        public static void LoadLevelServer(string sceneName)
        {
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession == null ||
                gameSession.Progress.GetSceneDirectory().Scenes.FindIndex_Predicate(x => x.SceneVarients[0].SceneName == sceneName) == -1)
            {
                gameSession = StartEmptySession(-1);
            }
            gameSession.GameModeKind = GameModes.Kind.Campaign;
            gameSession.CommitGameModeSessionConfig();

            GameMode mode = SteamLobbyManager.isHosting ? GameMode.Party : GameMode.Campaign;
            ServerGameSetup.Mode = mode;
            ServerMessengerPublicizer.LoadLevel(sceneName, GameState.LoadKitchen, true, GameState.RunKitchen);
        }

        public static void LoadWorldMapClientPatch(LevelSetInfoSO levelSet)
        {
            string worldMapSceneName = levelSet.worldMapInfo == null ? defaultWorldMap : levelSet.worldMapInfo.sceneName;
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession == null ||
                gameSession.TypeSettings.WorldMapScene != worldMapSceneName)
            {
                gameSession = StartEmptySession(-1, levelSet);
            }
            //DIYLevelSaveManager.LoadData();
            var _data = gameSession.Progress.SaveableData;
            gameSession.Progress.LoadFromNetwork(_data);
        }

        public static void LoadLevelClientPatch(string sceneName)
        {
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession == null ||
                gameSession.Progress.GetSceneDirectory().Scenes.FindIndex_Predicate(x => x.SceneVarients[0].SceneName == sceneName) == -1)
            {
                gameSession = StartEmptySession(-1);
            }
            //DIYLevelSaveManager.LoadData();
            var _data = gameSession.Progress.SaveableData;
            gameSession.Progress.LoadFromNetwork(_data);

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

        public static GameSession StartEmptySession(int slot, LevelSetInfoSO levelSet = null)
        {
            GameSession gameSession = GameUtils.GetGameSession();
            if (gameSession != null)
            {
                DestroyImmediate(gameSession.gameObject);
            }
            RuntimePrefabManager.ClearAllRuntimePrefabs(isQuit: true);

            GameObject obj = diyLevelGameSessionPrefab.InstantiateOnParent(null, true);
            GameSession gameSession1 = obj.GetComponent<GameSession>();
            gameSession1.TypeSettings.Type = GameSession.GameType.Cooperative;
            if (levelSet != null)
            {
                string worldMapSceneName = levelSet.worldMapInfo == null ? defaultWorldMap : levelSet.worldMapInfo.sceneName;
                gameSession1.TypeSettings.WorldMapScene = worldMapSceneName;
            }
            gameSession1.SaveSlot = slot;
            gameSession1.GetType()
                .GetField("m_DLCId", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(gameSession1, diyLevelDLCId);
            typeof(GameProgress)
                .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(gameSession1.Progress, SetupSceneDirectoryData(levelSet));
            typeof(GameProgress)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(gameSession1.Progress, null);

            gameSession1.Progress.SetNGPlusDialogShown(gameSession1.Progress.SaveableData);
            foreach (var level in gameSession1.Progress.SaveableData.Levels)
            {
                level.Purchased = true;
                level.Revealed = true;
                level.ObjectivesCompleted = true;
                level.NGPEnabled = true;
            }
            return gameSession1;
        }
    }
}
