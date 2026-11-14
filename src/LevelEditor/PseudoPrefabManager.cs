using AssetBundles;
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
        public static Dictionary<string, Material> editedMaterials = new Dictionary<string, Material>();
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
                    .SetValue(gameSession1.Progress, LevelConfigSetup.SetupSceneDirectoryData(stub.configTemplateSO, new LevelInfoSO[] { stub.levelInfo }));
                var sceneDirectoryVarientEntry = gameSession1.Progress.GetSceneDirectory().Scenes[0].GetSceneVarient(4);
                gameSession1.LevelSettings = new GameSession.GameLevelSettings() { SceneDirectoryVarientEntry = sceneDirectoryVarientEntry };
            }

            editedMaterials.Clear();
            CustomRecipeOptionalRegister.BuildMaxCompositionDict(stub.levelInfo);
            ResetAllPseudoPrefabs();
        }

        public static void OnDestroy(PseudoPrefabManagerStub stub)
        {
            PseudoPrefabManager.stub = null;
            RuntimePrefabManager.ClearAllRuntimePrefabs(isQuit: false);
            isInCustomLevel = false;
            editedMaterials.Clear();
        }

        // set all prefab ref in the scene
        private static void SetAssetRef(PseudoPrefabManagerStub stub)
        {
            Component component = stub.FlowManagerGO.GetComponent<LevelIntroFlowroutine>();
            LevelIntroFlowroutineData m_data = (LevelIntroFlowroutineData)component.GetType()
                .GetField("m_data", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(component);
            m_data.GoUIPrefab = LoadAsset(stub.GoSO);
            m_data.ReadyUIPrefab = LoadAsset(stub.ReadySO);
            m_data.TutorialPopup.Prefab = LoadAsset(stub.TutorialSplashSO);

            component = stub.FlowManagerGO.GetComponent<FlowControllerBase>();
            if (component is KitchenFlowControllerBase)
            {
                KitchenFlowControllerBase kitchenFlowControllerBase = component as KitchenFlowControllerBase;
                kitchenFlowControllerBase.m_maxOrdersAllowed = stub.levelInfo.maxOrderCount;
            }
            if (component is HordeFlowController)
            {
                HordeFlowController hordeFlowController = component as HordeFlowController;
                hordeFlowController.m_uiPrefab = LoadAsset(stub.hordeModeUISO);
                hordeFlowController.m_waveNumberUIPrefab = LoadAsset(stub.hordeWaveNumberUISO);
            }

            if (stub.RecipeUIGO != null)
            {
                component = stub.RecipeUIGO.GetComponent<RecipeFlowGUI>();
                component.GetType()
                    .GetField("m_recipeWidgetPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, LoadAsset(stub.RecipeUISO).GetComponent<RecipeWidgetUIController>());
                component.GetType()
                    .GetField("m_maxOrdersAllowed", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, stub.levelInfo.maxOrderCount);
            }

            component = stub.AudioManagerGO.GetComponent<CampaignAudioManager>();
            (component as AudioManager).m_audioMixer = GameUtils.GetGameMetaEnvironment().RequestComponent<ManagerDirectory>().RequestManager<AudioManager>().m_audioMixer;
            AudioClip music =
                stub.levelInfo.inLevelMusic != null ? stub.levelInfo.inLevelMusic :
                stub.levelInfo.inLevelMusicSO != null ? LoadAsset<AudioClip>(stub.levelInfo.inLevelMusicSO) : null;
            component.GetType()
                .GetField("m_inLevelMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, music);
            component.GetType()
                .GetField("m_inLevelAmbiences", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, stub.levelInfo.inLevelAmbiences.Select(x => (GameLoopingAudioTag)x).ToArray());
            component.GetType()
                .GetField("m_summaryScreenMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset<AudioClip>(stub.RoundResultsSO));
            AudioDirectoryData[] m_audioDirectories = new AudioDirectoryData[stub.levelInfo.audioDirectorySOs.Length];
            for (int i = 0; i < stub.levelInfo.audioDirectorySOs.Length; i++)
            {
                m_audioDirectories[i] = LoadAsset<AudioDirectoryData>(stub.levelInfo.audioDirectorySOs[i]);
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
                .SetValue(component, LoadAsset(stub.PFXSOs[0]).GetComponent<ParticleSystem>());
            component.GetType()
                .GetField("m_transitionStartParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.PFXSOs[1]).GetComponent<ParticleSystem>());
            component.GetType()
                .GetField("m_transitionEndParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.PFXSOs[2]).GetComponent<ParticleSystem>());

            component = stub.BootstrapManagerGO.GetComponent<KitchenBootstrapManager>();
            ChefAvatarData chefAvatarData = LoadAsset<ChefAvatarData>(stub.PlayerBlackCatSO);
            ChefColourData[] chefColourData = stub.PlayerColourSOs.Select(x => LoadAsset<ChefColourData>(x)).ToArray();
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
                .SetValue(component, LoadAsset(stub.GameMetaEnvironmentSO));
            component.GetType()
                .GetField("m_bootstrapConfig", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LevelConfigSetup.SetupConfig(stub.configTemplateSO, stub.levelInfo, 4));

            if (stub.KillPlaneGO != null)
            {
                component = stub.KillPlaneGO.GetComponent<RespawnCollider>();
                if (stub.levelInfo.onDeathEffectSO != null)
                    (component as RespawnCollider).m_onDeathEffect = LoadAsset(stub.levelInfo.onDeathEffectSO);
            }
        }

        public static void ResetAllPseudoPrefabs()
        {
            Stub[] stubs = GameObject.FindObjectsOfType<Stub>();
            foreach (var stub in stubs)
            {
                if (stub.GetType() == typeof(PseudoPrefabStub))
                    stub.gameObject.AddComponent<PseudoPrefab>();
                else if (stub.GetType() == typeof(PseudoPrefabDispenserStub))
                    stub.gameObject.AddComponent<PseudoPrefabDispenser>();
                else if (stub.GetType() == typeof(PseudoPrefabCookingUtensilStub))
                    stub.gameObject.AddComponent<PseudoPrefabCookingUtensil>();
                else if (stub.GetType() == typeof(PseudoPrefabPlateReturnStub))
                    stub.gameObject.AddComponent<PseudoPrefabPlateReturn>();
                else if (stub.GetType() == typeof(PseudoPrefabPlayerStub))
                    stub.gameObject.AddComponent<PseudoPrefabPlayer>();
                else if (stub.GetType() == typeof(PseudoPrefabServingStationStub))
                    stub.gameObject.AddComponent<PseudoPrefabServingStation>();
                else if (stub.GetType() == typeof(PseudoPrefabCleanPlateStackStub))
                    stub.gameObject.AddComponent<PseudoPrefabCleanPlateStack>();
                else if (stub.GetType() == typeof(PseudoPrefabNPCStub))
                    stub.gameObject.AddComponent<PseudoPrefabNPC>();
                else if (stub.GetType() == typeof(PseudoPrefabMeshWithMaterialStub))
                    stub.gameObject.AddComponent<PseudoPrefabMeshWithMaterial>();
                else if (stub.GetType() == typeof(PseudoPrefabFlamethrowerStub))
                    stub.gameObject.AddComponent<PseudoPrefabFlamethrower>();
                else if (stub.GetType() == typeof(PseudoPrefabAttachingFoodSpawnerStub))
                    stub.gameObject.AddComponent<PseudoPrefabAttachingFoodSpawner>();
                else if (stub.GetType() == typeof(PseudoPrefabTravelatorStub))
                    stub.gameObject.AddComponent<PseudoPrefabTravelator>();
                else if (stub.GetType() == typeof(PseudoPrefabTeleportalStub))
                    stub.gameObject.AddComponent<PseudoPrefabTeleportal>();
                else if (stub.GetType() == typeof(PseudoPrefabConveyorStub))
                    stub.gameObject.AddComponent<PseudoPrefabConveyor>();
                else if (stub.GetType() == typeof(PseudoPrefabTerminalStub))
                    stub.gameObject.AddComponent<PseudoPrefabTerminal>();
                else if (stub.GetType() == typeof(PseudoPrefabMarkerStub))
                    stub.gameObject.AddComponent<PseudoPrefabMarker>();
                else if (stub.GetType() == typeof(PseudoPrefabSwitchStub))
                    stub.gameObject.AddComponent<PseudoPrefabSwitch>();
                else if (stub.GetType() == typeof(PseudoPrefabPressureSwitchStub))
                    stub.gameObject.AddComponent<PseudoPrefabPressureSwitch>();
                else if (stub.GetType() == typeof(PseudoPrefabBurnerStub))
                    stub.gameObject.AddComponent<PseudoPrefabBurner>();
                else if (stub.GetType() == typeof(PseudoPrefabReplaceMaterialStub))
                    stub.gameObject.AddComponent<PseudoPrefabReplaceMaterial>();
                else if (stub.GetType() == typeof(PseudoPrefabIngredientSprayStub))
                    stub.gameObject.AddComponent<PseudoPrefabIngredientSpray>();
                else if (stub.GetType() == typeof(PseudoPrefabToggleSwitchStub))
                    stub.gameObject.AddComponent<PseudoPrefabToggleSwitch>();
                else if (stub.GetType() == typeof(PseudoPrefabHeatedOvenStub))
                    stub.gameObject.AddComponent<PseudoPrefabHeatedOven>();
                else if (stub.GetType() == typeof(PseudoPrefabAutoWorkstationStub))
                    stub.gameObject.AddComponent<PseudoPrefabAutoWorkstation>();
                else if (stub.GetType() == typeof(PseudoPrefabLockableStub))
                    stub.gameObject.AddComponent<PseudoPrefabLockable>();
                else if (stub.GetType() == typeof(PseudoPrefabServingStationHordeStub))
                    stub.gameObject.AddComponent<PseudoPrefabServingStationHorde>();

                else if (stub.GetType() == typeof(FloatingObjectShakeStub))
                    stub.gameObject.AddComponent<FloatingObjectShake>();
                else if (stub.GetType() == typeof(FollowPseudoPlayerStub))
                    stub.gameObject.AddComponent<FollowPseudoPlayer>();
                else if (stub.GetType() == typeof(TutorialRecipeGUIStub))
                    stub.gameObject.AddComponent<TutorialRecipeGUI>();

                else if (stub.GetType() == typeof(PseudoParticleSystemStub))
                    stub.gameObject.AddComponent<PseudoParticleSystem>();
                else if (stub.GetType() == typeof(SetupPushableObjectStub))
                    stub.gameObject.AddComponent<SetupPushableObject>();
                else if (stub.GetType() == typeof(SetupCannonStub))
                    stub.gameObject.AddComponent<SetupCannon>();
                // SetupCustomXXX is also added in its Awake (patch of SetupCustomPrefabStub.Awake)
                // since they could be prefabs to spawn during runtime
                else if (stub is SetupCustomPrefabStub)
                    Patch.SetupCustomPrefabStub_Awake_Patch(stub as SetupCustomPrefabStub);
            }

            foreach (var stub in stubs)
            {
                if (stub is PseudoPrefabStub)
                    stub.GetComponent<PseudoPrefab>().LateSetup();
                else if (stub is FollowPseudoPlayerStub)
                    stub.GetComponent<FollowPseudoPlayer>().LateSetup();
                else if (stub is SetupCustomPrefabStub)
                    stub.GetComponent<SetupCustomPrefab>().LateSetup();
            }
        }

        public static void SetupAfterStartSynchronisingAllPseudoPrefabs()
        {
            PseudoPrefab[] pseudoPrefabs = GameObject.FindObjectsOfType<PseudoPrefab>();
            foreach (var pseudoPrefab in pseudoPrefabs)
                pseudoPrefab.SetupAfterStartSynchronising();
        }

        public static AssetBundle GetAssetBundle(string bundleName)
        {
            string error;
            return AssetBundleManager.GetLoadedAssetBundle(bundleName, out error).m_AssetBundle;
        }

        public static GameObject LoadAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            return LoadAsset<GameObject>(pseudoPrefabSO);
        }

        public static T LoadAsset<T>(PseudoPrefabSO pseudoPrefabSO) where T : UnityEngine.Object
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is T)
                return pseudoPrefabSO.asset as T;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            return bundle.LoadAsset<T>(pseudoPrefabSO.assetPath);
        }

        public static Sprite LoadSpriteSubAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is Sprite)
                return pseudoPrefabSO.asset as Sprite;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            var sprite = bundle.LoadAssetWithSubAssets<Sprite>(pseudoPrefabSO.assetPath);
            return sprite.Length > 0 ? sprite[0] : null;
        }

        public static Mesh LoadMeshSubAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is Mesh)
                return pseudoPrefabSO.asset as Mesh;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            var mesh = bundle.LoadAssetWithSubAssets<Mesh>(pseudoPrefabSO.assetPath);
            return mesh.Length > 0 ? mesh[0] : null;
        }
    }
}
