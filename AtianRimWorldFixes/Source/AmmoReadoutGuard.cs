using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    // UFAmmoCaliberReadoutPatch (联合重工 CE Patch) prefixes CE's ammo-caliber stat
    // explanation and calls ThingMaker.MakeThing to inspect a projectile. When the
    // caller is "What's That Mod" generating def descriptions at startup
    // (Root_Entry, ProgramState.Entry) that MakeThing runs before any map/world
    // exists, so Verse.ThingIDMaker.GiveIDTo throws NRE and the description fails.
    // Skipping the custom readout outside gameplay restores CE's stock explanation
    // and removes 25 startup errors; in-game behaviour is unchanged.
    public static class AmmoReadoutGuard
    {
        public static void Install()
        {
            try
            {
                Type patchType = AccessTools.TypeByName("UFCE.Fixes.UFAmmoCaliberReadoutPatch");
                if (patchType == null)
                {
                    Log.Message("[RW_Fixes] UFCE ammo caliber patch type not found, skip guard");
                    return;
                }
                System.Reflection.MethodInfo target = AccessTools.Method(patchType, "Prefix");
                if (target == null)
                {
                    Log.Message("[RW_Fixes] UFCE ammo caliber prefix not found, skip guard");
                    return;
                }
                Harmony harmony = new Harmony("atian.rwfixes.ammoreadout");
                harmony.Patch(target, prefix: new HarmonyMethod(typeof(AmmoReadoutGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] UFCE ammo caliber readout guarded (skipped before gameplay)");
            }
            catch (Exception e)
            {
                Log.Error("[RW_Fixes] ammo readout guard init failed: " + e);
            }
        }

        public static bool Prefix()
        {
            return Current.ProgramState != ProgramState.Entry;
        }
    }
}
