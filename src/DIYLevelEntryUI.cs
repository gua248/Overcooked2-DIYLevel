using LevelEditorStub;
using OC2DIYLevel.Networking;
using System;
using System.Reflection;
using Team17.Online.Multiplayer;
using UnityEngine;
using UnityEngine.UI;


namespace OC2DIYLevel
{
    public static class DIYLevelEntryUI
    {
        public static LevelSetInfoSO selectedLevelSet = null;
        //public static LevelInfoSO selectedLevel = null;

        private static FrontendOptionsMenu levelSetSelectionMenu = null;
        //private static FrontendOptionsMenu levelSelectionMenu = null;
        private static FrontendOptionsMenu clientsStatusMenu = null;
        private static DlcSelectButton dlcSelectButton = null;

        public static void AddUI()
        {
            AddDLCMenuUI();
            AddClientsStatusMenuUI();
            AddLevelSetSelectionUI();
            //AddLevelSelectionUI();
            DIYLevelCommunication.PlayersChanged -= OnPlayersChange;
            DIYLevelCommunication.PlayersChanged += OnPlayersChange;
        }

        private static void AddDLCMenuUI()
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/DLCMenu/DLCBody/CarouselRootMenu");
            if (root == null) return;

            GameObject entryUIObject = root.transform.Find("Postcard (7)").gameObject;
            entryUIObject.SetActive(true);
            dlcSelectButton = entryUIObject.GetComponent<DlcSelectButton>();
            dlcSelectButton.Setup(DIYLevelAssetBundleManager.diyDLCFrontendData);
            (dlcSelectButton.GetType()
                .GetField("m_middleButton", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(dlcSelectButton) as Component).gameObject.SetActive(false);
        }

        private static void AddClientsStatusMenuUI()
        {
            clientsStatusMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/ClientsStatusMenu")?.GetComponent<FrontendOptionsMenu>();
            if (clientsStatusMenu != null) return;

            Button.ButtonClickedEvent button1ClickedEvent = new Button.ButtonClickedEvent();
            button1ClickedEvent.AddListener(() => clientsStatusMenu.OnCancelClicked());
            Button.ButtonClickedEvent button2ClickedEvent = new Button.ButtonClickedEvent();
            button2ClickedEvent.AddListener(() => DIYLevelCommunication.RequestHandshake());
            clientsStatusMenu = UIUtils.CreateMenu(
                "ClientsStatusMenu", "MOD STATUS", "模组信息",
                "BACK", "返回", button1ClickedEvent,
                "REFRESH", "刷新", button2ClickedEvent,
                width: 1.3f);
            if (clientsStatusMenu == null) return;

            clientsStatusMenu.AddRefreshingIcon();
        }

        private static T17Button AddLevelSetButton(LevelSetInfoSO levelSet)
        {
            if (levelSetSelectionMenu == null) return null;

            string version = levelSet.version;
            string author = levelSet.author;
            string levelSetName = UIUtils.GetLocalizedText(levelSet.levelSetName, levelSet.levelSetNameZH);

            float[] widthRatios = new float[] { 0.05f, 0.55f, 0.02f, 0.08f, 0.04f, 0.26f };
            string[] names = new string[]
            {
                "Sep0",
                "LevelSetName",
                "Sep1",
                "Version",
                "Sep2",
                "Author",
            };
            string[] contents = new string[]
            {
                "",
                levelSetName,
                string.IsNullOrEmpty(version) ? "" : "<color=#FFFFFF66>v</color>",
                $"<color=#BFFF80>{version}</color>",
                string.IsNullOrEmpty(author) ? "" : "<color=#FFFFFF66>by</color>",
                $"<color=#FFEA99>{author}</color>",
            };

            return UIUtils.AddButton(
                levelSetSelectionMenu, $"LevelSet_{levelSet.levelSetName}", null, null,
                names, contents, widthRatios, TextAnchor.MiddleLeft,
                () => OnLevelSetSelected(levelSet));
        }

        //private static T17Button AddLevelButton(LevelInfoSO level)
        //{
        //    if (levelSelectionMenu == null) return null;
        //    Action action = () =>
        //    {
        //        if (AnalyticsPublicizer.IsServer())
        //            OnLevelSelected(level);
        //    };
        //    T17Button button = UIUtils.AddButton(
        //        levelSelectionMenu, $"Level_{level.levelName}",
        //        level.levelName, level.levelNameZH,
        //        action);
        //    return button;
        //}

        private static void AddLevelSetSelectionUI()
        {
            levelSetSelectionMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/LevelSetSelectionMenu")?.GetComponent<FrontendOptionsMenu>();
            if (levelSetSelectionMenu != null) return;

            levelSetSelectionMenu = UIUtils.CreateMenu("LevelSetSelectionMenu", "More Levels", "更多关卡");

            for (int i = 0; i < DIYLevelAssetBundleManager.levelSetInfos.Count; i++)
            {
                var levelSet = DIYLevelAssetBundleManager.levelSetInfos[i].Value;
                T17Button button = AddLevelSetButton(levelSet);
            }
        }

        public static void ShowLevelSetSelectionMenuWithCheck()
        {
            var status = DIYLevelCommunication.GetClientsStatus();
            if (status == DIYLevelConnectionStatus.Compatible)
            {
                UIUtils.Show(levelSetSelectionMenu);
                return;
            }
            UIUtils.Show(clientsStatusMenu);
            ShowClientsStatusUI();
        }

