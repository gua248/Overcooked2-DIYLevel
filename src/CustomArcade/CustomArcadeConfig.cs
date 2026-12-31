using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OC2DIYLevel.LevelSetBundles;

namespace OC2DIYLevel.CustomArcade
{
    public class CustomArcadeConfig
    {
        public const uint version = 105u;
        public const string versionString = DIYLevelPlugin.VERSION;
        public TierLevel tier = TierLevel.None;
        public string levelSetUID = "classic";
        public int memberLimit = 4;
        public int memberCount = 0;
        public string hostName = "Chef";
        public CSteamID lobbyID = CSteamID.Nil;

        public static CustomArcadeConfig myConfig = new CustomArcadeConfig();

        public void SetConfigFromSelection(ConfigKey key, uint selection)
        {
            if (key == ConfigKey.CustomArcadeTier)
            {
                tier = (TierLevel)selection;
            }
            else if (key == ConfigKey.CustomArcadeLevelSet)
            {
                if (selection == 0)
                    levelSetUID = "any";
                else if (selection == 1)
                    levelSetUID = "classic";
                else if (selection < DIYLevelAssetBundleManager.levelSetInfos.Count + 2)
                    levelSetUID = DIYLevelAssetBundleManager.levelSetInfos[(int)selection - 2].Value.uid;
                else
                    levelSetUID = "classic";
            }
            else if (key == ConfigKey.CustomArcadeMemberLimit)
            {
                memberLimit = (int)selection + 2;
            }
        }

        public uint GetConfigSelection(ConfigKey key)
        {
            if (key == ConfigKey.CustomArcadeTier)
            {
                return (uint)tier;
            }
            else if (key == ConfigKey.CustomArcadeLevelSet)
            {
                if (levelSetUID == "any")
                    return 0u;
                else if (levelSetUID == "classic")
                    return 1u;
                else
                {
                    int index = DIYLevelAssetBundleManager.levelSetInfos.FindIndex(x => x.Value.uid == levelSetUID);
                    return index != -1 ? (uint)(index + 2) : 1u;
                }
            }
            else if (key == ConfigKey.CustomArcadeMemberLimit)
            {
                return (uint)(memberLimit - 2);
            }
            else return 0u;
        }

        public void ResetConfig()
        {
            tier = TierLevel.None;
            levelSetUID = "classic";
            memberLimit = 4;
        }

        public enum TierLevel
        {
            None,
            Rookie,
            Pro,
            Master,
            Casual,
        }

        public static readonly string[] tierNames = new string[] { "None", "Rookie", "Pro", "Master", "Casual" };
        public static readonly string[] tierNamesZH = new string[] { "无", "萌新", "熟练", "厨神", "休闲" };

        public enum ConfigKey
        {
            CustomArcadeVersion,
            CustomArcadeHostName,
            CustomArcadeTier,
            CustomArcadeLevelSet,
            CustomArcadeMemberLimit,
        }
    }
}
