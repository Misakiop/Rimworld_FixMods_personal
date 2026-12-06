using System;
using System.Reflection;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace RwFixes
{
    // 存档里 Job 只存 jobGiverKey(Int32)。Verse.AI.Job.ExposeData 在 PostLoadInit 阶段调
    // ThinkTreeDef.TryGetThinkNodeWithSaveKey(key, out node)，失败时打
    // "Could not find think node with key <key>" 并把 jobGiver 留成 null ——
    // 但 jobGiverKey 字段仍保留那个已经失效的键，于是下一次存盘又写回去，每次读档都刷一遍。
    //
    // 这里在 PostLoadInit 之后把这些失效键归零（原版默认值），只修数据、不碰行为：
    // Job 照常执行，只是以后不会再拿着一个不存在的节点键反复报警。
    public static class StaleJobGiverGuard
    {
        private static FieldInfo keyField;
        private static FieldInfo giverField;
        private static int cleared;
        private static bool reported;

        public static void Install()
        {
            try
            {
                keyField = AccessTools.Field(typeof(Job), "jobGiverKey");
                giverField = AccessTools.Field(typeof(Job), "jobGiver");
                MethodInfo target = AccessTools.Method(typeof(Job), "ExposeData", null, null);
                if (target == null || keyField == null || giverField == null)
                {
                    Log.Message("[RW_Fixes] stale job giver guard: members not found");
                    return;
                }
                Harmony h = new Harmony("atian.rwfixes.jobgiverkey");
                h.Patch(target, postfix: new HarmonyMethod(
                    typeof(StaleJobGiverGuard).GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public)));
                Log.Message("[RW_Fixes] stale jobGiverKey guard installed (dead think node keys cleared on load)");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] stale job giver guard install failed: " + e);
            }
        }

        public static void Postfix(Job __instance)
        {
            try
            {
                if (__instance == null || Scribe.mode != LoadSaveMode.PostLoadInit)
                {
                    return;
                }
                if (giverField.GetValue(__instance) != null)
                {
                    return;
                }
                object raw = keyField.GetValue(__instance);
                if (!(raw is int))
                {
                    return;
                }
                if ((int)raw == -1)
                {
                    return;
                }
                keyField.SetValue(__instance, -1);
                cleared++;
                if (!reported && cleared >= 10)
                {
                    reported = true;
                    Log.Warning("[RW_Fixes] stale jobGiverKey guard: cleared " + cleared
                        + " dead think node key(s) from loaded jobs (next save drops them permanently)");
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
