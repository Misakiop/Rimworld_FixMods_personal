using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    // rjw.Modules.Attraction.AttractionUtility.ReservedCount(Pawn) only null-checks the pawn
    // (IL_0001 brtrue) and then immediately reads pawn.Map.reservationManager (IL_0006 callvirt
    // Thing::get_Map / IL_000b ldfld Map::reservationManager). When the pawn is not on a map yet
    // -- still being loaded, held in a container, or spawning -- Map is null and the ldfld throws
    // a NullReferenceException. That surfaces through ElToro_BAddon's postfix on
    // JobDriver_Nuzzle.MakeNewToils during ScribeLoader.FinalizeLoading, the nuzzle job fails,
    // the error-recover job's Wait toil also fails on the mapless pawn, and the game ends with
    // "An error occurred while starting an error recover job ... the pawn is now jobless".
    // A pawn with no map cannot have any reservations, so returning 0 is the correct answer.
    public static class RjwAttractionGuard
    {
        private static bool installed;
        private static int skipped;

        public static void Install()
        {
            if (installed)
            {
                return;
            }
            installed = true;
            try
            {
                Type utility = AccessTools.TypeByName("rjw.Modules.Attraction.AttractionUtility");
                if (utility == null)
                {
                    Log.Message("[RW_Fixes] RJW attraction guard skipped: AttractionUtility not found");
                    return;
                }

                MethodInfo target = AccessTools.Method(utility, "ReservedCount", new Type[] { typeof(Pawn) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] RJW attraction guard skipped: ReservedCount(Pawn) not found");
                    return;
                }

                Harmony harmony = new Harmony("atian.rwfixes.rjwattraction");
                harmony.Patch(target, prefix: new HarmonyMethod(typeof(RjwAttractionGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] RJW attraction guard installed (mapless pawns report no reservations)");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] RJW attraction guard install failed: " + e.Message);
            }
        }

        public static bool Prefix(Pawn pawn, ref int __result)
        {
            try
            {
                if (pawn == null || pawn.Map == null)
                {
                    __result = 0;
                    if (skipped < 5)
                    {
                        skipped++;
                        Log.Message("[RW_Fixes] RJW attraction: reservation count skipped for mapless pawn "
                            + (pawn == null ? "<null>" : pawn.LabelShort));
                    }
                    return false;
                }
            }
            catch (Exception)
            {
                // A pawn we cannot interrogate is treated as mapless: no reservations.
                __result = 0;
                return false;
            }
            return true;
        }
    }
}
