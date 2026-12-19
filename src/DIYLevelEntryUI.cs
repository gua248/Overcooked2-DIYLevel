using LevelEditorStub;
using OC2DIYLevel.CustomArcade;
using OC2DIYLevel.Extension;
using System;
using System.Reflection;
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
            button2ClickedEvent.AddListener(OnClientsStatusMenuRefreshClicked);
            clientsStatusMenu = UIUtils.CreateMenu(
                "ClientsStatusMenu", "MOD STATUS", "模组信息",
                "BACK", "返回", button1ClickedEvent,
                "REFRESH", "刷新", button2ClickedEvent);
            if (clientsStatusMenu == null) return;

            clientsStatusMenu.AddRefreshingIcon();
        }

        private static void OnClientsStatusMenuRefreshClicked()
        {
            clientsStatusMenu.SetRefreshingIconActive(true);
            throw new NotImplementedException();
        }

        private static T17Button AddLevelSetButton(LevelSetInfoSO levelSet)
        {
            if (levelSetSelectionMenu == null) return null;
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");

            string version = levelSet.version;
            string author = levelSet.author;
            string levelSetName = UIUtils.GetLocalizedText(levelSet.levelSetName, levelSet.levelSetNameZH);

            T17Button button = UIUtils.AddButton(
                levelSetSelectionMenu, $"LevelSet_{levelSet.levelSetName}",
                null, null, 
                () => OnLevelSetSelected(levelSet));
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

            RectTransform parentRect = button.GetComponent<RectTransform>();
            GameObject titleObj = button.transform.Find("Title").gameObject;
            float currentAnchorX = 0f;
            for (int i = 0; i < widthRatios.Length; i++)
            {
                GameObject child = GameObject.Instantiate(titleObj, parentRect);
                child.name = names[i];
                T17Text text = child.GetComponent<T17Text>();
                text.SetNonLocalizedText(contents[i]);
                text.alignment = TextAnchor.MiddleLeft;

                RectTransform rt = child.GetComponent<RectTransform>();
                float h = rt.sizeDelta.y;
                rt.anchorMin = new Vector2(currentAnchorX, 0.5f);
                rt.anchorMax = new Vector2(currentAnchorX + widthRatios[i], 0.5f);
                rt.offsetMin = new Vector2(0, -h / 2f);
                rt.offsetMax = new Vector2(0, h / 2f);
                currentAnchorX += widthRatios[i];
            }
            titleObj.DestroyImmediate();
            return button;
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

        }

        //private static void AddLevelSelectionUI()
        //{
        //    levelSelectionMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/LevelSelectionMenu")?.GetComponent<FrontendOptionsMenu>();
        //    if (levelSelectionMenu != null) return;

        //    levelSelectionMenu = UIUtils.CreateMenu("LevelSelectionMenu", "LevelSetName", "LevelSetName");
        //}

        private static void OnLevelSetSelected(LevelSetInfoSO levelSet)
        {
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
            selectSaveDialog.Show(frontendDLCMenu.CurrentGamepadUser, frontendDLCMenu, null, false);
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
