using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 修复 Sun &amp; Moon Beams（yuexiatingsong.sunandmoonbeams）在地图中心被山体/建筑占满时
    /// 无法生成太阳光源并连续刷 10 条「找不到合适的单元格放置太阳光源」警告的问题：
    /// 原版 CreateSunLight 只在地图正中心半径 10 格内找可站立格；本补丁在半径 10 格失败时
    /// 自动放宽到全图范围寻找可站立格，既消除刷屏警告又让动态光束在山地基地地图正常工作。
    /// </summary>
    public static class SunLightGuard
    {
        private static FieldInfo fSunLightThing;
        private static FieldInfo fInitialized;
        private static FieldInfo fCreationAttempted;
        private static FieldInfo fCreationAttemptCount;
        private static FieldInfo fMaxCreationAttempts;

        public static void Install()
        {
            Type t = AccessTools.TypeByName("SunAndMoonBeams.SunLightManager");
            if (t == null) return;

            MethodInfo m = AccessTools.Method(t, "CreateSunLight");
            if (m == null) return;

            fSunLightThing = AccessTools.Field(t, "sunLightThing");
            fInitialized = AccessTools.Field(t, "initialized");
            fCreationAttempted = AccessTools.Field(t, "creationAttempted");
            fCreationAttemptCount = AccessTools.Field(t, "creationAttemptCount");
            fMaxCreationAttempts = AccessTools.Field(t, "maxCreationAttempts");

            new Harmony("atian.rwfixes.sunlight").Patch(m,
                prefix: new HarmonyMethod(typeof(SunLightGuard), nameof(Prefix)));
            Log.Message("[RW_Fixes] Sun & Moon Beams full-map spawn fallback guard installed");
        }

        public static bool Prefix(MapComponent __instance)
        {
            if (__instance == null || __instance.map == null) return false;
            Map map = __instance.map;

            IntVec3 center = new IntVec3(map.Size.x / 2, 0, map.Size.z / 2);
            if (center.InBounds(map) && center.Standable(map))
            {
                return true; // 中心可站立，直接走原逻辑
            }

            IntVec3 found;
            if (CellFinder.TryFindRandomCellNear(center, map, 10, c => c.InBounds(map) && c.Standable(map), out found))
            {
                return true; // 半径 10 格内可站立，走原逻辑
            }

            // 半径 10 格内无空地：放宽到全图查找，避免 10 次失败与警告刷屏
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("SmallPitLight_Sun");
            if (def == null)
            {
                if (fCreationAttemptCount != null && fMaxCreationAttempts != null)
                    fCreationAttemptCount.SetValue(__instance, fMaxCreationAttempts.GetValue(__instance));
                return false;
            }

            if (!CellFinderLoose.TryGetRandomCellWith(c => c.InBounds(map) && c.Standable(map), map, 1000, out found))
            {
                return false; // 地图尚未就绪或完全无可站立格，静默等待下次尝试
            }

            try
            {
                Thing old = fSunLightThing?.GetValue(__instance) as Thing;
                if (old != null && !old.Destroyed) old.Destroy();

                Thing spawned = ThingMaker.MakeThing(def);
                GenSpawn.Spawn(spawned, found, map);

                fSunLightThing?.SetValue(__instance, spawned);
                fInitialized?.SetValue(__instance, true);
                fCreationAttempted?.SetValue(__instance, true);
                fCreationAttemptCount?.SetValue(__instance, 0);
                Log.Message("[RW_Fixes] SunLightGuard: center blocked on map " + map.uniqueID + ", spawned SmallPitLight_Sun at " + found);
            }
            catch (Exception ex)
            {
                Log.Message("[RW_Fixes] SunLightGuard fallback failed: " + ex.Message);
            }
            return false;
        }
    }
}
