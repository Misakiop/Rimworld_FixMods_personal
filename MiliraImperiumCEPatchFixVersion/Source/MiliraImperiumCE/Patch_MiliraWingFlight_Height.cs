using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MiliraImperiumCE;

/// <summary>
/// Wing flight draw height: Pawn_DrawTracker.FlightYOffset() (private method, not a property).
/// CE collision: Pawn_FlightTracker.PositionOffsetFactor when pawn.Flying is true.
/// </summary>
[HarmonyPatch]
internal static class Patch_Pawn_DrawTracker_FlightYOffset
{
    private static MethodBase? TargetMethod() =>
        AccessTools.Method(typeof(Pawn_DrawTracker), "FlightYOffset");

    public static bool Prepare() => TargetMethod() != null;

    public static void Postfix(Pawn_DrawTracker __instance, ref float __result)
    {
        if (!MiliraFlightCEUtility.ShouldFlattenMiliraWingFlight(__instance.pawn))
        {
            return;
        }

        __result = 0f;
    }
}

[HarmonyPatch]
internal static class Patch_Pawn_FlightTracker_PositionOffsetFactor
{
    private static MethodBase? TargetMethod() =>
        AccessTools.PropertyGetter(typeof(Pawn_FlightTracker), "PositionOffsetFactor");

    public static bool Prepare() => TargetMethod() != null;

    public static void Postfix(Pawn_FlightTracker __instance, ref float __result)
    {
        if (!MiliraFlightCEUtility.ShouldFlattenMiliraWingFlight(__instance.pawn))
        {
            return;
        }

        __result = 0f;
    }
}
