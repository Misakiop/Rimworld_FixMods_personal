using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 修复 CE 武器点射数 >= 连射数导致的启动/加载警告：
    /// CombatExtended.CompFireModes.InitAvailableFireModes 在 aimedBurstShotCount > 1 且
    /// aimedBurstShotCount >= Verb.verbProps.burstShotCount 时（如 Milira_GaussRevolver 3 >= 2、
    /// 聚变机枪等）会跳过点射模式并打一条 Warning。
    /// 在 InitAvailableFireModes 前置将这类无效的 aimedBurstShotCount 归为 1（最终可用开火模式完全一致，
    /// 彻底消除警告）。
    /// </summary>
    public static class CeFireModesGuard
    {
        private static PropertyInfo propProps;
        private static PropertyInfo propVerb;
        private static FieldInfo fieldAimedBurst;

        public static void Install()
        {
            Type compType = AccessTools.TypeByName("CombatExtended.CompFireModes");
            Type propsType = AccessTools.TypeByName("CombatExtended.CompProperties_FireModes");
            if (compType == null || propsType == null) return;

            MethodInfo m = AccessTools.Method(compType, "InitAvailableFireModes");
            propProps = AccessTools.Property(compType, "Props");
            propVerb = AccessTools.Property(compType, "Verb");
            fieldAimedBurst = AccessTools.Field(propsType, "aimedBurstShotCount");
            if (m == null || propProps == null || propVerb == null || fieldAimedBurst == null) return;

            new Harmony("atian.rwfixes.cefiremodes").Patch(m,
                prefix: new HarmonyMethod(typeof(CeFireModesGuard), nameof(Prefix)));
            Log.Message("[RW_Fixes] CE CompFireModes aimedBurstShotCount guard installed");
        }

        public static void Prefix(object __instance)
        {
            if (__instance == null) return;
            try
            {
                object props = propProps.GetValue(__instance, null);
                if (props == null) return;
                int aimed = (int)fieldAimedBurst.GetValue(props);
                if (aimed <= 1) return;

                Verb verb = propVerb.GetValue(__instance, null) as Verb;
                if (verb == null || verb.verbProps == null) return;
                if (aimed >= verb.verbProps.burstShotCount)
                {
                    fieldAimedBurst.SetValue(props, 1);
                }
            }
            catch
            {
            }
        }
    }
}
