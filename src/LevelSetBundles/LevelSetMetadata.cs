using LevelEditorStub;
using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OC2DIYLevel.LevelSetBundles
{
    public class LevelMetadata
    {
        public string levelName;
        public string levelNameZH;
        public string sceneName;

        public static LevelMetadata Create(LevelInfoSO level)
        {
            return new LevelMetadata
            {
                levelName = level.levelName,
                levelNameZH = level.levelNameZH,
                sceneName = level.sceneName
            };
        }
    }

    public class LevelSetMetadata
    {
        public const string MetaDataFileName = "metadata.json";
        private const int FormatVersion = 1;

        public int metadataVersion;
        public string levelSetName;
        public string levelSetNameZH;
        public string author;
        public string version;
        public string uid;
        public string baseUID;
        public string worldMapSceneName;
        public LevelMetadata[] levelInfos;
        public string[] levelInfosJson;
        public string infoBundleName;
        public long infoBundleSize;
        public long infoBundleLastWriteTime;

        public static LevelSetMetadata Create(LevelSetInfoSO info, FileInfo file)
        {
            var data = new LevelSetMetadata
            {
                metadataVersion = FormatVersion,
                levelSetName = info.levelSetName,
                levelSetNameZH = info.levelSetNameZH,
                author = info.author,
                version = info.version,
                uid = info.uid,
                baseUID = info.baseUID,
                worldMapSceneName = info.worldMapInfo == null ? "" : info.worldMapInfo.sceneName,
                levelInfos = info.levelInfos.Select(LevelMetadata.Create).ToArray(),
                infoBundleName = file.Name,
                infoBundleSize = file.Length,
                infoBundleLastWriteTime = file.LastWriteTimeUtc.Ticks
            };
            return data;
        }

        public static LevelSetMetadata Read(string folder)
        {
            string path = Path.Combine(folder, MetaDataFileName);
            if (!File.Exists(path)) return null;
            var data = JsonUtility.FromJson<LevelSetMetadata>(File.ReadAllText(path));
            if (data == null || data.metadataVersion != FormatVersion || !IsInfoFile(data.infoBundleName)) return null;

            var file = new FileInfo(Path.Combine(folder, data.infoBundleName));
            if (!file.Exists || data.infoBundleSize != file.Length ||
                data.infoBundleLastWriteTime != file.LastWriteTimeUtc.Ticks) return null;

            if (data.levelInfosJson == null) return null;
            data.levelInfos = new LevelMetadata[data.levelInfosJson.Length];
            for (int i = 0; i < data.levelInfos.Length; i++)
            {
                string json = data.levelInfosJson[i];
                if (string.IsNullOrEmpty(json)) return null;

                var level = JsonUtility.FromJson<LevelMetadata>(json);
                if (level == null || string.IsNullOrEmpty(level.sceneName))
                    return null;

                data.levelInfos[i] = level;
            }

            data.levelInfosJson = null;
            return data;
        }

        public static bool IsInfoFile(string name)
        {
            return !string.IsNullOrEmpty(name) && name == Path.GetFileName(name) &&
                name.StartsWith("info", StringComparison.OrdinalIgnoreCase) &&
                !name.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase) &&
                !name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase);
        }

        public bool Matches(LevelSetMetadata other)
        {
            return uid == other.uid && baseUID == other.baseUID && version == other.version &&
                worldMapSceneName == other.worldMapSceneName &&
                levelInfos.Select(x => x.sceneName).SequenceEqual(other.levelInfos.Select(x => x.sceneName));
        }

        public bool HasScene(string scene)
        {
            return !string.IsNullOrEmpty(scene) &&
                (string.Equals(worldMapSceneName, scene, StringComparison.OrdinalIgnoreCase) ||
                 levelInfos.Any(x => string.Equals(x.sceneName, scene, StringComparison.OrdinalIgnoreCase)));
        }

        public void Write(string folder)
        {
            var data = (LevelSetMetadata)MemberwiseClone();
            data.levelInfosJson = levelInfos.Select(x => JsonUtility.ToJson(x)).ToArray();
            File.WriteAllText(Path.Combine(folder, MetaDataFileName), JsonUtility.ToJson(data));
        }
    }
}
