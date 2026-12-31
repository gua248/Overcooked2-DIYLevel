using OC2DIYLevel.Networking;
using System;
using System.Collections.Generic;
using System.Reflection;
using Team17.Online;
using UnityEngine;
using UnityEngine.UI;
using OC2DIYLevel.LevelSetBundles;

namespace OC2DIYLevel
{
    public static class DIYLevelEntryUI
    {
        private static FrontendOptionsMenu levelSetSelectionMenu = null;
        private static FrontendOptionsMenu clientsStatusMenu = null;
        private static DlcSelectButton dlcSelectButton = null;

        private static BaseMenuBehaviour watchedMenu;
        private static FrontendOptionsMenu levelSetStatusMenu;

        public static void AddUI()
        {
            AddDLCMenuUI();
            AddClientsStatusMenuUI();
            AddLevelSetSelectionUI();
            AddLevelSetStatusMenuUI();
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
            clientsStatusMenu = CreateStatusMenu("ClientsStatusMenu", "MOD STATUS", "模组信息", DIYLevelCommunication.RequestHandshake);
        }

        private static void AddLevelSetStatusMenuUI()
        {
            levelSetStatusMenu = CreateStatusMenu("LevelSetStatusMenu", "LEVEL SET STATUS", "关卡集信息", RefreshLevelSetCheck);
        }

        private static T17Button AddLevelSetButton(LevelSetMetadata levelSet)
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

        private static FrontendOptionsMenu CreateStatusMenu(string name, string title, string titleZH, Action refresh)
        {
            GameObject root = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu");
            if (root == null) return null;
            var menu = root.transform.Find("FixedAspectRootCanvas/ScreenSpaceCanvas/" + name)
                ?.GetComponent<FrontendOptionsMenu>();
            if (menu != null) return menu;

            var backButton = new Button.ButtonClickedEvent();
            backButton.AddListener(() => menu.OnCancelClicked());
            var refreshButton = new Button.ButtonClickedEvent();
            refreshButton.AddListener(() => refresh());
            menu = UIUtils.CreateMenu(name, title, titleZH,
                "BACK", "返回", backButton, "REFRESH", "刷新", refreshButton, width: 1.3f);
            if (menu != null) menu.AddRefreshingIcon();
            return menu;
        }

        private static void AddStatusRow(FrontendOptionsMenu menu, string number, string name,
            string status, string version, bool error)
        {
            if (string.IsNullOrEmpty(version)) version = "N/A";
            if (error)
            {
                status = $"<color=#FF3B30>{status}</color>";
                version = $"<color=#FF3B30>{version}</color>";
            }
            string prefix = menu == clientsStatusMenu ? "ClientsStatus_" : "LevelSetStatus_";
            UIUtils.AddButton(menu, prefix + number, null, null,
                new[] { "Sep0", "PlayerNumber", "Sep1", "DisplayName", "Sep2", "Status", "Sep3", "Version", "Sep4" },
                new[] { "|", number, "|", name, "|", status, "|", version, "|" },
                new[] { 0.04f, 0.10f, 0.04f, 0.30f, 0.04f, 0.20f, 0.04f, 0.20f, 0.04f },
                TextAnchor.MiddleCenter, null);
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
            if (levelSetSelectionMenu == null || clientsStatusMenu == null || levelSetStatusMenu == null)
                return;
            if (!clientsStatusMenu.isActiveAndEnabled && !levelSetSelectionMenu.isActiveAndEnabled)
                return;
            var status = DIYLevelCommunication.GetClientsStatus();
            if (levelSetSelectionMenu.isActiveAndEnabled && status != DIYLevelConnectionStatus.Compatible)
            {
                if (levelSetStatusMenu.isActiveAndEnabled)
                    levelSetStatusMenu.OnCancelClicked();
                levelSetSelectionMenu.OnCancelClicked();
                UIUtils.Show(clientsStatusMenu);
                ShowClientsStatusUI();
                return;
            }
            if (clientsStatusMenu.isActiveAndEnabled)
                ShowClientsStatusUI();
            else if (levelSetStatusMenu.isActiveAndEnabled)
                ShowLevelSetStatusUI();
        }

