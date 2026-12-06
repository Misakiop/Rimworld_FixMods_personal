using RimWorld;
using Verse;

namespace MiliraImperiumCE;

internal static class MiliraFlightCEUtility
{
    private const string MiliraBodyDefName = "Milira_Body";
    private const string FlightControlCompName = "CompFlightControl";

    private static readonly HediffDef? InFlightHediff = DefDatabase<HediffDef>.GetNamedSilentFail("Milira_InFlight");

    /// <summary>
    /// Milira wing flight (CompFlightControl / Milira_InFlight), not ability jump flyers.
    /// CE ballistic collision and draw height should stay at grounded humanoid level.
    /// </summary>
    public static bool ShouldFlattenMiliraWingFlight(Pawn? pawn)
    {
        if (pawn == null || !pawn.Flying)
        {
            return false;
        }

        if (pawn.RaceProps?.body?.defName != MiliraBodyDefName)
        {
            return false;
        }

        if (InFlightHediff != null && pawn.health?.hediffSet?.HasHediff(InFlightHediff) == true)
        {
            return true;
        }

        return HasFlightControlComp(pawn);
    }

    private static bool HasFlightControlComp(Pawn pawn)
    {
        foreach (var comp in pawn.AllComps)
        {
            if (comp.GetType().Name == FlightControlCompName)
            {
                return true;
            }
        }

        return false;
    }
}
