using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;


namespace OC2DIYLevel
{
    public static class DIYLevelSaveManager
    {
        public static SaveLoadResult LoadData(LevelSetInfoSO levelSet)
        {
            GameSession diyLevelGameSession = GameUtils.GetGameSession();
            if (diyLevelGameSession.SaveSlot == -1) return SaveLoadResult.NotSaveable;
            SaveManager saveManager = (SaveManager)diyLevelGameSession.GetType()
                .GetField("m_saveManager", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(diyLevelGameSession);
            typeof(SaveManagerBase)
                .GetMethod("ShowLoadIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(saveManager, new object[] { true });

            int _slot = diyLevelGameSession.SaveSlot;
            var _data = diyLevelGameSession.Progress.SaveableData;
            string fileAddress = GetFileAddress(levelSet, _slot);
            if (!File.Exists(fileAddress))
            {
                fileAddress = GetFileAddress(null, _slot);
                if (!File.Exists(fileAddress))
                {
                    typeof(SaveManagerBase)
                        .GetMethod("HideLoadIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(saveManager, null);
                    return SaveLoadResult.NotExist;
                }
            }

            try
            {
                byte[] array = File.ReadAllBytes(fileAddress);
                string text = Encoding.UTF8.GetString(array);
                DIYLevelSaveData data = JsonUtility.FromJson<DIYLevelSaveData>(text);
                LevelData[] levelDatas = data.levelDataJson.Select(x => JsonUtility.FromJson<LevelData>(x)).ToArray();
                SceneDirectoryData sceneDirectoryData = diyLevelGameSession.Progress.GetSceneDirectory();

                for (int i = 0; i < levelDatas.Length; i++)
                {
                    int index = _data.Levels.FindIndex_Predicate(
                        x => sceneDirectoryData.Scenes[x.LevelId].HasScene(levelDatas[i].sceneName));
                    if (index != -1)
                    {
                        _data.Levels[index].HighScore = levelDatas[i].highScore;
                        _data.Levels[index].ScoreStars = levelDatas[i].stars;
                        _data.Levels[index].Completed = levelDatas[i].stars > 0;
                    }
                }
                int index1 = _data.Levels.FindIndex_Predicate(
                    x => sceneDirectoryData.Scenes[x.LevelId].HasScene(data.lastLevelEntered));
                _data.LastLevelEntered = (index1 == -1) ? -1 : _data.Levels[index1].LevelId;

                typeof(SaveManagerBase)
                    .GetMethod("HideLoadIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(saveManager, null);
                return SaveLoadResult.Exists;
            }
            catch (Exception)
            {
                typeof(SaveManagerBase)
                    .GetMethod("HideLoadIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(saveManager, null);
                return SaveLoadResult.Corrupted;
            }
        }

        public static SaveLoadResult SaveFile(LevelSetInfoSO levelSet)
        {
            GameSession diyLevelGameSession = GameUtils.GetGameSession();
            SaveManager saveManager = (SaveManager)diyLevelGameSession.GetType()
                .GetField("m_saveManager", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(diyLevelGameSession);
            typeof(SaveManagerBase)
                .GetMethod("ShowSaveIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(saveManager, new object[] { true });

            var _data = diyLevelGameSession.Progress.SaveableData;
            var progress = diyLevelGameSession.Progress;
            int _slot = diyLevelGameSession.SaveSlot;

            LevelInfoSO[] levelInfos = DIYLevelAssetBundleManager.GetAllLevelInfos();
            SceneDirectoryData sceneDirectoryData = diyLevelGameSession.Progress.GetSceneDirectory();
            FileStream fileStream = null;
            try
            {
                string fileAddress = GetFileAddress(levelSet, _slot);
                string fileAddressOld = GetFileAddress(null, _slot);
                string path = fileAddress.Substring(0, fileAddress.LastIndexOf('/'));
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                DIYLevelSaveData data = new DIYLevelSaveData();
                LevelData[] levelDatas = new LevelData[_data.Levels.Length];
                for (int i = 0; i < _data.Levels.Length; i++)
                {
                    int levelId = _data.Levels[i].LevelId;
                    int index = levelInfos.FindIndex_Predicate(
                        x => sceneDirectoryData.Scenes[levelId].HasScene(x.sceneName));
                    LevelSetInfoSO levelSetInfo = DIYLevelAssetBundleManager.levelSetInfos.Find(
                        x => x.Value.levelInfos.Contains(levelInfos[index])).Value;
                    LevelData levelData = new LevelData
                    {
                        sceneName = levelInfos[index].sceneName,
                        levelName = $"{levelSetInfo.levelSetName}/{levelInfos[index].levelName}",
                        highScore = _data.Levels[i].HighScore,
                        stars = _data.Levels[i].ScoreStars,
                    };
                    levelDatas[i] = levelData;
                }
                
                if (File.Exists(fileAddress) || File.Exists(fileAddressOld))
                {
                    string readFrom = File.Exists(fileAddress) ? fileAddress : fileAddressOld;
                    byte[] arrayOld = File.ReadAllBytes(readFrom);
                    string textOld = Encoding.UTF8.GetString(arrayOld);
                    DIYLevelSaveData dataOld = JsonUtility.FromJson<DIYLevelSaveData>(textOld);
                    LevelData[] levelDatasOld = dataOld.levelDataJson.Select(x => JsonUtility.FromJson<LevelData>(x)).ToArray();
                    levelDatas = levelDatas
                        .Concat(levelDatasOld.Where(
                            levelDataOld => !levelDatas.Contains(x => x.sceneName == levelDataOld.sceneName)))
                        .OrderBy(x => x.sceneName).ToArray();
                }

                data.levelDataJson = levelDatas.Select(x => JsonUtility.ToJson(x)).ToArray();
                data.lastLevelEntered = (_data.LastLevelEntered == -1) ? string.Empty : progress.GetSceneDirectory().Scenes[_data.LastLevelEntered].SceneVarients[0].SceneName;
                string text = JsonUtility.ToJson(data, true);
                byte[] array = Encoding.UTF8.GetBytes(text);
                fileStream = new FileStream(fileAddress, FileMode.OpenOrCreate, FileAccess.Write);
                fileStream.SetLength((long)array.Length);
                fileStream.Write(array, 0, array.Length);
                fileStream.Close();
            }
            catch (Exception ex)
            {
                if (fileStream != null)
                {
                    fileStream.Close();
                }
                int num = ex.HResultPublic();
                if (num == -2147024857 || num == -2147024784)
                {
                    typeof(SaveManagerBase)
                        .GetMethod("HideSaveIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(saveManager, null);
                    return SaveLoadResult.NoSpace;
                }
                typeof(SaveManagerBase)
                    .GetMethod("HideSaveIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(saveManager, null);
                throw ex;
            }

            typeof(SaveManagerBase)
                .GetMethod("HideSaveIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(saveManager, null);
            return SaveLoadResult.Exists;
        }

        public static bool HasScene(this SceneDirectoryData.SceneDirectoryEntry entry, string sceneName)
        {
            return entry.SceneVarients.Any(x => x.SceneName == sceneName);
        }

        public static string SanitizeLevelSetName(LevelSetInfoSO levelSet)
        {
            string name = levelSet.levelSetName;
            if (string.IsNullOrEmpty(name))
                return levelSet.uid;

            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');

            name = name.Trim();

            if (name.Length == 0)
                return levelSet.uid;

            return name;
        }

        public static string GetFileAddress(LevelSetInfoSO levelSet, int slot)
        {
            string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (levelSet == null)
            {
                return Path.Combine(dir, $"savefiles/DIYLevel_SaveFile_{slot}.save");
            }
            string name = SanitizeLevelSetName(levelSet);
            return Path.Combine(dir, $"savefiles/DIYLevel_{name}_SaveFile_{slot}.save");
        }

        public class LevelData
        {
            public string sceneName;
            public string levelName;
            public int highScore;
            public int stars;
        }

        public class DIYLevelSaveData
        {
            public string version = DIYLevelPlugin.VERSION;
            public string[] levelDataJson;
            public string lastLevelEntered;
        }
    }
}