        private static void ShowClientsStatusUI()
        {
            if (clientsStatusMenu == null || !clientsStatusMenu.isActiveAndEnabled) return;
            if (DIYLevelCommunication.GetClientsStatus() == DIYLevelConnectionStatus.Pending)
            {
                clientsStatusMenu.SetRefreshingIconActive(true);
                return;
            }

            clientsStatusMenu.SetRefreshingIconActive(true);
            foreach (var player in DIYLevelCommunication.GetPlayers())
                AddClientStatusRow(player);
            clientsStatusMenu.SetRefreshingIconActive(false);
        }

        private static void OnLevelSetSelected(LevelSetMetadata levelSet)
        {
            if (DIYLevelCommunication.BlockNewClients) return;
            DIYLevelAssetBundleManager.selectedLevelSet = levelSet;
            RunLevelSetCheck();
        }

        private static void RefreshLevelSetCheck()
        {
            if (DIYLevelCommunication.IsCheckingLevelSet) return;
            RunLevelSetCheck();
        }

        private static void RunLevelSetCheck()
        {
            var levelSet = DIYLevelAssetBundleManager.selectedLevelSet;
            if (DIYLevelCommunication.GetClientsStatus() != DIYLevelConnectionStatus.Compatible)
            {
                OnPlayersChange();
                return;
            }

            Guid uid = new Guid(levelSet.uid);
            Guid baseUid = new Guid(levelSet.baseUID);

            if (DIYLevelCommunication.BlockNewClients)
                DIYLevelCommunication.RequestLevelSetCheck(uid, baseUid);
            else
                DIYLevelCommunication.BeginLevelSetCheck(uid, baseUid, OnLevelSetStatusChecked, ClearLevelSetStatusUI);

            // 单人时已同步尝试打开存档菜单。
            if (!DIYLevelCommunication.IsCheckingLevelSet) return;
            ShowLevelSetStatusMenu();
            levelSetStatusMenu.SetRefreshingIconActive(true);
        }

        private static void ShowLevelSetStatusMenu()
        {
            if (!levelSetStatusMenu.isActiveAndEnabled)
                UIUtils.Show(levelSetStatusMenu, levelSetSelectionMenu);

            WatchMenu(levelSetStatusMenu);
            string name = DIYLevelAssetBundleManager.selectedLevelSet.levelSetName;
            string nameZH = DIYLevelAssetBundleManager.selectedLevelSet.levelSetNameZH;
            var header = levelSetStatusMenu.transform.Find("SettingsBody/HeaderBacker/Header").GetComponent<T17Text>();
            UIUtils.SetText(header, $"LEVEL SET STATUS [{name}]", $"关卡集信息 [{nameZH}]");
        }

        private static bool OnLevelSetStatusChecked()
        {
            DIYLevelCommunication.LevelSetCheck check = DIYLevelCommunication.levelSetCheck;
            if (levelSetSelectionMenu == null || !levelSetSelectionMenu.isActiveAndEnabled)
                return false;

            if (!check.AllInstalled)
            {
                ShowLevelSetStatusUI();
                return true;
            }

            // 全部通过。切换到存档菜单时保留禁止加入的状态。
            if (levelSetStatusMenu.isActiveAndEnabled)
            {
                WatchMenu(null);
                levelSetStatusMenu.Hide(true, false);
            }

            ShowSaveDialog();
            return true;
        }

        private static void ShowLevelSetStatusUI()
        {
            DIYLevelCommunication.LevelSetCheck check = DIYLevelCommunication.levelSetCheck;
            if (check == null || check.Waiting) return;

            levelSetStatusMenu.SetRefreshingIconActive(true);
            var remaining = new List<IOnlineMultiplayerSessionUserId>(check.Results.Keys);
            foreach (var player in DIYLevelCommunication.GetPlayers())
            {
                string number = player.PlayerNumber.ToString();
                if (player.IsLocal)
                {
                    AddStatusRow(levelSetStatusMenu, number, player.DisplayName, 
                        UIUtils.GetLocalizedText("Local", "本机"), DIYLevelAssetBundleManager.selectedLevelSet.version, false);
                    continue;
                }

                var id = DIYLevelCommunication.GetPlayerSessionId(player.PlayerNumber);
                DIYLevelSetStatusInfo result;
                if (id == null || !check.Results.TryGetValue(id, out result)) continue;
                remaining.Remove(id);
                AddLevelSetStatusRow(number, player.DisplayName, result);
            }

            // 玩家列表晚于连接信息更新时，仍要显示未通过检查的客机。
            foreach (var id in remaining)
                AddLevelSetStatusRow("—", id.DisplayName, check.Results[id]);

            levelSetStatusMenu.SetRefreshingIconActive(false);
        }

