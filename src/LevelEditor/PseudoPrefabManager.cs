using GameModes.Horde;
using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OC2DIYLevel
{
    public static class PseudoPrefabManager
    {
        public static PseudoPrefabManagerStub stub;
        public static bool isInCustomLevel = false;

        public static void Awake(PseudoPrefabManagerStub stub)
        {
            PseudoPrefabManager.stub = stub;
            isInCustomLevel = true;
            SetAssetRef(stub);

            GameSession gameSession = GameUtils.GetGameSession();
            stub.BootstrapManagerGO.GetComponent<KitchenBootstrapManager>().EnsureSetup();
            if (gameSession == null)
            {
                GameSession gameSession1 = GameUtils.GetGameSession();
                typeof(GameProgress)
                    .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(gameSession1.Progress, LevelConfigSetup.SetupSceneDirectoryData(new LevelInfoSO[] { stub.levelInfo }));
                var sceneDirectoryVarientEntry = gameSession1.Progress.GetSceneDirectory().Scenes[0].GetSceneVarient(4);
                gameSession1.LevelSettings = new GameSession.GameLevelSettings() { SceneDirectoryVarientEntry = sceneDirectoryVarientEntry };
            }

            PseudoPrefabManagerBase.editedMaterials.Clear();
            CustomRecipeOptionalRegister.BuildMaxCompositionDict(stub.levelInfo);
            PseudoPrefabManagerBase.ResetAllPseudoPrefabs();
        }

        public static void OnDestroy(PseudoPrefabManagerStub stub)
        {
            PseudoPrefabManager.stub = null;
            RuntimePrefabManager.ClearAllRuntimePrefabs(isQuit: false);
            isInCustomLevel = false;
            PseudoPrefabManagerBase.editedMaterials.Clear();
        }

        // set all prefab ref in the scene
        private static void SetAssetRef(PseudoPrefabManagerStub stub)
        {
            Component component = stub.FlowManagerGO.GetComponent<LevelIntroFlowroutine>();
            LevelIntroFlowroutineData m_data = (LevelIntroFlowroutineData)component.GetType()
                .GetField("m_data", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(component);
            m_data.GoUIPrefab = PseudoPrefabManagerBase.LoadAsset(stub.GoSO);
            m_data.ReadyUIPrefab = PseudoPrefabManagerBase.LoadAsset(stub.ReadySO);
            m_data.TutorialPopup.Prefab = PseudoPrefabManagerBase.LoadAsset(stub.TutorialSplashSO);

            component = stub.FlowManagerGO.GetComponent<FlowControllerBase>();
            if (component is KitchenFlowControllerBase)
            {
                KitchenFlowControllerBase kitchenFlowControllerBase = component as KitchenFlowControllerBase;
                kitchenFlowControllerBase.m_maxOrdersAllowed = stub.levelInfo.maxOrderCount;
            }
            if (component is HordeFlowController)
            {
                HordeFlowController hordeFlowController = component as HordeFlowController;
                hordeFlowController.m_uiPrefab = PseudoPrefabManagerBase.LoadAsset(stub.hordeModeUISO);
                hordeFlowController.m_waveNumberUIPrefab = PseudoPrefabManagerBase.LoadAsset(stub.hordeWaveNumberUISO);
            }

            if (stub.RecipeUIGO != null)
            {
                component = stub.RecipeUIGO.GetComponent<RecipeFlowGUI>();
                component.GetType()
                    .GetField("m_recipeWidgetPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, PseudoPrefabManagerBase.LoadAsset(stub.RecipeUISO).GetComponent<RecipeWidgetUIController>());
                component.GetType()
                    .GetField("m_maxOrdersAllowed", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, stub.levelInfo.maxOrderCount);
            }

            component = stub.AudioManagerGO.GetComponent<CampaignAudioManager>();
            (component as AudioManager).m_audioMixer = GameUtils.GetGameMetaEnvironment().RequestComponent<ManagerDirectory>().RequestManager<AudioManager>().m_audioMixer;
            AudioClip music =
                stub.levelInfo.inLevelMusic != null ? stub.levelInfo.inLevelMusic :
                stub.levelInfo.inLevelMusicSO != null ? PseudoPrefabManagerBase.LoadAsset<AudioClip>(stub.levelInfo.inLevelMusicSO) : null;
            component.GetType()
                .GetField("m_inLevelMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, music);
            component.GetType()
                .GetField("m_inLevelAmbiences", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, stub.levelInfo.inLevelAmbiences.Select(x => (GameLoopingAudioTag)x).ToArray());
            component.GetType()
                .GetField("m_summaryScreenMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset<AudioClip>(stub.RoundResultsSO));
            AudioDirectoryData[] m_audioDirectories = new AudioDirectoryData[stub.levelInfo.audioDirectorySOs.Length];
            for (int i = 0; i < stub.levelInfo.audioDirectorySOs.Length; i++)
            {
                m_audioDirectories[i] = PseudoPrefabManagerBase.LoadAsset<AudioDirectoryData>(stub.levelInfo.audioDirectorySOs[i]);
                foreach (var audio in m_audioDirectories[i].LoopingAudio)
                    if (audio.Tag == GameLoopingAudioTag.Flamethrower)
                        audio.Volume = 0.5f;
            }
            typeof(AudioManager)
                .GetField("m_audioDirectories", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, m_audioDirectories);

            component = stub.PlayerSwitchingManagerGO.GetComponent<PlayerSwitchingManager>();
            component.GetType()
                .GetField("m_transitionParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset(stub.PFXSOs[0]).GetComponent<ParticleSystem>());
            component.GetType()
                .GetField("m_transitionStartParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset(stub.PFXSOs[1]).GetComponent<ParticleSystem>());
            component.GetType()
                .GetField("m_transitionEndParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset(stub.PFXSOs[2]).GetComponent<ParticleSystem>());

            component = stub.BootstrapManagerGO.GetComponent<KitchenBootstrapManager>();
            ChefAvatarData chefAvatarData = PseudoPrefabManagerBase.LoadAsset<ChefAvatarData>(stub.PlayerBlackCatSO);
            ChefColourData[] chefColourData = stub.PlayerColourSOs.Select(x => PseudoPrefabManagerBase.LoadAsset<ChefColourData>(x)).ToArray();
            component.GetType()
                .GetField("m_playerOneChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[0]));
            component.GetType()
                .GetField("m_playerTwoChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[1]));
            component.GetType()
                .GetField("m_playerThreeChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[2]));
            component.GetType()
                .GetField("m_playerFourChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[3]));
            typeof(BootstrapManager)
                .GetField("m_gameMetaEnvironmentPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset(stub.GameMetaEnvironmentSO));
            component.GetType()
                .GetField("m_bootstrapConfig", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LevelConfigSetup.SetupConfig(stub.levelInfo, 4));

            if (stub.KillPlaneGO != null)
            {
                component = stub.KillPlaneGO.GetComponent<RespawnCollider>();
                if (stub.levelInfo.onDeathEffectSO != null)
                    (component as RespawnCollider).m_onDeathEffect = PseudoPrefabManagerBase.LoadAsset(stub.levelInfo.onDeathEffectSO);
            }
        }
    }
}
