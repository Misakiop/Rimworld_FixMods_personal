using System.Reflection;
using CombatExtended;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MiliraImperiumCE;

/// <summary>
/// Fallback: strip CE's flying height bonus if PositionOffsetFactor is still non-zero.
/// </summary>
[HarmonyPatch]
internal static class Patch_CollisionVertical_MiliraWingFlight
{
    private static MethodBase? TargetMethod() =>
        AccessTools.Method(typeof(CollisionVertical), "CalculateHeightRange");

    public static bool Prepare() => TargetMethod() != null;

    public static void Postfix(Thing thing, ref FloatRange heightRange, ref float shotHeight)
    {
        if (thing is not Pawn pawn || !MiliraFlightCEUtility.ShouldFlattenMiliraWingFlight(pawn))
        {
            return;
        }

        float flightBonus = 0.5f * pawn.flight.PositionOffsetFactor;
        if (flightBonus <= 0f)
        {
            return;
        }

        heightRange = new FloatRange(heightRange.min - flightBonus, heightRange.max - flightBonus);
        float bodyHeight = CE_Utility.GetCollisionBodyFactors(pawn).y;
        shotHeight = heightRange.max - bodyHeight * 0.14999998f;
    }
}
