using OC2DIYLevel.CustomArcade;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


namespace OC2DIYLevel
{
    public static class UIUtils
    {
        public static List<FrontendOptionsMenu> allMenus = new List<FrontendOptionsMenu>();
        public static List<SelectorOptionPatch> allSelectors = new List<SelectorOptionPatch>();

        public static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static bool Show(BaseMenuBehaviour menu, BaseMenuBehaviour parent = null, bool hideInvoker = false)
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();
            GamepadUser user = (GamepadUser)typeof(BaseMenuBehaviour)
                .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(frontendRootMenu);
            return menu.Show(user, parent ?? frontendRootMenu, root, hideInvoker);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            allMenus.Clear();
            allSelectors.Clear();
        }

        public static void ShowWarningDialog(string message)
        {
            T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
            if (dialog != null)
            {
                dialog.Initialize("Text.Warning", $"\"{message}\"", "Text.Button.Continue",
                    string.Empty, string.Empty, T17DialogBox.Symbols.Warning, true, true, false);
                dialog.Show();
            }
        }

        public static T17Button AddButton(FrontendOptionsMenu menu, string name, string title, string titleZH,
            string[] names, string[] contents, float[] widthRatios, TextAnchor alignment, Action OnClicked = null)
        {
            var button = AddButton(menu, name, title, titleZH, OnClicked);

            RectTransform parentRect = button.GetComponent<RectTransform>();
            GameObject titleObj = button.transform.Find("Title").gameObject;
            float currentAnchorX = 0f;
            for (int i = 0; i < widthRatios.Length; i++)
            {
                GameObject child = GameObject.Instantiate(titleObj, parentRect);
                child.name = names[i];
                T17Text text = child.GetComponent<T17Text>();
                text.SetNonLocalizedText(contents[i]);
                text.alignment = alignment;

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

        public static GameObject AddRefreshingIcon(this FrontendOptionsMenu menu)
        {
            string[] refreshingIconPath = new string[]
            {
                "bundle47",
                "Assets/prefabs/overcooked_legacy/gui/UIPlayer.prefab",
                "UIElements/LoadingIconParent",
            };
            AssetBundle bundle = PseudoPrefabManagerBase.GetAssetBundle(refreshingIconPath[0]);
            GameObject parent = bundle.LoadAsset<GameObject>(refreshingIconPath[1]);
            GameObject refreshingIconPrefab = parent.transform.Find(refreshingIconPath[2]).gameObject;
            GameObject refreshingIcon = GameObject.Instantiate(refreshingIconPrefab);
            refreshingIcon.name = "RefreshingIcon";
            refreshingIcon.SetActive(false);
            RectTransform settingsBody = menu.transform.Find("SettingsBody") as RectTransform;
            refreshingIcon.transform.SetParent(settingsBody, false);
            refreshingIcon.transform.localPosition = new Vector3(0f, settingsBody.sizeDelta.y * 0.07f, 0f);
            refreshingIcon.transform.localScale = Vector3.one * settingsBody.sizeDelta.y * 0.2f;
            return refreshingIcon;
        }

        public static void SetRefreshingIconActive(this FrontendOptionsMenu menu, bool active)
        {
            var view = menu.transform.Find("SettingsBody/ContentPC").GetComponent<T17ScrollView>();
            if (active)
            {
                view.ClearContents();
            }
            else
            {
                view.Hide();
                Show(view, menu);
            }
            menu.transform.Find("SettingsBody/RefreshingIcon").gameObject.SetActive(active);
        }

        public static FrontendOptionsMenu CreateMenu(string name, string title, string titleZH, float width = 1.0f)
        {
            return CreateMenu(name, title, titleZH, false, width: width);
        }

        public static FrontendOptionsMenu CreateMenu(
            string name, string title, string titleZH,
            string button1Title, string button1TitleZH, Button.ButtonClickedEvent button1ClickedEvent,
            string button2Title, string button2TitleZH, Button.ButtonClickedEvent button2ClickedEvent,
            float width = 1.0f)
        {
            return CreateMenu(
                name, title, titleZH, true,
                button1Title, button1TitleZH, button1ClickedEvent,
                button2Title, button2TitleZH, button2ClickedEvent,
                width: width);
        }

        private static FrontendOptionsMenu CreateMenu(
            string name, string title, string titleZH, bool hasButton,
            string button1Title = null, string button1TitleZH = null, Button.ButtonClickedEvent button1ClickedEvent = null,
            string button2Title = null, string button2TitleZH = null, Button.ButtonClickedEvent button2ClickedEvent = null,
            float width = 1.0f)
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return null;
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();
            FrontendOptionsMenu gameSettingsMenu = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();

            GameObject menuObj = GameObject.Instantiate(gameSettingsMenu.gameObject);
            menuObj.name = name;
            menuObj.SetActive(false);
            menuObj.transform.SetParent(gameSettingsMenu.transform.parent, false);
            menuObj.transform.SetSiblingIndex(menuObj.transform.parent.Find("Friends").GetSiblingIndex());
            FrontendOptionsMenu menu = menuObj.GetComponent<FrontendOptionsMenu>();
            T17Text text = menu.transform.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            SetText(text, title, titleZH);
            Transform menuBody = menu.transform.Find("SettingsBody");
            T17Text versionString = (T17Text)menu.GetType()
                .GetField("m_VersionString", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(menu);
            string minText = GetLocalizedText("Min.", "最低兼容");
            versionString.SetNonLocalizedText($"v{DIYLevelPlugin.VERSION} | {minText} v{DIYLevelPlugin.MINCOMPATIBLEVERSION}");
            versionString.color = new Color32(26, 61, 92, 255);
            menu.GetType()
                .GetField("m_VersionString", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, null);
 
            RectTransform rect = menuBody.Find("ContentPC").GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(rect.sizeDelta.x * width, rect.sizeDelta.y);
            //rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 0);
            
            ClearAllMenuContent(menu);
 
            menu.DoSingleTimeInitialize();
            menu.Hide(true, false);
            menu.GetType()
                .GetField("m_ConsoleTopSelectable", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, null);
            menu.GetType()
                .GetField("m_SyncOptions", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, new ISyncUIWithOption[0]);
            MethodInfo methodOnShow = typeof(FrontendRootMenu).GetMethod("OnMenuShow", BindingFlags.NonPublic | BindingFlags.Instance);
            BaseMenuBehaviour.BaseMenuBehaviourEvent onShow = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.CreateDelegate(typeof(BaseMenuBehaviour.BaseMenuBehaviourEvent), frontendRootMenu, methodOnShow);
            menu.OnShow = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.Combine(menu.OnShow, onShow);
            MethodInfo methodOnHide = typeof(FrontendRootMenu).GetMethod("OnMenuHide", BindingFlags.NonPublic | BindingFlags.Instance);
            BaseMenuBehaviour.BaseMenuBehaviourEvent onHide = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.CreateDelegate(typeof(BaseMenuBehaviour.BaseMenuBehaviourEvent), frontendRootMenu, methodOnHide);
            menu.OnHide = (BaseMenuBehaviour.BaseMenuBehaviourEvent)Delegate.Combine(menu.OnHide, onHide);

            menu.transform.Find("SettingsBody/ContentPC").GetComponent<T17ScrollView>().m_ContentIsDynamic = true;

            if (!hasButton)
            {
                menuBody.Find("Cancel").gameObject.Destroy();
                menuBody.Find("Confirm").gameObject.Destroy();
            }
            else
            {
                T17Button button1 = menuBody.Find("Cancel").gameObject.GetComponent<T17Button>();
                button1.gameObject.name = "Button1";
                T17Text text1 = button1.transform.Find("Text").GetComponent<T17Text>();
                SetText(text1, button1Title, button1TitleZH);
                foreach (Component component in button1.GetComponents<Component>())
                    if (component.GetType().Name == "SetNavigationForPlatform")
                        Component.DestroyImmediate(component);
                button1.onClick = button1ClickedEvent;

                T17Button button2 = menuBody.Find("Confirm").gameObject.GetComponent<T17Button>();
                button2.gameObject.name = "Button2";
                T17Text text2 = button2.transform.Find("Text").GetComponent<T17Text>();
                SetText(text2, button2Title, button2TitleZH);
                foreach (Component component in button2.GetComponents<Component>())
                    if (component.GetType().Name == "SetNavigationForPlatform")
                        Component.DestroyImmediate(component);
                button2.onClick = button2ClickedEvent;
            }

            allMenus.Add(menu);
            return menu;
        }

        public static SelectorOptionPatch AddSelectorOption(
            FrontendOptionsMenu menu, string name,
            string title, string titleZH,
            int numOptions, uint defaultSelection,
            string[] optionString, string[] optionStringZH,
            Action OnLeftPressed, Action OnRightPressed)
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return null;
            FrontendOptionsMenu gameSettingsMenu = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();
            GameObject prefab = gameSettingsMenu.transform.Find("SettingsBody/ContentPC/Viewport/Content/Resolution").gameObject;

            GameObject optionObj = GameObject.Instantiate(prefab);
            optionObj.name = name;
            optionObj.transform.SetParent(menu.transform.Find("SettingsBody/ContentPC/Viewport/Content"), false);
            RectTransform parent = optionObj.transform.Find("Selector") as RectTransform;
            float width = parent.sizeDelta.x;
            parent.offsetMin -= new Vector2(width * 0.4f, 0);
            optionObj.transform.Find("Selector/ArrowLeft").localPosition -= new Vector3(width * 0.2f, 0f, 0f);
            optionObj.transform.Find("Selector/ArrowRight").localPosition += new Vector3(width * 0.2f, 0f, 0f);
            T17Text text = optionObj.transform.Find("Title").GetComponent<T17Text>();
            SetText(text, title, titleZH);

            var option = optionObj.GetComponent<SelectorOption>();
            typeof(BaseUIOption<INameListOption>)
                .GetField("m_Option", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(option, null);
            typeof(BaseUIOption<INameListOption>)
                .GetField("m_OptionType", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(option, (OptionsData.OptionType)(-1));
            GamepadUser user = GameUtils.RequireManager<PlayerManager>().GetUser(EngagementSlot.One);
            if (user != null)
            {
                T17EventSystem eventSystemForGamepadUser = T17EventSystemsManager.Instance.GetEventSystemForGamepadUser(user);
                T17Button button = (T17Button)option.GetType()
                    .GetField("m_ButtonToHaveFocusOnForLeftRight", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(option);
                button.SetEventSystem(eventSystemForGamepadUser);
            }

            T17Button button1 = menu.transform.Find("SettingsBody/Button1")?.gameObject.GetComponent<T17Button>();
            if (button1 != null)
            {
                Navigation navigation1 = button1.navigation;
                navigation1.selectOnUp = option.GetComponent<T17Button>();
                button1.navigation = navigation1;
            }
            T17Button button2 = menu.transform.Find("SettingsBody/Button2")?.gameObject.GetComponent<T17Button>();
            if (button2 != null)
            {
                Navigation navigation2 = button2.navigation;
                navigation2.selectOnUp = option.GetComponent<T17Button>();
                button2.navigation = navigation2;
            }

            ISyncUIWithOption[] m_SyncOptions = (ISyncUIWithOption[])menu.GetType()
                .GetField("m_SyncOptions", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(menu) ?? new ISyncUIWithOption[0];
            menu.GetType()
                .GetField("m_SyncOptions", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(menu, m_SyncOptions.Concat(new ISyncUIWithOption[] { option }).ToArray());
            
            SelectorOptionPatch optionPatch = new SelectorOptionPatch
            {
                selectorOption = option,
                selection = defaultSelection,
                numOptions = numOptions,
                optionString = optionString,
                optionStringZH = optionStringZH,
                OnLeftPressed = OnLeftPressed,
                OnRightPressed = OnRightPressed,
            };
            allSelectors.Add(optionPatch);
            return optionPatch;
        }

        public class SelectorOptionPatch
        {
            public SelectorOption selectorOption;
            public uint selection = 0;
            public int numOptions;
            public string[] optionString;
            public string[] optionStringZH;
            public Action OnLeftPressed;
            public Action OnRightPressed;

            public virtual void LeftPressed()
            {
                if (selection > 0) selection--;
                GameUtils.TriggerAudio(GameOneShotAudioTag.UIHighlight, selectorOption.gameObject.layer);
                OnLeftPressed?.Invoke();
            }

            public virtual void RightPressed()
            {
                if (selection < numOptions - 1) selection++;
                GameUtils.TriggerAudio(GameOneShotAudioTag.UIHighlight, selectorOption.gameObject.layer);
                OnRightPressed?.Invoke();
            }

            public void SetText()
            {
                T17Text m_ValueText = (T17Text)typeof(SelectorOption)
                    .GetField("m_ValueText", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(selectorOption);
                UIUtils.SetText(m_ValueText, optionString[selection], optionStringZH[selection]);
            }
        }

        public static T17Button AddButton(
            FrontendOptionsMenu menu, string name,
            string title, string titleZH,
            Action OnClicked)
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return null;
            FrontendOptionsMenu gameSettingsMenu = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/GameOptions").GetComponent<FrontendOptionsMenu>();
            GameObject prefab = gameSettingsMenu.transform.Find("SettingsBody/ContentPC/Viewport/Content/ScreenAdjuster").gameObject;

            GameObject buttonObj = GameObject.Instantiate(prefab);
            buttonObj.name = name;
            buttonObj.transform.SetParent(menu.transform.Find("SettingsBody/ContentPC/Viewport/Content"), false);
            T17Text text = buttonObj.transform.Find("Title").GetComponent<T17Text>();
            SetText(text, title, titleZH);
            
            T17Button button = buttonObj.GetComponent<T17Button>();
            T17Button button1 = menu.transform.Find("SettingsBody/Button1")?.gameObject.GetComponent<T17Button>();
            if (button1 != null)
            {
                Navigation navigation1 = button1.navigation;
                navigation1.selectOnUp = button;
                button1.navigation = navigation1;
            }
            T17Button button2 = menu.transform.Find("SettingsBody/Button2")?.gameObject.GetComponent<T17Button>();
            if (button2 != null)
            {
                Navigation navigation2 = button2.navigation;
                navigation2.selectOnUp = button;
                button2.navigation = navigation2;
            }

            if (OnClicked == null)
            {
                button.interactable = false;
                button.m_bPlaySound = false;
            }
            else
            {
                Button.ButtonClickedEvent buttonClickedEvent = new Button.ButtonClickedEvent();
                buttonClickedEvent.AddListener(delegate ()
                {
                    OnClicked?.Invoke();
                });
                button.onClick = buttonClickedEvent;
            }

            return button;
        }

        public static void ClearAllMenuContent(FrontendOptionsMenu menu)
        {
            Transform content = menu.transform.Find("SettingsBody/ContentPC/Viewport/Content");
            for (int i = content.childCount - 1; i >= 0; i--)
                content.GetChild(i).gameObject.DestroyImmediate();
        }

        //public static void ManualResetGrid(T17NavigableGrid grid)
        //{
        //    if (grid.m_ContentParent != null)
        //    {
        //        T17GridLayoutGroup component = grid.m_ContentParent.GetComponent<T17GridLayoutGroup>();
        //        if (component != null)
        //        {
        //            grid.m_AltLayoutSize.x = component.m_CellCountX;
        //            grid.m_AltLayoutSize.y = component.m_CellCountY;
        //        }
        //    }
        //    grid.m_ContentSelectables.Clear();
        //    for (int i = 0; i < grid.m_ContentParent.transform.childCount; i++)
        //    {
        //        GameObject gameObject = grid.m_ContentParent.transform.GetChild(i).gameObject;
        //        if (gameObject.activeSelf)
        //        {
        //            grid.AddNewObject(gameObject);
        //        }
        //    }
        //    if (grid.m_bAltElementLayout)
        //    {
        //        T17GridLayoutGroup component2 = grid.m_ContentParent.GetComponent<T17GridLayoutGroup>();
        //        if (component2 != null)
        //        {
        //            component2.ForceRefresh();
        //        }
        //    }
        //}

        public static void SetText(T17Text text, string content, string contentZH)
        {
            text.SetNonLocalizedText(GetLocalizedText(content, contentZH));
        }

        public static string GetLocalizedText(string content, string contentZH)
        {
            return Localization.GetLanguage() == SupportedLanguages.Chinese ? contentZH : content;
        }
    }
}
