using GameModes;
using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OC2DIYLevel
{
    public static class WorldMapPseudoPrefabManager
    {
        public static WorldMapPseudoPrefabManagerStub stub;
        public static bool isInCustomWorldMap = false;

        public static void Awake(WorldMapPseudoPrefabManagerStub stub)
        {
            WorldMapPseudoPrefabManager.stub = stub;
            isInCustomWorldMap = true;
            SetAssetRef(stub);

            GameSession gameSession = GameUtils.GetGameSession();
            stub.BootstrapManagerGO.GetComponent<BootstrapManager>().EnsureSetup();
            if (gameSession == null)
            {
                GameSession gameSession1 = GameUtils.GetGameSession();
                WorldMapFlowController worldMapFlowController = stub.FlowManagerGO.GetComponent<WorldMapFlowController>();
                SceneDirectoryData sceneDirectoryData = (SceneDirectoryData)typeof(WorldMapFlowController)
                    .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(worldMapFlowController);
                typeof(GameProgress)
                    .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(gameSession1.Progress, sceneDirectoryData);
            }

            PseudoPrefabManagerBase.editedMaterials.Clear();
            PseudoPrefabManagerBase.ResetAllPseudoPrefabs();
        }

        public static void OnDestroy(WorldMapPseudoPrefabManagerStub stub)
        {
            WorldMapPseudoPrefabManager.stub = null;
            RuntimePrefabManager.ClearAllRuntimePrefabs(isQuit: false);
            isInCustomWorldMap = false;
            PseudoPrefabManagerBase.editedMaterials.Clear();
        }

        // set all prefab ref in the scene
        private static void SetAssetRef(WorldMapPseudoPrefabManagerStub stub)
        {
            Component component;
            component = stub.AudioManagerGO.GetComponent<AudioManager>();
            AudioDirectoryData[] m_audioDirectories = new AudioDirectoryData[stub.worldMapInfo.audioDirectorySOs.Length];
            for (int i = 0; i < stub.worldMapInfo.audioDirectorySOs.Length; i++)
            {
                m_audioDirectories[i] = PseudoPrefabManagerBase.LoadAsset<AudioDirectoryData>(stub.worldMapInfo.audioDirectorySOs[i]);
                foreach (var audio in m_audioDirectories[i].LoopingAudio)
                    if (audio.Tag == GameLoopingAudioTag.Flamethrower)
                        audio.Volume = 0.5f;
            }
            typeof(AudioManager)
                .GetField("m_audioDirectories", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, m_audioDirectories);

            component = stub.OverlayGO.GetComponent<WorldMapOverlayUIController>();
            typeof(WorldMapOverlayUIController)
                .GetField("m_gameModeUIData", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset<GameModeUIData>(stub.GameModeUIDataSO));

            Font font = PseudoPrefabManagerBase.LoadAsset<Font>(stub.FontSO);
            foreach (var textGO in stub.TextGOs)
            {
                T17Text text = textGO.GetComponent<T17Text>();
                text.font = font;
            }

            WorldMapFlowController worldMapFlowController = stub.FlowManagerGO.GetComponent<WorldMapFlowController>();
            worldMapFlowController.m_hordeModeDialogPrefab = PseudoPrefabManagerBase.LoadAsset(stub.WorldMapInfoPopupSOs[0]).GetComponent<WorldMapInfoPopup>();
            worldMapFlowController.m_newGamePlusDialogPrefab = PseudoPrefabManagerBase.LoadAsset(stub.WorldMapInfoPopupSOs[1]).GetComponent<WorldMapInfoPopup>();
            worldMapFlowController.m_practiceModeDialogPrefab = PseudoPrefabManagerBase.LoadAsset(stub.WorldMapInfoPopupSOs[2]).GetComponent<WorldMapInfoPopup>();
            typeof(WorldMapFlowController)
                .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(worldMapFlowController, LevelConfigSetup.SetupSceneDirectoryData(stub.worldMapInfo.levelSetInfo));

            component = stub.BootstrapManagerGO.GetComponent<BootstrapManager>();
            typeof(BootstrapManager)
                .GetField("m_gameMetaEnvironmentPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, PseudoPrefabManagerBase.LoadAsset(stub.GameMetaEnvironmentSO));

            AudioSource audioSource = stub.MapMusicGO.GetComponent<AudioSource>();
            AudioClip music =
                stub.worldMapInfo.mapMusic != null ? stub.worldMapInfo.mapMusic :
                stub.worldMapInfo.mapMusicSO != null ? PseudoPrefabManagerBase.LoadAsset<AudioClip>(stub.worldMapInfo.mapMusicSO) : null;
            audioSource.clip = music;
        }
    }
}
