using LevelEditorStub;
using OC2DIYLevel.CustomArcade;
using OC2DIYLevel.Extension;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Team17.Online;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OC2DIYLevel.LevelSetBundles
{
    public class DIYLevelAssetBundleManager : MonoBehaviour
    {
        public static DLCFrontendData diyDLCFrontendData;
        public const int diyLevelDLCId = 15;

        public static DIYLevelAssetBundleManager Instance { get; private set; }
        private static readonly LevelSetCatalog catalog = new LevelSetCatalog();
        private static readonly FieldInfo sceneDirectoryField = typeof(GameProgress)
            .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.NonPublic);
        private static SceneDirectoryData sessionDirectory;
        public static LevelSetMetadata sessionLevelSet;

        private static AssetBundle commonBundle;
        private static Sprite diyLevelCover;
        private static GameObject diyLevelGameSessionPrefab;
        public static PseudoPrefabSO configTemplateSO;
        public static PseudoPrefabSO hordeConfigTemplateSO;

        public static List<KeyValuePair<string, LevelSetMetadata>> levelSetInfos
        {
            get { return catalog.Entries; }
        }
        
        public static LevelSetMetadata selectedLevelSet = null;

        public static readonly string defaultWorldMap = "worldmap_default";
        public static string defaultWorldMapPath;
        public static string[] defaultWorldMapDependencies = new[] { "bundle47" };

        public static bool IsInitialized { get { return commonBundle != null && catalog.Ready; } }

        public static void FinishProfile(CallbackVoid onComplete)
        {
            // ByteLoad may be skipped for a new profile.
            if (Instance == null) Initialize();

            if (commonBundle == null || catalog.Ready)
            {
                onComplete();
                catalog.ShowWarnings();
            }
            else
            {
                Instance.StartCoroutine(catalog.Generate(onComplete));
            }
        }

        public static Sprite GetCover() { return diyLevelCover; }

        public static void RegisterSceneEvents()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "StartScreen" || scene.name == "Lobbies")
                ReleaseSession();
        }

        public static void Initialize()
        {
            if (Instance != null) return;
            string rootPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            defaultWorldMapPath = rootPath;

            string path = Path.Combine(rootPath, "common");
            if (!File.Exists(path))
            {
                DIYLevelPlugin.Log(string.Format("missing file: {0}", path));
                return;
            }

            commonBundle = AssetBundle.LoadFromFile(path);
            if (commonBundle == null) return;
            Instance = new GameObject("DIYLevelAssetBundleManager").AddComponent<DIYLevelAssetBundleManager>();
            DontDestroyOnLoad(Instance.gameObject);
            diyLevelCover = commonBundle.LoadAsset<Sprite>("diylevelcover");
            diyLevelGameSessionPrefab = commonBundle.LoadAsset<GameObject>("DIYLevelGameSession");
            typeof(GameSession)
                .GetField("m_DLCId", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(diyLevelGameSessionPrefab.GetComponent<GameSession>(), diyLevelDLCId);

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

            string levelsPath = Path.Combine(rootPath, "levels");
            InfoBundle.LoadResident(Path.Combine(levelsPath, "oc1_story/info_oc1_story"));
            InfoBundle.LoadResident(Path.Combine(levelsPath, "test_level/info_test_level"));
            catalog.Scan(levelsPath);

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

        public static SceneDirectoryData SetupSceneDirectoryData(LevelSetMetadata levelSet)
        {
            return LevelConfigSetup.CreateDirectory(levelSet == null ? new LevelMetadata[0] : levelSet.levelInfos);
        }

        private static string GetWorldMapName(LevelSetMetadata set)
        {
            return string.IsNullOrEmpty(set.worldMapSceneName) ? defaultWorldMap : set.worldMapSceneName;
        }

        public static void ReleaseSession()
        {
            selectedLevelSet = null;
            ClearSessionDirectory(sessionDirectory != null ? GameUtils.GetGameSession() : null);
            LevelSetLoader.Release();
        }

        private static void ClearSessionDirectory(GameSession session)
        {
            // A new scene may already have installed its own session or directory.
            if (sessionDirectory != null && session != null && session.Progress != null &&
                session.Progress.GetSceneDirectory() == sessionDirectory)
            {
                if (session.LevelSettings != null)
                    session.LevelSettings.SceneDirectoryVarientEntry = null;
                sceneDirectoryField.SetValue(session.Progress, null);
            }
            sessionLevelSet = null;
            sessionDirectory = null;
        }

        private static GameSession GetWorldMapSession(LevelSetMetadata set)
        {
            var session = GameUtils.GetGameSession();

            if (session == null || session.DLC != diyLevelDLCId ||
                sessionDirectory == null ||
                session.Progress.GetSceneDirectory() != sessionDirectory ||
                sessionLevelSet != set ||
                session.TypeSettings.WorldMapScene != GetWorldMapName(set))
            {
                return StartEmptySession(-1, set);
            }

            return session;
        }

        public static void LoadWorldMapServer(LevelSetMetadata levelSet)
        {
            string worldMapSceneName = GetWorldMapName(levelSet);
            var gameSession = GetWorldMapSession(levelSet);

            gameSession.GameModeKind = GameModes.Kind.Campaign;
            gameSession.CommitGameModeSessionConfig();

            // 与原游戏 SaveSlotElement.ServerLoadCampaign 一致
            gameSession.FillShownMetaDialogStatus();
            ServerMessengerPublicizer.SetupCoopSession(gameSession);

            GameMode mode = SteamLobbyManager.isHosting ? GameMode.Party : GameMode.Campaign;
            ServerGameSetup.Mode = mode;
            string message = string.IsNullOrEmpty(levelSet.worldMapSceneName) ? defaultWorldMap + "_" + levelSet.uid : worldMapSceneName;
            ServerMessengerPublicizer.LoadLevel(message, GameState.CampaignMap, true, GameState.RunMapUnfoldRoutine);
        }

        public static void LoadLevelServer(string sceneName)
        {
            var set = LevelSetLoader.Resolve(sceneName);
            if (set == null)
            {
                DIYLevelPlugin.Log("Missing level set for kitchen " + sceneName);
                return;
            }

            GameSession gameSession = GetKitchenSession(set);
            gameSession.GameModeKind = GameModes.Kind.Campaign;
            gameSession.CommitGameModeSessionConfig();

            GameMode mode = SteamLobbyManager.isHosting ? GameMode.Party : GameMode.Campaign;

            ServerGameSetup.Mode = mode;
            ServerMessengerPublicizer.LoadLevel(sceneName, GameState.LoadKitchen, true, GameState.RunKitchen);
        }

        public static void LoadWorldMapClientPatch(LevelSetMetadata levelSet)
        {
        }

        public static void LoadLevelClientPatch(string sceneName, LevelSetMetadata set)
        {
            GameSession gameSession = GetKitchenSession(set);

            if (selectedLevelSet == null)
                gameSession.Progress.LoadFromNetwork(gameSession.Progress.SaveableData);

            int playerCount = ClientUserSystem.m_Users.Count;
            int levelID = Array.FindIndex(set.levelInfos,
                x => string.Equals(x.sceneName, sceneName, StringComparison.OrdinalIgnoreCase));

            if (levelID >= 0)
            {
                gameSession.LevelSettings = new GameSession.GameLevelSettings
                {
                    SceneDirectoryVarientEntry = gameSession.Progress
                        .GetSceneDirectory().Scenes[levelID].GetSceneVarient(playerCount)
                };
                gameSession.Progress.SetLastLevelEntered(levelID);
            }
        }

        private static GameSession GetKitchenSession(LevelSetMetadata set)
        {
            GameSession session = GameUtils.GetGameSession();

            bool ownSession = session != null &&
                session.DLC == diyLevelDLCId &&
                sessionDirectory != null &&
                session.Progress.GetSceneDirectory() == sessionDirectory;

            if (ownSession && sessionLevelSet == set)
                return session;

            // 旧版主机先让客机选槽，进入厨房时才能确定关卡集。
            bool keepSlot = ownSession &&
                session.SaveSlot >= 0 &&
                session.Progress.UseSlaveSlot;

            int slot = keepSlot ? session.SaveSlot : -1;

            session = CreateSession(slot, set, useWorldMap: false);

            if (!keepSlot)
                return session;

            var result = DIYLevelSaveManager.LoadData(set);
            if (result != SaveLoadResult.Exists &&
                result != SaveLoadResult.NotExist)
            {
                DIYLevelPlugin.Log($"Cannot load {set.levelSetName} slot {slot} ({result})");

                session.SaveSlot = -1;
                return session;
            }

            session.Progress.UseSlaveSlot = true;

            // 用单关卡集目录的新下标重建本机最高分缓存。
            var scores = new GameProgress.HighScores();
            session.Progress.GetLocalScores(ref scores);
            session.HighScoreRepository.SetScoresForMachine(ClientUserSystem.s_LocalMachineId, session.DLC, scores);

            return session;
        }

        public static GameSession StartEmptySession(int slot, LevelSetMetadata levelSet = null)
        {
            return CreateSession(slot, levelSet, useWorldMap: levelSet != null);
        }

        private static GameSession CreateSession(int slot, LevelSetMetadata levelSet, bool useWorldMap)
        {
            GameSession gameSession = GameUtils.GetGameSession();
            ClearSessionDirectory(gameSession);

            if (gameSession != null)
            {
                DestroyImmediate(gameSession.gameObject);
            }

            RuntimePrefabManager.ClearAllRuntimePrefabs(isQuit: true);
            LevelSetLoader.Release();

            sessionLevelSet = levelSet;
            sessionDirectory = SetupSceneDirectoryData(levelSet);

            GameObject obj = diyLevelGameSessionPrefab.InstantiateOnParent(null, true);
            GameSession gameSession1 = obj.GetComponent<GameSession>();

            gameSession1.TypeSettings.Type = GameSession.GameType.Cooperative;

            if (useWorldMap)
                gameSession1.TypeSettings.WorldMapScene = GetWorldMapName(levelSet);

            gameSession1.SaveSlot = slot;

            sceneDirectoryField.SetValue(gameSession1.Progress, sessionDirectory);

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
