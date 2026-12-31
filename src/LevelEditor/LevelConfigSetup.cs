using GameModes;
using GameModes.Horde;
using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using OC2DIYLevel.LevelSetBundles;

namespace OC2DIYLevel
{
    public static class LevelConfigSetup
    {
        public static LevelConfigBase SetupConfig(LevelInfoSO config, int playerCount)
        {
            PseudoPrefabSO configTemplateSO = 
                config.levelType == LevelInfoSO.LevelType.Horde ? 
                DIYLevelAssetBundleManager.hordeConfigTemplateSO : 
                DIYLevelAssetBundleManager.configTemplateSO;
            LevelConfigBase configTemplate = PseudoPrefabManagerBase.LoadAsset<LevelConfigBase>(configTemplateSO);
            configTemplate = ScriptableObject.Instantiate(configTemplate);
            LevelConfigSetupPerPlayerCountSO configPerPlayerCount = GetConfigPerPlayerCount(config, playerCount);
            LevelConfigBase levelConfig;
            CampaignLevelConfig campaignLevelConfig = null;
            DynamicCampaignLevelConfig dynamicCampaignLevelConfig = null;
            ScriptedCampaignLevelConfig scriptedCampaignLevelConfig = null;
            HordeLevelConfig hordeLevelConfig = null;
            if (config.levelType == LevelInfoSO.LevelType.Campaign)
            {
                if (configPerPlayerCount.scriptedRecipes.IsEmpty())
                {
                    campaignLevelConfig = ScriptableObject.CreateInstance<CampaignLevelConfig>();
                    levelConfig = campaignLevelConfig;
                }
                else
                {
                    scriptedCampaignLevelConfig = ScriptableObject.CreateInstance<ScriptedCampaignLevelConfig>();
                    levelConfig = scriptedCampaignLevelConfig;
                }
            }
            else if (config.levelType == LevelInfoSO.LevelType.Dynamic)
            {
                dynamicCampaignLevelConfig = ScriptableObject.CreateInstance<DynamicCampaignLevelConfig>();
                levelConfig = dynamicCampaignLevelConfig;
            }
            else if (config.levelType == LevelInfoSO.LevelType.Horde)
            {
                hordeLevelConfig = ScriptableObject.CreateInstance<HordeLevelConfig>();
                levelConfig = hordeLevelConfig;
            }
            else
            {
                throw new ArgumentOutOfRangeException();
            }

            levelConfig.name = string.Format("{0}_{1}p", config.name, playerCount.ToString());

            levelConfig.m_hazardInfo = configTemplate.m_hazardInfo;
            levelConfig.m_disableDynamicParenting = config.disableDynamicParenting;
            levelConfig.m_gridSelection = true;
            levelConfig.m_showIconPrompts = false;
            levelConfig.m_enableRespawnBounds = config.enableRespawnBounds;
            levelConfig.m_objectives = new LevelObjectiveBase[0];

            if (levelConfig is KitchenLevelConfigBase)
            {
                KitchenLevelConfigBase kitchenLevelConfigBaseTemplate = configTemplate as KitchenLevelConfigBase;
                KitchenLevelConfigBase kitchenLevelConfigBase = levelConfig as KitchenLevelConfigBase;
                kitchenLevelConfigBase.m_orderLifetime = configPerPlayerCount.orderLifeTime;
                kitchenLevelConfigBase.m_timeBetweenOrders = configPerPlayerCount.timeBetweenOrders;
                kitchenLevelConfigBase.m_plateReturnTime = configPerPlayerCount.plateReturnTime;
                kitchenLevelConfigBase.m_campaignConfig = kitchenLevelConfigBaseTemplate.m_campaignConfig;
                kitchenLevelConfigBase.m_practiceConfig = kitchenLevelConfigBaseTemplate.m_practiceConfig;
                kitchenLevelConfigBase.m_survivalConfig = kitchenLevelConfigBaseTemplate.m_survivalConfig;
                kitchenLevelConfigBase.m_survivalConfig.m_timeMultiplier = configPerPlayerCount.survivalTimeMultiplier;
            }
            if (hordeLevelConfig != null)
            {
                HordeLevelConfig hordeLevelConfigTemplate = configTemplate as HordeLevelConfig;
                hordeLevelConfig.m_plateReturnTime = configPerPlayerCount.plateReturnTime;
                hordeLevelConfig.m_targetHealth = config.targetHealth;
                hordeLevelConfig.m_targetRepairSpeed = config.targetRepairSpeed;
                hordeLevelConfig.m_targetRepairThreshold = config.targetRepairThreshold;
                hordeLevelConfig.m_targetRepairCostMax = configPerPlayerCount.hordeLevelConfig.targetRepairCostMax;
                hordeLevelConfig.m_health = config.kitchenHealth;
                hordeLevelConfig.m_flowroutineData = hordeLevelConfigTemplate.m_flowroutineData;
            }

            RecipeList recipeList = ScriptableObject.CreateInstance<RecipeList>();
            recipeList.name = levelConfig.name;
            recipeList.m_recipes = new RecipeList.Entry[0];
            List<ScriptableObject> allRecipes = new List<ScriptableObject>();
            List<RecipeList.Entry> allEntries = new List<RecipeList.Entry>();
            if (config.levelType == LevelInfoSO.LevelType.Campaign)
            {
                int takeNum = config.debugRecipeCount == 0 ? config.recipes.Length : config.debugRecipeCount;
                var recipes = config.recipes.Take(takeNum);
                recipeList.m_recipes = recipes.Select(x => RecipeHelper.GetRecipe(x)).ToArray();
                allRecipes.AddRange(recipes);
                allEntries.AddRange(recipeList.m_recipes);
            }

            if (campaignLevelConfig != null)
            {
                RoundData roundData = new RoundData();
                roundData.m_roundTimer = configPerPlayerCount.roundTime;
                roundData.m_recipes = recipeList;
                campaignLevelConfig.m_rounds = new RoundData[] { roundData };
            }
            if (scriptedCampaignLevelConfig != null)
            {
                ScriptedRoundData scriptedRoundData = new ScriptedRoundData();
                scriptedRoundData.m_roundTimer = configPerPlayerCount.roundTime;
                scriptedRoundData.m_recipes = recipeList;
                scriptedRoundData.m_manualOrder = configPerPlayerCount.scriptedRecipes.Select(x => RecipeHelper.GetRecipe(x)).ToArray();
                allRecipes.AddRange(configPerPlayerCount.scriptedRecipes);
                allEntries.AddRange(scriptedRoundData.m_manualOrder);
                scriptedCampaignLevelConfig.m_rounds = new ScriptedRoundData[] { scriptedRoundData };
            }
            if (dynamicCampaignLevelConfig != null)
            {
                DynamicRoundData dynamicRoundData = new DynamicRoundData();
                dynamicRoundData.m_roundTimer = configPerPlayerCount.roundTime;
                dynamicRoundData.m_recipes = recipeList;
                dynamicRoundData.Phases = new DynamicRoundData.Phase[config.recipeListSOs.Length];
                for (int i = 0; i < config.recipeListSOs.Length; i++)
                {
                    RecipeList phaseRecipeList = ScriptableObject.CreateInstance<RecipeList>();
                    phaseRecipeList.name = levelConfig.name + "_phase_" + i.ToString();
                    phaseRecipeList.m_recipes = config.recipeListSOs[i].recipes.Select(x => RecipeHelper.GetRecipe(x)).ToArray();
                    allRecipes.AddRange(config.recipeListSOs[i].recipes);
                    allEntries.AddRange(phaseRecipeList.m_recipes);
                    DynamicRoundData.Phase phase = new DynamicRoundData.Phase();
                    phase.Duration = i < config.roundTimes.Length ? config.roundTimes[i] : 0;
                    phase.Recipes = phaseRecipeList;
                    dynamicRoundData.Phases[i] = phase;
                }
                dynamicCampaignLevelConfig.m_data = dynamicRoundData;
            }
            if (hordeLevelConfig != null)
            {
                List<HordeWaveData> m_waves = new List<HordeWaveData>();
                foreach (var waveDataSO in configPerPlayerCount.hordeLevelConfig.hordeWaveDataSOs)
                {
                    HordeWaveData wave = new HordeWaveData();
                    RecipeList waveRecipeList = ScriptableObject.CreateInstance<RecipeList>();
                    waveRecipeList.name = waveDataSO.name;
                    waveRecipeList.m_recipes = waveDataSO.recipeListSO.recipes.Select(x => RecipeHelper.GetRecipe(x)).ToArray();
                    wave.m_recipes = waveRecipeList;
                    allRecipes.AddRange(waveDataSO.recipeListSO.recipes);
                    allEntries.AddRange(waveRecipeList.m_recipes);
                    wave.m_intervalSeconds = waveDataSO.intervalSeconds;
                    wave.m_spawns = new List<HordeSpawnData>();
                    for (int j = 0; j < waveDataSO.enemies.Length; j++)
                    {
                        HordeSpawnData spawnData = new HordeSpawnData();
                        spawnData.m_spawnTimeSeconds = j < waveDataSO.spawnTimes.Length ? waveDataSO.spawnTimes[j] : 0;
                        spawnData.m_prefab = PseudoPrefabManagerBase.LoadAsset(waveDataSO.enemies[j]);
                        wave.m_spawns.Add(spawnData);
                    }
                    m_waves.Add(wave);
                }
                object obj = new HordeWavesData();
                typeof(HordeWavesData)
                    .GetField("m_waves", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(obj, m_waves);
                HordeWavesData waves = (HordeWavesData)obj;
                hordeLevelConfig.m_waves = waves;
            }

            List<RecipeList.Entry> allEntriesDeduplicated = new List<RecipeList.Entry>();
            foreach (var entry in allEntries)
                if (!allEntriesDeduplicated.Any(x => x.m_order.Equals(entry.m_order)))
                    allEntriesDeduplicated.Add(entry);
            if (levelConfig is KitchenLevelConfigBase)
            {
                KitchenLevelConfigBase kitchenLevelConfigBase = levelConfig as KitchenLevelConfigBase;
                kitchenLevelConfigBase.m_survivalConfig.m_recipeTimes = BuildSurvivalRecipeTimes(kitchenLevelConfigBase, allEntriesDeduplicated);
            }
            if (hordeLevelConfig != null)
            {
                hordeLevelConfig.m_recipeMoney = BuildRecipeMoneyData(hordeLevelConfig, allEntriesDeduplicated);
            }

            RecipeMatchList theRecipeMatchList = configTemplate.m_recipeMatchingList;
            RecipeMatchList newRecipeMatchList = ScriptableObject.CreateInstance<RecipeMatchList>();
            newRecipeMatchList.name = "RecipeMatchList_" + config.name;
            List<RecipeMatchList> m_includeLists = new List<RecipeMatchList>();
            if (!config.excludeStoryRecipeMatchList)
                m_includeLists.Add(theRecipeMatchList);
            if (!config.includeRecipeMatchLists.IsEmpty())
                m_includeLists.AddRange(config.includeRecipeMatchLists.Select(x => PseudoPrefabManagerBase.LoadAsset<RecipeMatchList>(x)));
            newRecipeMatchList.m_includeLists = m_includeLists.ToArray();
            newRecipeMatchList.m_cookingSteps = new CookingStepData[0];

            if (!config.allCookingSteps.IsEmpty())
            {
                newRecipeMatchList.m_cookingSteps = config.allCookingSteps.Select(x => RecipeHelper.GetCookingStepData(x)).ToArray();
            }

            List<OrderDefinitionNode> newRecipeMatchListItems = new List<OrderDefinitionNode>();
            List<OrderDefinitionNode> optionalRecipeMatchListItems = new List<OrderDefinitionNode>();

            if (!config.allIngredients.IsEmpty())
            {
                newRecipeMatchListItems.AddRange(config.allIngredients.Select(x => RecipeHelper.GetIngredientOrItemOrderNode(x)));
            }

            if (!config.optionalRecipeMatchListItems.IsEmpty())
            {
                foreach (var optionalRecipeMatchListItem in config.optionalRecipeMatchListItems)
                {
                    OrderDefinitionNode orderDefinitionNode = RecipeHelper.GetOrderDefinitionNode(optionalRecipeMatchListItem);
                    optionalRecipeMatchListItems.Add(orderDefinitionNode);
                    newRecipeMatchListItems.Add(orderDefinitionNode);
                }
            }

            newRecipeMatchListItems.AddRange(allEntriesDeduplicated.Select(x => x.m_order));

            // for optional burgers/pizzas/...
            // the preparation container prefab is built in GetOrderDefinitionNodeCustomRecipeOptional()
            // assign the prefab back to recipeList.m_recipes[i].m_order.m_platingPrefab
            if (!config.optionalRecipeMatchListItems.IsEmpty())
            {
                for (int i = 0; i < allRecipes.Count; i++)
                {
                    if (!(allRecipes[i] is CustomRecipeSO)) continue;
                    CustomRecipeSO customRecipeSO = (CustomRecipeSO)allRecipes[i];
                    for (int j = 0; j < config.optionalRecipeMatchListItems.Length; j++)
                    {
                        if (!(config.optionalRecipeMatchListItems[j] is ICustomRecipeOptional)) continue;
                        CustomRecipeSO optional = config.optionalRecipeMatchListItems[j] as CustomRecipeSO;
                        if (optional == null) continue;
                        if (optional.model != null && customRecipeSO.model != null && optional.model == customRecipeSO.model ||
                            optional.modelSO != null && customRecipeSO.modelSO != null && optional.modelSO == customRecipeSO.modelSO)
                        {
                            allEntries[i].m_order.m_platingPrefab = optionalRecipeMatchListItems[j].m_platingPrefab;
                            break;
                        }
                    }
                }
            }

            newRecipeMatchList.m_recipes = newRecipeMatchListItems.ToArray();
            levelConfig.m_recipeMatchingList = newRecipeMatchList;
            return levelConfig;
        }

        private static LevelConfigSetupPerPlayerCountSO GetConfigPerPlayerCount(LevelInfoSO config, int playerCount)
        {
            return new LevelConfigSetupPerPlayerCountSO[]
            {
                config.config_1p, config.config_2p, config.config_3p, config.config_4p
            }[playerCount - 1];
        }

        public static SceneDirectoryData SetupSceneDirectoryData(LevelSetInfoSO levelSetInfo)
        {
            return SetupSceneDirectoryData(levelSetInfo.levelInfos);
        }

        public static SceneDirectoryData SetupSceneDirectoryData(LevelInfoSO[] levelInfos)
        {
            var directory = CreateDirectory(levelInfos.Select(LevelMetadata.Create).ToArray());
            for (int i = 0; i < levelInfos.Length; ++i)
                Populate(directory.Scenes[i], levelInfos[i]);
            return directory;
        }

        // Save slots need the original scene indices and player variants, but no Unity assets.
        public static SceneDirectoryData CreateDirectory(LevelMetadata[] levels)
        {
            var directory = ScriptableObject.CreateInstance<SceneDirectoryData>();
            directory.name = "DIYLevelSceneDirectory";
            directory.Scenes = new SceneDirectoryData.SceneDirectoryEntry[levels.Length];
            for (int i = 0; i < levels.Length; ++i)
            {
                var level = levels[i];
                var entry = new SceneDirectoryData.SceneDirectoryEntry();
                entry.Label = string.Format("\"{0}\"", UIUtils.GetLocalizedText(level.levelName, level.levelNameZH));
                entry.AvailableInLobby = false;
                entry.m_supportedGameModes = -1;
                entry.SceneVarients = new SceneDirectoryData.PerPlayerCountDirectoryEntry[4];
                for (int j = 0; j < entry.SceneVarients.Length; ++j)
                    entry.SceneVarients[j] = new SceneDirectoryData.PerPlayerCountDirectoryEntry
                    {
                        PlayerCount = j + 1,
                        SceneName = level.sceneName
                    };
                directory.Scenes[i] = entry;
            }
            return directory;
        }

        private static readonly FieldInfo starBoundaries = typeof(SceneDirectoryData.PerPlayerCountDirectoryEntry)
            .GetField("m_PCStarBoundaries", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void Populate(SceneDirectoryData.SceneDirectoryEntry entry, LevelInfoSO level)
        {
            entry.LoadScreenOverride = level.screenshot;
            entry.m_supportedGameModes = level.levelType == LevelInfoSO.LevelType.Horde ? 1 : -1;
            // GameSession.LevelSettings can already hold a reference to this exact variant.
            foreach (var variant in entry.SceneVarients)
            {
                variant.LevelConfig = SetupConfig(level, variant.PlayerCount);
                variant.Screenshot = level.screenshot;
                var config = GetConfigPerPlayerCount(level, variant.PlayerCount);
                starBoundaries.SetValue(variant, new SceneDirectoryData.StarBoundaries
                {
                    m_OneStarScore = config.m_OneStarScore,
                    m_TwoStarScore = config.m_TwoStarScore,
                    m_ThreeStarScore = config.m_ThreeStarScore,
                    m_FourStarScore = config.m_FourStarScore
                });
            }
        }

        private static RecipeMoneyData BuildRecipeMoneyData(HordeLevelConfig hordeLevelConfig, List<RecipeList.Entry> allEntries)
        {
            RecipeMoneyData recipeMoneyData = ScriptableObject.CreateInstance<RecipeMoneyData>();
            recipeMoneyData.name = hordeLevelConfig.name;
            typeof(RecipeMoneyData)
                .GetField("m_keys", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(recipeMoneyData, allEntries.Select(x => x.m_order).ToList());
            typeof(RecipeMoneyData)
                .GetField("m_values", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(recipeMoneyData, allEntries.Select(x => x.m_scoreForMeal).ToList());
            return recipeMoneyData;
        }

        private static RecipeIntData BuildSurvivalRecipeTimes(KitchenLevelConfigBase config, List<RecipeList.Entry> allEntries)
        {
            RecipeIntData recipeIntData = ScriptableObject.CreateInstance<RecipeIntData>();
            recipeIntData.name = config.name;
            typeof(RecipeIntData)
                .GetField("m_recipeFailedPenalty", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(recipeIntData, 10);
            typeof(RecipeIntData)
                .GetField("m_recipeDeliveryBonuses", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(recipeIntData, new int[] { -1, 0, 1 });
            typeof(RecipeIntData)
                .GetField("m_keys", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(recipeIntData, allEntries.Select(x => x.m_order).ToList());
            typeof(RecipeIntData)
                .GetField("m_values", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(recipeIntData, allEntries.Select(x => x.m_scoreForMeal / 10).ToList());
            return recipeIntData;
        }
    }
}
