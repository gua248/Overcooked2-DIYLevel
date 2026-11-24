using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Team17.Online;
using UnityEngine;
using UnityEngine.UI;


namespace OC2DIYLevel.CustomArcade
{
    public static class CustomArcadeEntryUI
    {
        public static FrontendOptionsMenu customArcadeSettingsMenu = null;
        public static FrontendOptionsMenu customArcadeLobbyListMenu = null;

        public static Dictionary<CustomArcadeConfig.ConfigKey, UIUtils.SelectorOptionPatch> selectorOptions = new Dictionary<CustomArcadeConfig.ConfigKey, UIUtils.SelectorOptionPatch>();

        private static readonly string[] refreshingIconPath = new string[]
        {
            "bundle47",
            "Assets/prefabs/overcooked_legacy/gui/UIPlayer.prefab",
            "UIElements/LoadingIconParent",
        };

        private static void AddCustomArcadeSettingsUI()
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return;
            customArcadeSettingsMenu = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/CustomArcadeOptions")?.GetComponent<FrontendOptionsMenu>();
            if (customArcadeSettingsMenu != null) return;

            Button.ButtonClickedEvent button1ClickedEvent = new Button.ButtonClickedEvent();
            button1ClickedEvent.AddListener(OnHostClicked);
            Button.ButtonClickedEvent button2ClickedEvent = new Button.ButtonClickedEvent();
            button2ClickedEvent.AddListener(OnSearchClicked);

            customArcadeSettingsMenu = UIUtils.CreateMenu(
                "CustomArcadeOptions", "CUSTOM ARCADE SETTINGS", "自定义街机设定",
                "HOST", "建立大厅", button1ClickedEvent,
                "SEARCH", "搜索大厅", button2ClickedEvent);
            if (customArcadeSettingsMenu == null) return;

            selectorOptions.Clear();
            selectorOptions[CustomArcadeConfig.ConfigKey.CustomArcadeTier] = UIUtils.AddSelectorOption(
                customArcadeSettingsMenu, "KitchenStyleOption",
                "Kitchen Style", "游戏倾向", 
                5, CustomArcadeConfig.myConfig.GetConfigSelection(CustomArcadeConfig.ConfigKey.CustomArcadeTier),
                CustomArcadeConfig.tierNames, CustomArcadeConfig.tierNamesZH,
                SetAllConfigFromSelection, SetAllConfigFromSelection);
            selectorOptions[CustomArcadeConfig.ConfigKey.CustomArcadeLevelSet] = UIUtils.AddSelectorOption(
                customArcadeSettingsMenu, "LevelSetOption",
                "Level Set", "主题", 
                DIYLevelAssetBundleManager.levelSetInfos.Count + 2, CustomArcadeConfig.myConfig.GetConfigSelection(CustomArcadeConfig.ConfigKey.CustomArcadeLevelSet),
                new[] { "Any", "Classic" }.Concat(DIYLevelAssetBundleManager.levelSetInfos.Select(x => x.Value.levelSetName)).ToArray(),
                new[] { "任意", "经典" }.Concat(DIYLevelAssetBundleManager.levelSetInfos.Select(x => x.Value.levelSetNameZH)).ToArray(),
                SetAllConfigFromSelection, SetAllConfigFromSelection);
            selectorOptions[CustomArcadeConfig.ConfigKey.CustomArcadeMemberLimit] = UIUtils.AddSelectorOption(
                customArcadeSettingsMenu, "MaxPlayersOption",
                "Max Players", "最大人数", 
                3, CustomArcadeConfig.myConfig.GetConfigSelection(CustomArcadeConfig.ConfigKey.CustomArcadeMemberLimit),
                new string[] { "2", "3", "4" },
                new string[] { "2", "3", "4" },
                SetAllConfigFromSelection, SetAllConfigFromSelection);
        }

        private static void AddCustomArcadeLobbyListUI()
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return;
            customArcadeLobbyListMenu = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/CustomArcadeLobbyList")?.GetComponent<FrontendOptionsMenu>();
            if (customArcadeLobbyListMenu != null) return;

            Button.ButtonClickedEvent button1ClickedEvent = new Button.ButtonClickedEvent();
            button1ClickedEvent.AddListener(OnReturnClicked);
            Button.ButtonClickedEvent button2ClickedEvent = new Button.ButtonClickedEvent();
            button2ClickedEvent.AddListener(OnRefreshClicked);
            customArcadeLobbyListMenu = UIUtils.CreateMenu(
                "CustomArcadeLobbyList", "LOBBY LIST", "大厅列表",
                "BACK", "返回", button1ClickedEvent,
                "REFRESH", "刷新", button2ClickedEvent,
                width: 1.3f);
            if (customArcadeLobbyListMenu == null) return;

