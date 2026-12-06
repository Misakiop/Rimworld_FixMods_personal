using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RwFixes
{
    // Guards against NullReferenceExceptions when a pawn without a map ticks job AI.
    // Seen with SRM mercenaries held in a container while the colony is being set up:
    // JobGiver_RescueNearby / JobGiver_Haul / JobDriver_Wait.CheckForAutoAttack all
    // assume pawn.Map != null and throw, which then triggers the "error recover job"
    // loop (81 errors in 3 seconds). Skipping those calls for mapless pawns is safe:
    // a pawn with no map cannot path, haul, rescue or auto-attack anyway.
    public static class JobGuards
    {
        private static bool installed;

        public static void Install()
        {
            if (installed)
            {
                return;
            }
            installed = true;
            Harmony h = new Harmony("atian.rwfixes.jobguards");
            TryPatch(h, typeof(JobDriver_Wait), "CheckForAutoAttack", "NoMapWaitPrefix");
            TryPatch(h, typeof(JobGiver_RescueNearby), "TryGiveJob", "NoMapGiveJobPrefix");
            TryPatch(h, typeof(JobGiver_Haul), "TryGiveJob", "NoMapGiveJobPrefix");
            TryPatch(h, typeof(GenClosest), "ClosestThingReachable", "NoMapClosestPrefix");
            Log.Message("[RW_Fixes] job guards installed (mapless pawn AI skipped)");
        }

        private static void TryPatch(Harmony h, System.Type type, string method, string prefixName)
        {
            System.Reflection.MethodInfo target = AccessTools.Method(type, method);
            if (target == null)
            {
                Log.Message("[RW_Fixes] job guard target not found: " + type.Name + "." + method);
                return;
            }
            h.Patch(target, prefix: new HarmonyMethod(typeof(JobGuards).GetMethod(prefixName)));
        }

        public static bool NoMapWaitPrefix(JobDriver_Wait __instance)
        {
            return __instance.pawn != null && __instance.pawn.Map != null;
        }

        public static bool NoMapGiveJobPrefix(Pawn pawn, ref Job __result)
        {
            if (pawn == null || pawn.Map == null)
            {
                __result = null;
                return false;
            }
            return true;
        }

        public static bool NoMapClosestPrefix(Map map, ref Thing __result)
        {
            if (map == null)
            {
                __result = null;
                return false;
            }
            return true;
        }
    }
}
