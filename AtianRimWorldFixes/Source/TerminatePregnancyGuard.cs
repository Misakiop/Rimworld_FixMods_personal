using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    // RJW 月经周期模组（RJW_Menstruation.dll）里的
    // TerminatePregnancy_AvailableOnNow_Patch::Postfix(ref bool __result, Thing thing)
    // 会把原版「终止妊娠」手术强行设为可用：
    //     if (!ModsConfig.BiotechActive) return;
    //     Pawn p = thing as Pawn; if (p == null) return;
    //     __result = __result || MenstruationUtility.GetMenstruationComps(p).Any(c => c.Pregnancy != null);
    // 于是同一个小人身上会同时出现「原版（生物科技）终止妊娠」和 RJW 自己的终止途径，
    // 而原版那条走的是 Recipe_TerminatePregnancy → PregnancyUtility.TryTerminatePregnancy，
    // 对月经模组自己的怀孕 hediff 无效（点了没反应）。
    //
    // 这里用 postfix（Priority.Last，排在月经模组之后执行）把原版那条重新藏掉：
    // 只在「该小人确实有月经模组的怀孕」时隐藏——也就是月经模组刚刚把它显出来的那一种情况。
    // 其余小人（原版生物科技怀孕）行为完全不变。
    public static class TerminatePregnancyGuard
    {
        private static bool logged;
        private static MethodInfo getComps;
        private static PropertyInfo pregnancyProp;

        public static void Install()
        {
            try
            {
                Type util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
                Type comp = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
                if (util == null || comp == null)
                {
                    Log.Message("[RW_Fixes] RJW menstruation types not found, skip terminate guard");
                    return;
                }

                getComps = AccessTools.Method(util, "GetMenstruationComps", new Type[] { typeof(Pawn) });
                pregnancyProp = comp.GetProperty("Pregnancy", BindingFlags.Public | BindingFlags.Instance);
                if (getComps == null || pregnancyProp == null)
                {
                    Log.Warning("[RW_Fixes] RJW menstruation comp API changed, skip terminate guard");
                    return;
                }

                MethodInfo target = AccessTools.Method(typeof(RecipeDef), "AvailableOnNow",
                    new Type[] { typeof(Thing), typeof(BodyPartRecord) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] RecipeDef.AvailableOnNow not found, skip terminate guard");
                    return;
                }

                Harmony harmony = new Harmony("atian.rwfixes.rjwterminate");
                HarmonyMethod postfix = new HarmonyMethod(
                    typeof(TerminatePregnancyGuard).GetMethod("Postfix", BindingFlags.Public | BindingFlags.Static));
                postfix.priority = Priority.Last;
                harmony.Patch(target, postfix: postfix);

                Log.Message("[RW_Fixes] RJW menstruation terminate guard installed (vanilla TerminatePregnancy hidden while its own pregnancy is present)");
            }
            catch (Exception e)
            {
                Log.Error("[RW_Fixes] rjw terminate guard init failed: " + e);
            }
        }

        // 注意：形参名必须与目标方法一致（thing / __result），否则 Harmony 会报 Parameter not found。
        public static void Postfix(RecipeDef __instance, Thing thing, ref bool __result)
        {
            if (!__result) return;
            if (__instance == null || __instance.defName != "TerminatePregnancy") return;

            Pawn pawn = thing as Pawn;
            if (pawn == null || pawn.health == null) return;
            if (!HasMenstruationPregnancy(pawn)) return;

            __result = false;
            if (!logged)
            {
                logged = true;
                Log.Warning("[RW_Fixes] vanilla TerminatePregnancy hidden for " + pawn.LabelShortCap
                    + " (RJW menstruation pregnancy present; use the RJW way instead)");
            }
        }

        private static bool HasMenstruationPregnancy(Pawn pawn)
        {
            try
            {
                object comps = getComps.Invoke(null, new object[] { pawn });
                if (comps == null) return false;
                foreach (object c in (IEnumerable)comps)
                {
                    if (c == null) continue;
                    if (pregnancyProp.GetValue(c, null) != null) return true;
                }
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] rjw terminate guard check failed: " + e.Message);
            }
            return false;
        }
    }
}
