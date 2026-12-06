using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    // Guards AzWeaponLib's Pawn_AbilityTracker postfix. During pawn generation
    // (Pawn.PostMake -> CompConnaturalAbilities.RestoreAbilities -> GainAbility)
    // the tracker exists but Pawn_AbilityTracker.pawn is still null, so the
    // postfix dereferences null and aborts map generation (GenStep_Animals NRE).
    // The postfix only syncs hediff turret abilities, so skipping it before the
    // pawn is fully built is safe; the sync re-runs on later ability changes.
    public static class AbilityGuard
    {
        public static void Install()
        {
            try
            {
                Type patchType = AccessTools.TypeByName("AzWeaponLib.HediffTurret.Patch_Pawn_AbilityTracker");
                if (patchType == null)
                {
                    Log.Message("[RW_Fixes] AzWeaponLib ability tracker patch type not found, skip guard");
                    return;
                }
                System.Reflection.MethodInfo target = AccessTools.Method(patchType, "Postfix_Notify_TemporaryAbilitiesChanged");
                if (target == null)
                {
                    Log.Message("[RW_Fixes] AzWeaponLib ability tracker postfix not found, skip guard");
                    return;
                }
                Harmony harmony = new Harmony("atian.rwfixes.abilityguard");
                harmony.Patch(target, prefix: new HarmonyMethod(typeof(AbilityGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] AzWeaponLib ability tracker postfix guarded (null pawn skipped)");
            }
            catch (Exception e)
            {
                Log.Error("[RW_Fixes] ability guard init failed: " + e);
            }
        }

        public static bool Prefix(Pawn_AbilityTracker __instance)
        {
            return __instance != null && __instance.pawn != null && __instance.pawn.health != null;
        }
    }
}
