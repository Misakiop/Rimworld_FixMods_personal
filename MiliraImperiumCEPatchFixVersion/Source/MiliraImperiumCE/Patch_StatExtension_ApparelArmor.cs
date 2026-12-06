using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MiliraImperiumCE;

[HarmonyPatch(typeof(StatExtension), nameof(StatExtension.GetStatValue), typeof(Thing), typeof(StatDef), typeof(bool), typeof(int))]
internal static class Patch_StatExtension_GetStatValue_Thing
{
    public static void Postfix(Thing thing, StatDef stat, ref float __result)
    {
        ApparelArmorBalanceUtility.AdjustArmorStat(ref __result, stat, thing?.def?.defName);
    }
}

[HarmonyPatch(typeof(StatExtension), nameof(StatExtension.GetStatValueAbstract), typeof(BuildableDef), typeof(StatDef), typeof(ThingDef))]
internal static class Patch_StatExtension_GetStatValueAbstract
{
    public static void Postfix(BuildableDef def, StatDef stat, ref float __result)
    {
        ApparelArmorBalanceUtility.AdjustArmorStat(ref __result, stat, def?.defName);
    }
}

[HarmonyPatch(typeof(StatExtension), nameof(StatExtension.GetStatValueForPawn), typeof(Thing), typeof(StatDef), typeof(Pawn), typeof(bool))]
internal static class Patch_StatExtension_GetStatValueForPawn
{
    public static void Postfix(Thing thing, StatDef stat, ref float __result)
    {
        ApparelArmorBalanceUtility.AdjustArmorStat(ref __result, stat, thing?.def?.defName);
    }
}
