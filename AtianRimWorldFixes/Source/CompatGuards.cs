using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    // Stops CE's melee-DPS stat worker from logging an error for every non-CE weapon
    // (e.g. BDSM_Cane) that some UI asks about. Returning 0 silently matches CE's own
    // fallback value; the only difference is the removed Log.Error line.
    public static class CeMeleeStatGuard
    {
        public static void Install()
        {
            try
            {
                MethodInfo m = AccessTools.Method("CombatExtended.StatWorker_MeleeDamageAverage:GetValueUnfinalized",
                    new Type[] { typeof(StatRequest), typeof(bool) });
                if (m == null) { Log.Message("[RW_Fixes] CE melee stat guard: CE not loaded"); return; }
                Harmony h = new Harmony("atian.rwfixes.cemeleestat");
                h.Patch(m, prefix: new HarmonyMethod(typeof(CeMeleeStatGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] CE melee stat guard installed (non-CE weapons return 0 without error spam)");
            }
            catch (Exception e) { Log.Warning("[RW_Fixes] CeMeleeStatGuard failed: " + e.Message); }
        }

        public static bool Prefix(StatRequest req, ref float __result)
        {
            try
            {
                ThingDef td = req.Def as ThingDef;
                if (td == null || td.tools == null || td.tools.Count == 0) return true;
                for (int i = 0; i < td.tools.Count; i++)
                {
                    Tool t = td.tools[i];
                    if (t != null && t.GetType().Name != "ToolCE")
                    {
                        __result = 0f;
                        return false;
                    }
                }
            }
            catch (Exception) { }
            return true;
        }
    }

    // RimIris' ScenarioSignals.Refresh() asks Map.Biome -> Map.TileInfo, which indexes
    // WorldGrid by tile id. With a map whose tile id is not on the surface grid it throws
    // ArgumentOutOfRange and logs an error once. Skip the refresh in that state.
    public static class RimIrisGuard
    {
        private static bool logged;

        public static void Install()
        {
            try
            {
                MethodInfo m = AccessTools.Method("RimIris.Scenarios.ScenarioSignals:Refresh", new Type[0]);
                if (m == null) { Log.Message("[RW_Fixes] RimIris guard: mod not loaded"); return; }
                Harmony h = new Harmony("atian.rwfixes.rimiris");
                h.Patch(m, prefix: new HarmonyMethod(typeof(RimIrisGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] RimIris scenario guard installed (invalid map tile skipped)");
            }
            catch (Exception e) { Log.Warning("[RW_Fixes] RimIrisGuard failed: " + e.Message); }
        }

        public static bool Prefix()
        {
            try
            {
                Map map = Find.CurrentMap;
                if (map == null || Find.World == null || Find.WorldGrid == null) return true;
                int id = map.Tile.tileId;
                if (id < 0 || id >= Find.WorldGrid.TilesCount)
                {
                    if (!logged)
                    {
                        logged = true;
                        Log.Message("[RW_Fixes] RimIris guard: map tile " + id + " is outside WorldGrid (" + Find.WorldGrid.TilesCount + "), refresh skipped");
                    }
                    return false;
                }
            }
            catch (Exception) { }
            return true;
        }
    }
}
