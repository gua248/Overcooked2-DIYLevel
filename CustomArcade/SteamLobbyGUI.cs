using Steamworks;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;


namespace OC2DIYLevel.CustomArcade
{
    public static class SteamLobbyGUI
    {
        private static bool showUI = false;
        private static Rect windowRect = new Rect(100, 100, 600, 800);
        private static Vector2 scrollPosition;
        private static Vector2 logScrollPosition;

        private static List<CSteamID> lobbyList = new List<CSteamID>();
        private static List<string> statusLogs = new List<string>(); // 存储UI日志
        private static Callback<LobbyMatchList_t> m_LobbyMatchList;

        public static void Start()
        {
            m_LobbyMatchList = Callback<LobbyMatchList_t>.Create(OnLobbyMatchList);
            AddLog("按 F1 打开/关闭房间列表");
        }

        public static void Update()
        {
            //if (Input.GetKeyDown(KeyCode.F1))
            //{
            //    showUI = !showUI;
            //    if (showUI) RefreshLobbies();
            //}
        }

        public static void OnGUI()
        {
            if (!showUI) return;
            windowRect = GUILayout.Window(0, windowRect, DrawLobbyWindow, "Steam Lobby 搜索器");
        }

        static void DrawLobbyWindow(int windowID)
        {
            GUILayout.BeginVertical();

            // 1. 刷新操作区
            if (GUILayout.Button("刷新房间列表 (Refresh)", GUILayout.Height(40)))
            {
                RefreshLobbies();
            }

            GUILayout.Space(10);

            // 2. 房间列表区
            GUILayout.Label("--- 房间列表 ---");
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, "box", GUILayout.Height(400));
            if (lobbyList.Count == 0)
            {
                GUILayout.Label("暂无房间...");
            }
            else
            {
                foreach (CSteamID lobbyID in lobbyList)
                {
                    //CSteamID ownerID = SteamMatchmaking.GetLobbyOwner(lobbyID);
                    //string ownerName = SteamFriends.GetFriendPersonaName(ownerID);
                    //if (string.IsNullOrEmpty(ownerName) || ownerName == "[unknown]")
                    //{
                    //    ownerName = "加载中..."; // 或者显示房主ID：ownerID.ToString()
                    //}
                    //
                    string gameMode = SteamMatchmaking.GetLobbyData(lobbyID, "eGameMode");
                    if (gameMode != string.Empty)
                        gameMode = ((GameMode)int.Parse(gameMode)).ToString();
                    string version = SteamMatchmaking.GetLobbyData(lobbyID, "eVersion");
                    //string lobbyName = SteamMatchmaking.GetLobbyData(lobbyID, "name");
                    //if (string.IsNullOrEmpty(lobbyName)) lobbyName = "未知房间";

                    int members = SteamMatchmaking.GetNumLobbyMembers(lobbyID);
                    int max = SteamMatchmaking.GetLobbyMemberLimit(lobbyID);

                    string customVersion = SteamMatchmaking.GetLobbyData(lobbyID, "CustomArcadeVersion");

                    GUILayout.BeginHorizontal("box"); // 使用 box 样式稍微区分每一行
                    // 左侧显示房间详细信息
                    GUILayout.Label($"custom: {customVersion} | ver: {version} | mode: {gameMode} | 成员: {members}/{max} | ID: {lobbyID}");
                    GUILayout.FlexibleSpace(); // 自动撑开中间空白，让按钮靠右对齐
                    // 右侧加入按钮
                    if (GUILayout.Button("加入", GUILayout.Width(80)))
                    {
                        JoinLobby(lobbyID, (GameMode)Enum.Parse(typeof(GameMode), gameMode));
                    }
                    GUILayout.EndHorizontal();

                    //int dataCount = SteamMatchmaking.GetLobbyDataCount(lobbyID);
                    //GUILayout.Label($"大厅共有 {dataCount} 条数据：");

                    //// 2. 遍历索引获取每一项
                    //for (int i = 0; i < dataCount; i++)
                    //{
                    //    // 在 Steamworks.NET 中，此函数会通过 out 参数返回键值
                    //    if (SteamMatchmaking.GetLobbyDataByIndex(lobbyID, i, out string key, 256, out string value, 8192))
                    //    {
                    //        GUILayout.Label($"Index {i}: [Key] {key} = [Value] {value}");
                    //    }
                    //}
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(10);

            // 3. 实时 Log 输出区
            GUILayout.Label("--- 状态日志 ---");
            logScrollPosition = GUILayout.BeginScrollView(logScrollPosition, "box", GUILayout.Height(200));
            GUIStyle logStyle = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 12 };
            foreach (string log in statusLogs)
            {
                GUILayout.Label(log, logStyle);
            }
            GUILayout.EndScrollView();

            if (GUILayout.Button("清除日志")) statusLogs.Clear();

            GUILayout.EndVertical();
            GUI.DragWindow(); // 允许拖动窗口
        }

        static private void RefreshLobbies()
        {
            lobbyList.Clear();
            AddLog("正在请求 Steam 列表...");

            // 确保能搜到更多地区的房间（可选）
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.AddRequestLobbyListStringFilter("eVersion", "0", ELobbyComparison.k_ELobbyComparisonEqualToOrGreaterThan);
            SteamMatchmaking.RequestLobbyList();
        }

        static private void OnLobbyMatchList(LobbyMatchList_t pCallback)
        {
            int count = (int)pCallback.m_nLobbiesMatching;
            AddLog($"<color=yellow>搜索完成：</color> 找到 {count} 个匹配房间");

            for (int i = 0; i < count; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                lobbyList.Add(id);
                SteamMatchmaking.RequestLobbyData(id);
            }
        }

        // 自定义日志方法，同时输出到 UI 和 Console
        public static void AddLog(string msg)
        {
            string timestamp = $"[{System.DateTime.Now:HH:mm:ss}] ";
            statusLogs.Add(timestamp + msg);
            Debug.Log(msg);

            // 自动滚动到底部
            logScrollPosition.y = float.MaxValue;
        }

        public static void JoinLobby(CSteamID lobbyID, GameMode gameMode)
        {
            AddLog($"<color=cyan>尝试加入：</color> {lobbyID}");
            if (gameMode == GameMode.Party)
            {
                FrontendCoopTabOptions coopTab = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/WorldSpaceCanvas/Safezone_Rootmenu/RootTab/CoopOptions")?.GetComponent<FrontendCoopTabOptions>();
                if (coopTab != null)
                {
                    SteamLobbyManager.isJoining = true;
                    SteamLobbyManager.lobbyToJoinConfig = SteamLobbyManager.GetConfigFromSteamLobbyData(lobbyID);
                    coopTab.GetType()
                        .GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(coopTab, null);
                    coopTab.OnOnlinePublicClicked();
                }
            }
            else if (gameMode == GameMode.Versus)
            {
                FrontendVersusTabOptions versusTab = GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu/WorldSpaceCanvas/Safezone_Rootmenu/RootTab/VersusOptions")?.GetComponent<FrontendVersusTabOptions>();
                if (versusTab != null)
                {
                    SteamLobbyManager.isJoining = true;
                    SteamLobbyManager.lobbyToJoinConfig = SteamLobbyManager.GetConfigFromSteamLobbyData(lobbyID);
                    versusTab.GetType()
                        .GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(versusTab, null);
                    versusTab.OnOnlinePublicClicked();
                }
            }
        }
    }
}