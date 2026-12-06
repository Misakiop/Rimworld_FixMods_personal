using RimWorld;
using Verse;

namespace MiliraImperiumCE;

internal static class ApparelArmorBalanceUtility
{
    internal static void AdjustArmorStat(ref float value, StatDef? stat, string? thingDefName)
    {
        if (stat == null || thingDefName == null)
        {
            return;
        }

        var settings = MiliraImperiumCEMod.Settings;
        if (settings == null)
        {
            return;
        }

        if (stat == StatDefOf.ArmorRating_Sharp)
        {
            if (ImperiumApparelDefs.IsPatchedApparel(thingDefName))
            {
                value *= settings.apparelSharpMultiplier;
            }

            if (thingDefName == ImperiumApparelDefs.NeutroniumDefName)
            {
                value *= settings.neutroniumSharpMultiplier;
            }
        }
        else if (stat == StatDefOf.ArmorRating_Blunt)
        {
            if (ImperiumApparelDefs.IsPatchedApparel(thingDefName))
            {
                value *= settings.apparelBluntMultiplier;
            }

            if (thingDefName == ImperiumApparelDefs.NeutroniumDefName)
            {
                value *= settings.neutroniumBluntMultiplier;
            }
        }
    }
}
