using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BitStream;
using HarmonyLib;
using Team17.Online;
using Team17.Online.Multiplayer;
using Team17.Online.Multiplayer.Connection;
using Team17.Online.Multiplayer.Messaging;

namespace OC2DIYLevel.Networking
{
    [HarmonyPatch]
    public static class DIYLevelCommunicationPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Server), "OnlineMultiplayerSessionJoinDecisionCallback")]
        private static bool Server_OnlineMultiplayerSessionJoinDecisionCallback_Patch(
            ref byte[] replyData, ref int replyDataSize,
            ref OnlineMultiplayerSessionJoinResult __result)
        {
            if (!DIYLevelCommunication.BlockNewClients) return true;

            replyData = null;
            replyDataSize = 0;
            __result = OnlineMultiplayerSessionJoinResult.eClosed;
            return false;
        }

        // NetworkSystemConfigurator.Client 是静态方法，连接字段在它的 client 参数上。
        private static readonly FieldInfo ServerConnection =
            AccessTools.Field(typeof(Client), "m_ServerConnection");

        [HarmonyPostfix]
        [HarmonyPatch(typeof(NetworkSystemConfigurator), "Client")]
        private static void NetworkSystemConfigurator_Client_Patch(Client client)
        {
            DIYLevelCommunication.JoinedServer(client,
                (NetworkConnection)ServerConnection.GetValue(client));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Server), "OnlineMultiplayerSessionUserJoinedCallback")]
        private static void Server_OnlineMultiplayerSessionUserJoinedCallback_Patch(
            IOnlineMultiplayerSessionUserId primaryRemoteSessionUserId,
            Dictionary<IOnlineMultiplayerSessionUserId, NetworkConnection> ___m_RemoteClientConnections)
        {
            NetworkConnection connection;
            if (primaryRemoteSessionUserId != null &&
                ___m_RemoteClientConnections.TryGetValue(primaryRemoteSessionUserId, out connection))
                DIYLevelCommunication.ClientJoined(primaryRemoteSessionUserId, connection);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(NetworkMessageTracker), "TrackSentGlobalEvent")]
        private static bool NetworkMessageTracker_TrackSentGlobalEvent_Patch(MessageType type)
        {
            return type != DIYLevelMessage.GameMessageType;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(NetworkMessageTracker), "TrackReceivedGlobalEvent")]
        private static bool NetworkMessageTracker_TrackReceivedGlobalEvent_Patch(MessageType type)
        {
            return type != DIYLevelMessage.GameMessageType;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(PeerBase), "HandleReceivedGameMessage")]
        private static IEnumerable<CodeInstruction> PeerBase_HandleReceivedGameMessage_Patch(
            IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var codes = new List<CodeInstruction>(instructions);
            MethodInfo read = AccessTools.Method(typeof(Message), "Deserialise",
                new[] { typeof(BitStreamReader) });
            int call = codes.FindIndex(c => (c.opcode == OpCodes.Callvirt || c.opcode == OpCodes.Call)
                && read != null && read.Equals(c.operand));

            if (call < 0 || call + 2 >= codes.Count ||
                (codes[call + 1].opcode != OpCodes.Brfalse && codes[call + 1].opcode != OpCodes.Brfalse_S))
                throw new InvalidOperationException("找不到 Message.Deserialise 后的 brfalse。");

            // 反转原分支。原版消息成功时直接进入原有统计和 Mailbox，完全不调用模组方法。
            CodeInstruction branch = codes[call + 1];
            Label failed = (Label)branch.operand;
            Label success = generator.DefineLabel();
            codes[call + 2].labels.Add(success);
            branch.opcode = OpCodes.Brtrue;
            branch.operand = success;

            // 原版已经读完 Type，未知类型的 Payload 尚未读取。
            // 处理前按 Type 分流，回复时 SendMessageToClient 会复用 m_CurrentMessage。
            codes.InsertRange(call + 2, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(PeerBase), "m_CurrentMessage")),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Message), "Type")),
                new CodeInstruction(OpCodes.Ldc_I4, (int)DIYLevelMessage.GameMessageType),
                new CodeInstruction(OpCodes.Bne_Un, failed),
                new CodeInstruction(OpCodes.Ldarg_0), // PeerBase
                new CodeInstruction(OpCodes.Ldarg_1), // reader
                new CodeInstruction(OpCodes.Ldarg_2), // connection
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DIYLevelCommunication), "Receive")),
                new CodeInstruction(OpCodes.Br, failed)
            });
            return codes;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Server), "RemoveConnection")]
        private static void Server_RemoveConnection_Patch(
            IOnlineMultiplayerSessionUserId sessionUserId, NetworkConnection connection)
        {
            DIYLevelCommunication.ClientLeft(sessionUserId, connection);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Server), "Reset")]
        private static void Server_Reset_Patch()
        {
            DIYLevelCommunication.ResetServer();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Client), "Reset")]
        private static void Client_Reset_Patch()
        {
            DIYLevelCommunication.ResetClient();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Client), "HandleConnectionLost")]
        private static void Client_HandleConnectionLost_Patch(NetworkConnection connection)
        {
            DIYLevelCommunication.ResetClient(connection);
        }
    }
}
