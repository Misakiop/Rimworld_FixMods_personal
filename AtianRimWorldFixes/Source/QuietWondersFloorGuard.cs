using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 修复 四季小细节 (Quiet Wonders) + 多层楼板 (dd.Logical Floors) + 无尽地平线 (EndlessHorizon)
    /// 三方联动时的数组越界崩溃（QuietWonders.QWPlaces.GroundDrift IndexOutOfRangeException）：
    ///   - dd.Logical Floors 先把 GroundDrift 里的地形/雪深/建筑查询替换成 CellQueries.*；
    ///   - EndlessHorizon 后执行 transpiler，只认识返回 bool(IntVec3, Map) 的包装函数，
    ///     漏掉了返回 float / TerrainDef / Building 等的 CellQueries 方法，却把 W_InBounds 放开了越界格；
    ///   - 越界格直接进入 CellQueries.SnowDepth / GetTerrain / GetEdifice → 数组越界。
    /// 本补丁在 CellQueries 各方法入口检查 !c.InBounds(map)：越界时转调 EndlessHorizon 的地平线安全查询，
    /// 地图内格完全走原 CellQueries 多层楼板逻辑，三方功能同时保留。
    /// </summary>
    public static class QuietWondersFloorGuard
    {
        private static Func<SnowGrid, Map> snowMapGetter;
        private static Func<GlowGrid, Map> glowMapGetter;
        private static Func<RoofGrid, Map> roofMapGetter;
        private static Func<TerrainGrid, Map> terrainMapGetter;

        private static Func<SnowGrid, IntVec3, float> ehSnowDepth;
        private static Func<IntVec3, Map, TerrainDef> ehGetTerrain;
        private static Func<IntVec3, Map, Plant> ehGetPlant;
        private static Func<TerrainGrid, IntVec3, TerrainDef> ehBaseTerrainAt;
        private static Func<GlowGrid, IntVec3, bool, bool, float> ehGroundGlowAt;

        public static bool IsApplicable()
        {
            return AccessTools.TypeByName("LogicalFloors.QuietWondersCompatibility+CellQueries") != null
                && AccessTools.TypeByName("EndlessHorizon.Compat_QuietWonders") != null;
        }

        public static void Install()
        {
            Type cq = AccessTools.TypeByName("LogicalFloors.QuietWondersCompatibility+CellQueries");
            Type eh = AccessTools.TypeByName("EndlessHorizon.Compat_QuietWonders");
            if (cq == null || eh == null) return;

            FieldInfo fSnow = AccessTools.Field(typeof(SnowGrid), "map");
            FieldInfo fGlow = AccessTools.Field(typeof(GlowGrid), "map");
            FieldInfo fRoof = AccessTools.Field(typeof(RoofGrid), "map");
            FieldInfo fTerr = AccessTools.Field(typeof(TerrainGrid), "map");
            if (fSnow != null) snowMapGetter = g => (Map)fSnow.GetValue(g);
            if (fGlow != null) glowMapGetter = g => (Map)fGlow.GetValue(g);
            if (fRoof != null) roofMapGetter = g => (Map)fRoof.GetValue(g);
            if (fTerr != null) terrainMapGetter = g => (Map)fTerr.GetValue(g);

            ehSnowDepth = Bind<Func<SnowGrid, IntVec3, float>>(eh, "W_SnowDepth");
            ehGetTerrain = Bind<Func<IntVec3, Map, TerrainDef>>(eh, "W_GetTerrain");
            ehGetPlant = Bind<Func<IntVec3, Map, Plant>>(eh, "W_GetPlant");
            ehBaseTerrainAt = Bind<Func<TerrainGrid, IntVec3, TerrainDef>>(eh, "W_BaseTerrainAt");
            ehGroundGlowAt = Bind<Func<GlowGrid, IntVec3, bool, bool, float>>(eh, "W_GroundGlowAt");

            Harmony h = new Harmony("atian.rwfixes.quietwondersfloor");
            int patched = 0;
            patched += TryPrefix(h, cq, "GetTerrain", nameof(PreGetTerrain));
            patched += TryPrefix(h, cq, "GetEdifice", nameof(PreGetEdifice));
            patched += TryPrefix(h, cq, "GetPlant", nameof(PreGetPlant));
            patched += TryPrefix(h, cq, "GetRoof", nameof(PreGetRoof));
            patched += TryPrefix(h, cq, "GetRoom", nameof(PreGetRoom));
            patched += TryPrefix(h, cq, "GetFirstMineable", nameof(PreGetFirstMineable));
            patched += TryPrefix(h, cq, "GetSnowDepth", nameof(PreGetSnowDepth));
            patched += TryPrefix(h, cq, "GetTemperature", nameof(PreGetTemperature));
            patched += TryPrefix(h, cq, "SnowDepth", nameof(PreSnowDepth));
            patched += TryPrefix(h, cq, "GroundGlow", nameof(PreGroundGlow));
            patched += TryPrefix(h, cq, "RoofAt", nameof(PreRoofAt));
            patched += TryPrefix(h, cq, "BaseTerrainAt", nameof(PreBaseTerrainAt));

            Log.Message("[RW_Fixes] QuietWonders × LogicalFloors × EndlessHorizon guard installed (" + patched + " queries guarded)");
        }

        private static T Bind<T>(Type t, string name) where T : class
        {
            MethodInfo m = AccessTools.Method(t, name);
            if (m == null) return null;
            try { return Delegate.CreateDelegate(typeof(T), m) as T; }
            catch { return null; }
        }

        private static int TryPrefix(Harmony h, Type targetType, string methodName, string prefixName)
        {
            MethodInfo m = AccessTools.Method(targetType, methodName);
            if (m == null) return 0;
            h.Patch(m, prefix: new HarmonyMethod(typeof(QuietWondersFloorGuard), prefixName));
            return 1;
        }

        private static bool PreGetTerrain(IntVec3 c, Map map, ref TerrainDef __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = (map != null && ehGetTerrain != null) ? ehGetTerrain(c, map) : null;
            return false;
        }

        private static bool PreGetEdifice(IntVec3 c, Map map, ref Building __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = null;
            return false;
        }

        private static bool PreGetPlant(IntVec3 c, Map map, ref Plant __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = (map != null && ehGetPlant != null) ? ehGetPlant(c, map) : null;
            return false;
        }

        private static bool PreGetRoof(IntVec3 c, Map map, ref RoofDef __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = null;
            return false;
        }

        private static bool PreGetRoom(IntVec3 c, Map map, ref Room __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = null;
            return false;
        }

        private static bool PreGetFirstMineable(IntVec3 c, Map map, ref Mineable __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = null;
            return false;
        }

        private static bool PreGetSnowDepth(IntVec3 c, Map map, ref float __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = (map != null && map.snowGrid != null && ehSnowDepth != null)
                ? ehSnowDepth(map.snowGrid, c) : 0f;
            return false;
        }

        private static bool PreGetTemperature(IntVec3 c, Map map, ref float __result)
        {
            if (map != null && c.InBounds(map)) return true;
            __result = (map != null && map.mapTemperature != null) ? map.mapTemperature.OutdoorTemp : 21f;
            return false;
        }

        private static bool PreSnowDepth(SnowGrid g, IntVec3 c, ref float __result)
        {
            Map map = (g != null && snowMapGetter != null) ? snowMapGetter(g) : null;
            if (map != null && c.InBounds(map)) return true;
            __result = (g != null && ehSnowDepth != null) ? ehSnowDepth(g, c) : 0f;
            return false;
        }

        private static bool PreGroundGlow(GlowGrid g, IntVec3 c, bool ignoreCavePlants, bool ignoreSky, ref float __result)
        {
            Map map = (g != null && glowMapGetter != null) ? glowMapGetter(g) : null;
            if (map != null && c.InBounds(map)) return true;
            __result = (g != null && ehGroundGlowAt != null) ? ehGroundGlowAt(g, c, ignoreCavePlants, ignoreSky) : 0f;
            return false;
        }

        private static bool PreRoofAt(RoofGrid g, IntVec3 c, ref RoofDef __result)
        {
            Map map = (g != null && roofMapGetter != null) ? roofMapGetter(g) : null;
            if (map != null && c.InBounds(map)) return true;
            __result = null;
            return false;
        }

        private static bool PreBaseTerrainAt(TerrainGrid g, IntVec3 c, ref TerrainDef __result)
        {
            Map map = (g != null && terrainMapGetter != null) ? terrainMapGetter(g) : null;
            if (map != null && c.InBounds(map)) return true;
            __result = (g != null && ehBaseTerrainAt != null) ? ehBaseTerrainAt(g, c) : null;
            return false;
        }
    }
}