        private static void AddClientStatusRow(DIYLevelPlayerStatusInfo player)
        {
            string status;
            switch (player.Status)
            {
                case DIYLevelConnectionStatus.Local:
                    status = UIUtils.GetLocalizedText("Local", "本机");
                    break;
                case DIYLevelConnectionStatus.Pending:
                    status = UIUtils.GetLocalizedText("Pending", "等待中");
                    break;
                case DIYLevelConnectionStatus.NoMod:
                    status = UIUtils.GetLocalizedText("No mod", "无模组/版本低");
                    break;
                case DIYLevelConnectionStatus.Compatible:
                    status = UIUtils.GetLocalizedText("Compatible", "兼容");
                    break;
                case DIYLevelConnectionStatus.Incompatible:
                    status = UIUtils.GetLocalizedText("Incompatible", "不兼容");
                    break;
                default:
                    status = UIUtils.GetLocalizedText("Unknown", "未知");
                    break;
            }
            AddStatusRow(clientsStatusMenu, player.PlayerNumber.ToString(), player.DisplayName,
                status, player.Version?.ToString(),
                player.Status == DIYLevelConnectionStatus.Incompatible || player.Status == DIYLevelConnectionStatus.NoMod);
        }

        private static void AddLevelSetStatusRow(string number, string name, DIYLevelSetStatusInfo result)
        {
            string status;
            switch (result.Status)
            {
                case DIYLevelSetStatus.Installed:
                    status = UIUtils.GetLocalizedText("Installed", "已安装");
                    break;
                case DIYLevelSetStatus.DifferentUID:
                    status = UIUtils.GetLocalizedText("UID mismatch", "UID 不匹配");
                    break;
                case DIYLevelSetStatus.Timeout:
                    status = UIUtils.GetLocalizedText("Timeout", "超时");
                    break;
                default:
                    status = UIUtils.GetLocalizedText("Missing", "未安装");
                    break;
            }
            AddStatusRow(levelSetStatusMenu, number, name, status, result.Version,
                result.Status != DIYLevelSetStatus.Installed);
        }

        private static void ShowSaveDialog()
        {
            SelectSaveDialog selectSaveDialog = T17FrontendFlow.Instance.gameObject.RequireComponentRecursive<SelectSaveDialog>();
            selectSaveDialog.Mode = SaveDialogMode.LoadGame;
            selectSaveDialog.DLC = DIYLevelAssetBundleManager.diyDLCFrontendData.m_DLCID;
            selectSaveDialog.Show(levelSetSelectionMenu.CurrentGamepadUser, levelSetSelectionMenu, null, false);

            WatchMenu(selectSaveDialog);
        }

        private static void WatchMenu(BaseMenuBehaviour menu)
        {
            if (watchedMenu == menu) return;
            if (watchedMenu != null) watchedMenu.OnHide -= OnWatchedMenuHidden;
            watchedMenu = menu;
            if (menu != null) menu.OnHide += OnWatchedMenuHidden;
        }

        private static void OnWatchedMenuHidden(BaseMenuBehaviour menu)
        {
            if (DIYLevelCommunication.BlockNewClients) DIYLevelCommunication.EndLevelSetCheck();
            else ClearLevelSetStatusUI();
        }

        private static void ClearLevelSetStatusUI()
        {
            WatchMenu(null);
            if (levelSetStatusMenu != null && levelSetStatusMenu.isActiveAndEnabled)
                levelSetStatusMenu.Hide(true, false);
        }
    }
}
