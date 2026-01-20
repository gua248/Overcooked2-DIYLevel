using OC2DIYLevel.Extension;
using System;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using UnityEngine.UI;


namespace OC2DIYLevel
{
    public static class DIYLevelEntryUI
    {
        public static string selectedLevel = string.Empty;

        public static Button.ButtonClickedEvent ShowLevelSelectionMenu;
        
        private static FrontendOptionsMenu levelSetSelectionMenu = null;
        private static FrontendOptionsMenu[] levelSelectionMenus = new FrontendOptionsMenu[0];
        private static DlcSelectButton dlcSelectButton = null;

        private static bool Added
        {
            get
            {
                levelSetSelectionMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/LevelSetSelectionMenu")?.GetComponent<FrontendOptionsMenu>();
                return levelSetSelectionMenu != null;
            }
        }

        public static void AddUI()
        {
            AddDLCMenuUI();
            if (!Added)
            {
                AddLevelSetSelectionUI();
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

        private static FrontendOptionsMenu InstantiateMenu(string name, string titleZH, string title)
        {
            FrontendOptionsMenu gameSettingsMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();

            GameObject menuObj = GameObject.Instantiate(gameSettingsMenu.gameObject);
            menuObj.name = name;
            menuObj.SetActive(false);
            menuObj.transform.SetParent(gameSettingsMenu.transform.parent, false);
            menuObj.transform.SetSiblingIndex(menuObj.transform.parent.Find("Friends").GetSiblingIndex());

            var menu = menuObj.GetComponent<FrontendOptionsMenu>();
            T17Text text = menu.transform.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            if (Localization.GetLanguage() == SupportedLanguages.Chinese)
            {
                text.text = titleZH;
                text.m_LocalizationTag = $"\"{titleZH}\"";
            }
            else
            {
                text.text = title;
                text.m_LocalizationTag = $"\"{title}\"";
            }
            Transform menuBody = menu.transform.Find("SettingsBody");
            menuBody.Find("Cancel").gameObject.Destroy();
            menuBody.Find("Confirm").gameObject.Destroy();
            menuBody.Find("ContentConsole").gameObject.Destroy();
            menuBody.Find("VersionNumber").gameObject.Destroy();
            Transform content = menuBody.Find("ContentPC/Viewport/Content");
            for (int i = content.childCount - 1; i >= 0; i--)
                content.GetChild(i).gameObject.Destroy();
            RectTransform rect = menuBody.Find("ContentPC").GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 0);
            menu.DoSingleTimeInitialize();
            menu.Hide(true, false);
            menu.GetType()
                .GetField("m_ConsoleTopSelectable", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, null);
            menu.GetType()
                .GetField("m_SyncOptions", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, new ISyncUIWithOption[0]);
            menu.GetType()
                .GetField("m_VersionString", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, null);
            menu.OnShow = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.CreateDelegate(
                typeof(BaseMenuBehaviour.BaseMenuBehaviourEvent),
                frontendRootMenu,
                frontendRootMenu.GetType().GetMethod("OnMenuShow", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic));
            menu.OnHide = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.CreateDelegate(
                typeof(BaseMenuBehaviour.BaseMenuBehaviourEvent),
                frontendRootMenu,
                frontendRootMenu.GetType().GetMethod("OnMenuHide", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic));
            return menu;
        }

        private static T17Button InstantiateButton(FrontendOptionsMenu parent, string name, string titleZH, string title)
        {
            FrontendOptionsMenu gameSettingsMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();
            GameObject template = gameSettingsMenu.transform.Find("SettingsBody/ContentPC/Viewport/Content/ScreenAdjuster").gameObject;
            GameObject buttonObj = GameObject.Instantiate(template);
            buttonObj.name = name;
            buttonObj.transform.SetParent(parent.transform.Find("SettingsBody/ContentPC/Viewport/Content"), false);
            T17Text text1 = buttonObj.transform.Find("Title").GetComponent<T17Text>();
            if (Localization.GetLanguage() == SupportedLanguages.Chinese)
            {
                text1.text = titleZH;
                text1.m_LocalizationTag = $"\"{titleZH}\"";
            }
            else
            {
                text1.text = title;
                text1.m_LocalizationTag = $"\"{title}\"";
            }
            T17Button button = buttonObj.GetComponent<T17Button>();
            return button;
        }

        private static void AddLevelSetSelectionUI()
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();

            levelSetSelectionMenu = InstantiateMenu("LevelSetSelectionMenu", "更多关卡", "More Levels");

            ShowLevelSelectionMenu = new Button.ButtonClickedEvent();
            ShowLevelSelectionMenu.AddListener(delegate ()
            {
                GamepadUser user = (GamepadUser)frontendRootMenu.GetType()
                    .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(frontendRootMenu);
                levelSetSelectionMenu.Show(user, frontendRootMenu, root, false);
            });
        }

        private static void AddLevelUI()
        {
            if (levelSetSelectionMenu == null) return;
            FrontendOptionsMenu gameSettingsMenu = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();
            GameObject template = gameSettingsMenu.transform.Find("SettingsBody/ContentPC/Viewport/Content/ScreenAdjuster").gameObject;
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();

            levelSelectionMenus = new FrontendOptionsMenu[DIYLevelAssetBundleManager.levelSetInfos.Count];
            for (int i = 0; i < DIYLevelAssetBundleManager.levelSetInfos.Count; i++)
            {
                var levelSet = DIYLevelAssetBundleManager.levelSetInfos[i].Value;
                levelSelectionMenus[i] = InstantiateMenu($"LevelSelectionMenu_{levelSet.levelSetName}", levelSet.levelSetNameZH, levelSet.levelSetName);
                T17Button button = InstantiateButton(levelSetSelectionMenu, $"LevelSet_{levelSet.levelSetName}", levelSet.levelSetNameZH, levelSet.levelSetName);
                Button.ButtonClickedEvent buttonClickedEvent = new Button.ButtonClickedEvent();
                int j = i;
                buttonClickedEvent.AddListener(delegate ()
                {
                    GamepadUser user = (GamepadUser)frontendRootMenu.GetType()
                    .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(frontendRootMenu);
                    levelSelectionMenus[j].Show(user, levelSetSelectionMenu, root, false);
                });
                button.onClick = buttonClickedEvent;

                foreach (var level in levelSet.levelInfos)
                {
                    T17Button levelButton = InstantiateButton(levelSelectionMenus[i], $"Level_{levelSet.levelSetName}_{level.levelName}", level.levelNameZH, level.levelName);
                    Button.ButtonClickedEvent buttonClickedEvent1 = new Button.ButtonClickedEvent();
                    buttonClickedEvent1.AddListener(delegate ()
                    {
                        if (AnalyticsPublicizer.IsServer())
                            OnLevelSelected(level.sceneName);
                    });
                    levelButton.onClick = buttonClickedEvent1;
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
