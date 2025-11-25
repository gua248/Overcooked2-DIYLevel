using OC2DIYLevel.Extension;
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;


namespace OC2DIYLevel
{
    public static class DIYLevelEntryUI
    {
        public static string selectedLevel = string.Empty;

        public static Button.ButtonClickedEvent ShowLevelSelectionMenu;
        
        private static FrontendOptionsMenu gameSettingsMenu = null;
        private static FrontendOptionsMenu levelSelectionMenu = null;
        private static DlcSelectButton dlcSelectButton = null;

        private static bool Added
        {
            get
            {
                levelSelectionMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/LevelSelectionMenu")?.GetComponent<FrontendOptionsMenu>();
                return levelSelectionMenu != null;
            }
        }

        public static void AddUI()
        {
            AddDLCMenuUI();
            if (!Added)
            {
                AddLevelSelectionUI();
                AddLevelUI();
            }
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

        private static void AddLevelSelectionUI()
        {
            gameSettingsMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();

            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();

            GameObject levelSelectionMenuObj = GameObject.Instantiate(gameSettingsMenu.gameObject);
            levelSelectionMenuObj.name = "LevelSelectionMenu";
            levelSelectionMenuObj.SetActive(false);
            levelSelectionMenuObj.transform.SetParent(gameSettingsMenu.transform.parent, false);
            levelSelectionMenuObj.transform.SetSiblingIndex(levelSelectionMenuObj.transform.parent.Find("DLCMenu").GetSiblingIndex() + 1);

            levelSelectionMenu = levelSelectionMenuObj.GetComponent<FrontendOptionsMenu>();
            T17Text text = levelSelectionMenu.transform.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            if (Localization.GetLanguage() == SupportedLanguages.Chinese)
            {
                text.text = "更多关卡";
                text.m_LocalizationTag = "\"更多关卡\"";
            }
            else
            {
                text.text = "More Levels";
                text.m_LocalizationTag = "\"More Levels\"";
            }
            Transform menuBody = levelSelectionMenu.transform.Find("SettingsBody");
            menuBody.Find("Cancel").gameObject.Destroy();
            menuBody.Find("Confirm").gameObject.Destroy();
            menuBody.Find("ContentConsole").gameObject.Destroy();
            menuBody.Find("VersionNumber").gameObject.Destroy();
            Transform content = menuBody.Find("ContentPC/Viewport/Content");
            for (int i = content.childCount - 1; i >= 0; i--)
                content.GetChild(i).gameObject.Destroy();
            RectTransform rect = menuBody.Find("ContentPC").GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 0);
            levelSelectionMenu.DoSingleTimeInitialize();
            levelSelectionMenu.Hide(true, false);
            levelSelectionMenu.GetType()
                .GetField("m_ConsoleTopSelectable", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(levelSelectionMenu, null);
            levelSelectionMenu.GetType()
                .GetField("m_SyncOptions", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(levelSelectionMenu, new ISyncUIWithOption[0]);
            levelSelectionMenu.GetType()
                .GetField("m_VersionString", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(levelSelectionMenu, null);
            levelSelectionMenu.OnShow = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.CreateDelegate(
                typeof(BaseMenuBehaviour.BaseMenuBehaviourEvent),
                frontendRootMenu,
                frontendRootMenu.GetType().GetMethod("OnMenuShow", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic));
            levelSelectionMenu.OnHide = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.CreateDelegate(
                typeof(BaseMenuBehaviour.BaseMenuBehaviourEvent),
                frontendRootMenu,
                frontendRootMenu.GetType().GetMethod("OnMenuHide", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic));

            ShowLevelSelectionMenu = new Button.ButtonClickedEvent();
            ShowLevelSelectionMenu.AddListener(delegate ()
            {
                GamepadUser user = (GamepadUser)frontendRootMenu.GetType()
                    .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(frontendRootMenu);
                levelSelectionMenu.Show(user, frontendRootMenu, root, false);
            });
        }

        private static void AddLevelUI()
        {
            if (levelSelectionMenu == null) return;
            GameObject template = gameSettingsMenu.transform.Find("SettingsBody/ContentPC/Viewport/Content/ScreenAdjuster").gameObject;

            foreach (var kv in DIYLevelAssetBundleManager.levelSetInfos)
            {
                var levelSet = kv.Value;
                foreach (var level in levelSet.levelInfos)
                {
                    GameObject levelObj = GameObject.Instantiate(template);
                    levelObj.name = $"Level_{levelSet.levelSetName}_{level.levelName}";
                    levelObj.transform.SetParent(levelSelectionMenu.transform.Find("SettingsBody/ContentPC/Viewport/Content"), false);
                    T17Text text = levelObj.transform.Find("Title").GetComponent<T17Text>();
                    if (Localization.GetLanguage() == SupportedLanguages.Chinese)
                    {
                        text.text = $"{levelSet.levelSetNameZH} - {level.levelNameZH}";
                        text.m_LocalizationTag = $"\"{levelSet.levelSetNameZH} - {level.levelNameZH}\"";
                    }
                    else
                    {
                        text.text = $"{levelSet.levelSetName} - {level.levelName}";
                        text.m_LocalizationTag = $"\"{levelSet.levelSetName} - {level.levelName}\"";
                    }
                    T17Button button = levelObj.GetComponent<T17Button>();
                    Button.ButtonClickedEvent buttonClickedEvent = new Button.ButtonClickedEvent();
                    buttonClickedEvent.AddListener(delegate ()
                    {
                        if (AnalyticsPublicizer.IsServer())
                            OnLevelSelected(level.sceneName);
                    });
                    button.onClick = buttonClickedEvent;
                }
            }
        }

        private static void OnLevelSelected(string sceneName)
        {
            FrontendDLCMenu frontendDLCMenu = dlcSelectButton.GetType()
                .GetField("m_buttonHandler", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(dlcSelectButton) as FrontendDLCMenu;
            SelectSaveDialog selectSaveDialog = T17FrontendFlow.Instance.gameObject.RequireComponentRecursive<SelectSaveDialog>();
            selectSaveDialog.Mode = SaveDialogMode.LoadGame;
            selectSaveDialog.DLC = DIYLevelAssetBundleManager.diyDLCFrontendData.m_DLCID;
            selectSaveDialog.Show(frontendDLCMenu.CurrentGamepadUser, frontendDLCMenu, null, false);

            selectedLevel = sceneName;
        }
    }
}
