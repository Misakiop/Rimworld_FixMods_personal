using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    public static class MechMasturbationGuard
    {
        public static void Install()
        {
            try
            {
                MethodInfo m = AccessTools.Method("ElToro_MAddon.ThinkNode_Chance_MAddonMCP:MtbHours", new Type[] { typeof(Pawn) });
                if (m == null) { Log.Message("[RW_Fixes] Mech masturbation guard: ElToro MAddon not loaded"); return; }
                Harmony h = new Harmony("atian.rwfixes.mechmast");
                h.Patch(m, prefix: new HarmonyMethod(typeof(MechMasturbationGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] Mech masturbation guard installed (toggle in mod settings)");
            }
            catch (Exception e) { Log.Warning("[RW_Fixes] MechMasturbationGuard failed: " + e.Message); }
        }

        public static bool Prefix(ref float __result)
        {
            try
            {
                RwFixesSettings s = RwFixes_Mod.SettingsRef;
                if (s != null && s.disableMechMasturbation) { __result = 1000000f; return false; }
            }
            catch (Exception) { }
            return true;
        }
    }
}
