using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using Verse;

namespace CombatExtended.HarmonyCE;

[HarmonyPatch(typeof(ListerThings), "EverListable")]
internal static class Harmony_ListerThings_AllowSavingGas
{
    internal static void Postfix(ref bool __result, ThingDef def, ListerThingsUse use)
    {
        __result = __result || def.category == ThingCategory.Gas;
        return;
    }
}

[HarmonyPatch(typeof(ListerThings), "RemoveSwap")]
internal static class Harmony_ListerThings_RemoveSwap
{
    public static bool Prepare() => AccessTools.DeclaredMethod(typeof(ListerThings), "RemoveSwap") != null;

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var codes = instructions.ToList();
        var indexOf = AccessTools.Method(typeof(List<Thing>), nameof(List<Thing>.IndexOf), [typeof(Thing)]);
        var matches = codes.Where(code => code.Calls(indexOf)).ToArray();
        if (matches.Length != 1)
        {
            Log.Warning("Combat Extended :: Could not locate the lookup in ListerThings.RemoveSwap.");
            return codes;
        }

        matches[0].opcode = OpCodes.Call;
        matches[0].operand = AccessTools.Method(typeof(Harmony_ListerThings_RemoveSwap), nameof(FindRemovalIndex));
        return codes;
    }

    private static int FindRemovalIndex(List<Thing> list, Thing thing)
    {
        const int tailSize = 64;
        int tailStart = list.Count - tailSize;
        if (thing is not ProjectileCE || tailStart <= 0)
        {
            return list.IndexOf(thing);
        }

        // The lister appends each spawned thing once. Short-lived projectiles are usually
        // still near the end, even when the list contains thousands of other things.
        int index = list.LastIndexOf(thing, list.Count - 1, tailSize);
        return index >= 0 ? index : list.IndexOf(thing, 0, tailStart);
    }
}