        private static void OnPlayersChange()
        {
            if (levelSetSelectionMenu == null || clientsStatusMenu == null)
                return;
            if (!clientsStatusMenu.isActiveAndEnabled && !levelSetSelectionMenu.isActiveAndEnabled)
                return;
            var status = DIYLevelCommunication.GetClientsStatus();
            if (levelSetSelectionMenu.isActiveAndEnabled && status != DIYLevelConnectionStatus.Compatible)
            {
                levelSetSelectionMenu.OnCancelClicked();
                UIUtils.Show(clientsStatusMenu);
                ShowClientsStatusUI();
                return;
            }
            if (clientsStatusMenu.isActiveAndEnabled)
            {
                ShowClientsStatusUI();
                return;
            }
        }

        private static void ShowClientsStatusUI()
        {
            if (clientsStatusMenu == null || !clientsStatusMenu.isActiveAndEnabled)
                return;
            var status = DIYLevelCommunication.GetClientsStatus();
            clientsStatusMenu.SetRefreshingIconActive(true);
            if (status == DIYLevelConnectionStatus.Pending)
            {
                return;
            }

            foreach (var player in DIYLevelCommunication.GetPlayers())
            {
                float[] widthRatios = new float[] { 0.04f, 0.1f, 0.04f, 0.3f, 0.04f, 0.2f, 0.04f, 0.2f, 0.04f };
                string[] names = new string[]
                {
                    "Sep0",
                    "PlayerNumber",
                    "Sep1",
                    "DisplayName",
                    "Sep2",
                    "Status",
                    "Sep3",
                    "Version",
                    "Sep4",
                };

                string statusString = player.Status.ToString();
                string versionString = player.Version == null ? "N/A" : player.Version.ToString();
                if (player.Status == DIYLevelConnectionStatus.Incompatible ||
                    player.Status == DIYLevelConnectionStatus.NoMod)
                {
                    statusString = $"<color=#FF3B30>{statusString}</color>";
                    versionString = $"<color=#FF3B30>{versionString}</color>";
                }
                string[] contents = new string[]
                {
                    "|", player.PlayerNumber.ToString(),
                    "|", player.DisplayName,
                    "|", statusString,
                    "|", versionString,
                    "|",
                };

                UIUtils.AddButton(clientsStatusMenu, $"ClientsStatus_{player.PlayerNumber}", null, null,
                    names, contents, widthRatios, TextAnchor.MiddleCenter, null);
            }
            clientsStatusMenu.SetRefreshingIconActive(false);
        }

        //private static void AddLevelSelectionUI()
        //{
        //    levelSelectionMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/LevelSelectionMenu")?.GetComponent<FrontendOptionsMenu>();
        //    if (levelSelectionMenu != null) return;

        //    levelSelectionMenu = UIUtils.CreateMenu("LevelSelectionMenu", "LevelSetName", "LevelSetName");
        //}

        private static void OnLevelSetSelected(LevelSetInfoSO levelSet)
        {
            if (DIYLevelCommunication.GetClientsStatus() != DIYLevelConnectionStatus.Compatible)
                return;

            selectedLevelSet = levelSet;

            //if (levelSetSelectionMenu == null || levelSelectionMenu == null) return;
            //T17Text text = levelSelectionMenu.transform.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            //UIUtils.SetText(text, levelSet.levelSetName, levelSet.levelSetNameZH);
            //UIUtils.ClearAllMenuContent(levelSelectionMenu);
            //foreach (var level in levelSet.levelInfos)
            //{
            //    T17Button levelButton = AddLevelButton(level);
            //}

            //GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            //FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();
            //GamepadUser user = (GamepadUser)frontendRootMenu.GetType()
            //    .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
            //    .GetValue(frontendRootMenu);
            //levelSelectionMenu.Show(user, levelSetSelectionMenu, root, false);

            FrontendDLCMenu frontendDLCMenu = dlcSelectButton.GetType()
                .GetField("m_buttonHandler", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(dlcSelectButton) as FrontendDLCMenu;
            SelectSaveDialog selectSaveDialog = T17FrontendFlow.Instance.gameObject.RequireComponentRecursive<SelectSaveDialog>();
            selectSaveDialog.Mode = SaveDialogMode.LoadGame;
            selectSaveDialog.DLC = DIYLevelAssetBundleManager.diyDLCFrontendData.m_DLCID;
            selectSaveDialog.Show(frontendDLCMenu.CurrentGamepadUser, levelSetSelectionMenu, null, false);
        }

        //private static void OnLevelSelected(LevelInfoSO level)
        //{
        //    selectedLevel = level;
        //    FrontendDLCMenu frontendDLCMenu = dlcSelectButton.GetType()
        //        .GetField("m_buttonHandler", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
        //        .GetValue(dlcSelectButton) as FrontendDLCMenu;
        //    SelectSaveDialog selectSaveDialog = T17FrontendFlow.Instance.gameObject.RequireComponentRecursive<SelectSaveDialog>();
        //    selectSaveDialog.Mode = SaveDialogMode.LoadGame;
        //    selectSaveDialog.DLC = DIYLevelAssetBundleManager.diyDLCFrontendData.m_DLCID;
        //    selectSaveDialog.Show(frontendDLCMenu.CurrentGamepadUser, frontendDLCMenu, null, false);
        //}
    }
}