            AssetBundle bundle = PseudoPrefabManagerBase.GetAssetBundle(refreshingIconPath[0]);
            GameObject parent = bundle.LoadAsset<GameObject>(refreshingIconPath[1]);
            GameObject refreshingIconPrefab = parent.transform.Find(refreshingIconPath[2]).gameObject;
            GameObject refreshingIcon = GameObject.Instantiate(refreshingIconPrefab);
            refreshingIcon.name = "RefreshingIcon";
            refreshingIcon.SetActive(false);
            RectTransform settingsBody = customArcadeLobbyListMenu.transform.Find("SettingsBody") as RectTransform;
            refreshingIcon.transform.SetParent(settingsBody, false);
            refreshingIcon.transform.localPosition = new Vector3(0f, settingsBody.sizeDelta.y * 0.07f, 0f);
            refreshingIcon.transform.localScale = Vector3.one * settingsBody.sizeDelta.y * 0.2f;
        }

        private static void AddCustomArcadeEntryUI()
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return;
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();
            Transform coopTab = root.transform.Find("WorldSpaceCanvas/Safezone_Rootmenu/RootTab/CoopOptions");
            if (coopTab.Find("Custom") != null) return;

            float dh = coopTab.Find("OnlinePublic").GetComponent<RectTransform>().rect.height;
            RectTransform rect = coopTab.GetComponent<RectTransform>();
            float h = rect.rect.height;
            rect.offsetMin += new Vector2(0, -dh);
            float py = rect.pivot.y;
            rect.pivot = new Vector2(rect.pivot.x, (h * py + dh) / (h + dh));
            T17Button customCoopButton = GameObject.Instantiate(coopTab.Find("OnlinePublic").gameObject).GetComponent<T17Button>();
            customCoopButton.gameObject.name = "Custom";
            customCoopButton.transform.SetParent(coopTab, false);
            customCoopButton.transform.SetSiblingIndex(3);
            coopTab.Find("TicketNumber").localPosition += new Vector3(0, -dh, 0);

            T17Button credits = coopTab.Find("OnlinePrivate").GetComponent<T17Button>();
            Navigation navigation1 = credits.navigation;
            navigation1.selectOnDown = customCoopButton;
            credits.navigation = navigation1;
            Navigation navigation2 = customCoopButton.navigation;
            navigation2.selectOnDown = null;
            navigation2.selectOnUp = credits;
            customCoopButton.navigation = navigation2;

            T17Text text = customCoopButton.transform.Find("Text").GetComponent<T17Text>();
            UIUtils.SetText(text, "CUSTOM", "自定义");

            Button.ButtonClickedEvent buttonClickedEvent = new Button.ButtonClickedEvent();
            buttonClickedEvent.AddListener(delegate ()
            {
                GamepadUser user = (GamepadUser)typeof(BaseMenuBehaviour)
                    .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(frontendRootMenu);
                customArcadeSettingsMenu.Show(user, frontendRootMenu, root, false);
            });
            customCoopButton.onClick = buttonClickedEvent;
        }

        private static T17Button AddLobbyInfoUI(CSteamID lobbyID)
        {
            var config = SteamLobbyManager.GetConfigFromSteamLobbyData(lobbyID);
            return AddLobbyInfoUI(config);
        }

        private static T17Button AddLobbyInfoUI(CustomArcadeConfig config)
        {
            string levelSetUID = config.levelSetUID;
            string levelSetName;
            if (levelSetUID == "classic")
                levelSetName = UIUtils.GetLocalizedText("Classic", "经典");
            else
            {
                int index = DIYLevelAssetBundleManager.levelSetInfos.FindIndex(x => x.Value.uid == levelSetUID);
                if (index >= 0)
                    levelSetName = UIUtils.GetLocalizedText(DIYLevelAssetBundleManager.levelSetInfos[index].Value.levelSetName, DIYLevelAssetBundleManager.levelSetInfos[index].Value.levelSetNameZH);
                else
                    levelSetName = "???";
            }
            int i = (int)config.tier;
            string tierName = UIUtils.GetLocalizedText(CustomArcadeConfig.tierNames[i], CustomArcadeConfig.tierNamesZH[i]);
            Action action = null;
            if (config.lobbyID != CSteamID.Nil)
            {
                action = () => OnJoinClicked(config);
            }
            return AddLobbyInfoUI(config.hostName, levelSetName, tierName, $"{config.memberCount}/{config.memberLimit}", action);
        }

        private static T17Button AddLobbyInfoUI(string hostName, string levelSetName, string tier, string member, Action OnClicked = null)
        {
            var button = UIUtils.AddButton(customArcadeLobbyListMenu, "LobbyInfo", null, null, OnClicked);
            float[] widthRatios = new float[] { 0.04f, 0.3f, 0.04f, 0.3f, 0.04f, 0.1f, 0.04f, 0.1f, 0.04f };
            string[] names = new string[]
            {
                "Sep0",
                "HostName",
                "Sep1",
                "LevelSetName",
                "Sep2",
                "Tier",
                "Sep3",
                "Member",
                "Sep4",
            };
            string[] contents = new string[]
            {
                "|", hostName, "|", levelSetName, "|", tier, "|", member, "|",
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
                text.alignment = TextAnchor.MiddleCenter;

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

        private static void SetAllConfigFromSelection()
        {
            foreach (var kv in selectorOptions)
                CustomArcadeConfig.myConfig.SetConfigFromSelection(kv.Key, kv.Value.selection);
        }

        private static void OnHostClicked()
        {
            SteamLobbyGUI.AddLog("Host Clicked");

            if (selectorOptions[CustomArcadeConfig.ConfigKey.CustomArcadeLevelSet].selection == 0)
            {
                T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
                string message = UIUtils.GetLocalizedText("Please Choose a Level Set", "请选择主题");
                if (dialog != null)
                {
                    dialog.Initialize("Text.Warning", $"\"{message}\"", "Text.Button.Continue",
                        string.Empty, string.Empty, T17DialogBox.Symbols.Warning, true, true, false);
                    dialog.Show();
                }
                return;
            }

            SteamLobbyGUI.AddLog($"<color=#4CAF50>建立房间</color>");
            SteamLobbyManager.HostLobby();
        }

        private static void OnJoinClicked(CustomArcadeConfig lobbyConfig)
        {
            if (ServerUserSystem.m_Users.Count > 1)
            {
                T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
                string message = UIUtils.GetLocalizedText("Please Remove Other Players", "请移除其他玩家");
                if (dialog != null)
                {
                    dialog.Initialize("Text.Warning", $"\"{message}\"", "Text.Button.Continue",
                        string.Empty, string.Empty, T17DialogBox.Symbols.Warning, true, true, false);
                    dialog.Show();
                }
                return;
            }
            SteamLobbyManager.JoinLobby(lobbyConfig);
        }

        private static void OnSearchClicked()
        {
            SteamLobbyGUI.AddLog("Search Clicked");

            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();
            GamepadUser user = (GamepadUser)typeof(BaseMenuBehaviour)
                .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(frontendRootMenu);
            customArcadeLobbyListMenu.Show(user, customArcadeSettingsMenu, root, false);

            OnRefreshClicked();
        }

        private static void OnRefreshClicked()
        {
            SteamLobbyGUI.AddLog("Refresh Clicked");
            var view = customArcadeLobbyListMenu.transform.Find("SettingsBody/ContentPC").GetComponent<T17ScrollView>();
            view.ClearContents();
            view.Hide();

            customArcadeLobbyListMenu.transform.Find("SettingsBody/RefreshingIcon").gameObject.SetActive(true);
            SteamLobbyManager.RefreshLobbies();
        }

        private static void OnLobbyListRefreshed(List<CSteamID> lobbyIDs)
        {
            SteamLobbyGUI.AddLog("OnLobbyListRefreshed");
            if (customArcadeLobbyListMenu == null || !customArcadeLobbyListMenu.isActiveAndEnabled)
                return;

            T17Button titleButton = AddLobbyInfoUI("主机", "主题", "倾向", "成员");
            titleButton.interactable = false;
            titleButton.m_bPlaySound = false;

            foreach (CSteamID lobbyID in lobbyIDs)
            {
                AddLobbyInfoUI(lobbyID);
            }

            var refreshingIcon = customArcadeLobbyListMenu.transform.Find("SettingsBody/RefreshingIcon").gameObject;
            refreshingIcon.SetActive(false);

            var view = customArcadeLobbyListMenu.transform.Find("SettingsBody/ContentPC").GetComponent<T17ScrollView>();
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            FrontendRootMenu frontendRootMenu = root.GetComponent<FrontendRootMenu>();
            GamepadUser user = (GamepadUser)typeof(BaseMenuBehaviour)
                .GetField("m_CurrentGamepadUser", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(frontendRootMenu);
            view.Show(user, customArcadeLobbyListMenu, root, false);

            bool isEmpty = lobbyIDs.Count == 0;
            if (!isEmpty)
            {
                Selectable down = titleButton.navigation.selectOnDown;
                if (down != null)
                {
                    Navigation navigation = down.navigation;
                    navigation.selectOnUp = titleButton.navigation.selectOnUp;
                    down.navigation = navigation;
                }
            }
            else
            {
                T17Button button1 = customArcadeLobbyListMenu.transform.Find("SettingsBody/Button1")?.gameObject.GetComponent<T17Button>();
                if (button1 != null)
                {
                    Navigation navigation1 = button1.navigation;
                    navigation1.selectOnUp = titleButton.navigation.selectOnUp;
                    button1.navigation = navigation1;
                }
                T17Button button2 = customArcadeLobbyListMenu.transform.Find("SettingsBody/Button2")?.gameObject.GetComponent<T17Button>();
                if (button2 != null)
                {
                    Navigation navigation2 = button2.navigation;
                    navigation2.selectOnUp = titleButton.navigation.selectOnUp;
                    button2.navigation = navigation2;
                }
            }
        }

        private static void OnReturnClicked()
        {
            SteamLobbyGUI.AddLog("Return Clicked");
            customArcadeLobbyListMenu.OnCancelClicked();
        }

        public static void AddUI()
        {
            AddCustomArcadeEntryUI();
            AddCustomArcadeSettingsUI();
            AddCustomArcadeLobbyListUI();
        }

        public static void Init()
        {
            SteamLobbyManager.OnLobbyListRefreshed -= OnLobbyListRefreshed;
            SteamLobbyManager.OnLobbyListRefreshed += OnLobbyListRefreshed;
        }
    }
}
