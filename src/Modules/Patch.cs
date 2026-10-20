using BitStream;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Remoting.Messaging;
using System.Text;
using Team17.Online.Multiplayer.Messaging;

namespace OC2DIYLevel.Modules
{
    public static class Patch
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(EntityEventMessage), "Deserialise")]
        private static bool EntityEventMessage_Deserialise_Patch(EntityEventMessage __instance, 
            BitStreamReader reader, ref bool __result)
        {
            if (!__instance.m_Header.Deserialise(reader))
            {
                __result = false;
                return false;
            }
            __instance.m_ComponentId = reader.ReadByte(4);
            EntitySerialisationEntry entry = EntitySerialisationRegistry.GetEntry(__instance.m_Header.m_uEntityID);
            if (entry != null)
            {
                ClientSynchroniser clientSynchroniser = entry.m_ClientSynchronisedComponents._items[__instance.m_ComponentId];
                if (clientSynchroniser is IModEntityClient modEntity)
                {
                    __instance.m_Payload = modEntity.GetSerialisable();
                    if (__instance.m_Payload != null)
                    {
                        __result = __instance.m_Payload.Deserialise(reader);
                        return false;
                    }
                    else
                    {
                        __result = false;
                        return false;
                    }
                }
                __result = SerialisationRegistry<EntityType>.Deserialise(out __instance.m_Payload, clientSynchroniser.GetEntityType(), reader);
                return false;
            }
            __result = false;
            return false;
        }
    }

    public static class MultiplayerControllerPatch
    {
        public static void Patch(Harmony harmony)
        {
            Type iteratorType = AccessTools.Inner(
                typeof(MultiplayerController),
                "<AsyncScanEntities>c__Iterator0");
            MethodInfo target = AccessTools.Method(iteratorType, "MoveNext");
            MethodInfo transpiler = AccessTools.Method(typeof(MultiplayerControllerPatch), nameof(Transpiler));
            harmony.Patch(target, transpiler: new HarmonyMethod(transpiler));
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions,
            MethodBase original)
        {
            var codes = new List<CodeInstruction>(instructions);

            FieldInfo ownerField = AccessTools.Field(original.DeclaringType, "$this");
            FieldInfo serialiserField = AccessTools.Field(typeof(MultiplayerController), "m_EntitySerialiser");
            MethodInfo applyMethod = AccessTools.Method(
                typeof(ModuleManager), "Apply", 
                new[] { typeof(EntitySerialisationRegistry) });

            const int index = 2860;
            codes.InsertRange(index + 1, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, ownerField),
                new CodeInstruction(OpCodes.Ldfld, serialiserField),
                new CodeInstruction(OpCodes.Call, applyMethod)
            });

            return codes;
        }
    }
}
