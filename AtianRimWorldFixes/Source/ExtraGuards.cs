using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    // 1) RJW 月经/体液模组给 SRA 的 GetFilthAmount 挂了 Postfix，炮机（JobDriver_UseFM）
    //    场景下 HediffComp_SexPart 为空时抛 NRE，把整个 toil 打断。
    //    这里只吞掉这一个 Postfix 的异常（净体液量保持原值），并打一次提示。
    public static class RjwFilthGuard
    {
        private static bool logged;

        public static void Install()
        {
            try
            {
                Type t = AccessTools.TypeByName("RJW_Menstruation_Fluids.Patch_SexUtility_GetFilthAmount");
                if (t == null) { return; }
                MethodInfo[] ms = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                int n = 0;
                Harmony h = new Harmony("atian.rwfixes.rjwfilth");
                MethodInfo fin = typeof(RjwFilthGuard).GetMethod("Finalizer");
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i].Name != "Postfix" || ms[i].IsAbstract || ms[i].ContainsGenericParameters) { continue; }
                    h.Patch(ms[i], finalizer: new HarmonyMethod(fin));
                    n++;
                }
                if (n > 0)
                {
                    Log.Message("[RW_Fixes] RJW filth postfix guarded (" + n + " overload(s))");
                }
            }
            catch (Exception e) { Log.Warning("[RW_Fixes] RjwFilthGuard failed: " + e.Message); }
        }

        public static Exception Finalizer(Exception __exception)
        {
            if (__exception == null) { return null; }
            if (!logged)
            {
                logged = true;
                Log.Warning("[RW_Fixes] RJW filth postfix threw, suppressed: " + __exception.GetType().Name + ": " + __exception.Message);
            }
            return null;   // 吞掉异常
        }
    }

    // 2) Character Editor + DMS 兼容层给机械族 pawn 调 PawnGenerator.GenerateRandomAge，
    //    机械族没有可用的成长阶段，原版会空转 300 次再打一条 Error。
    //    直接在入口判掉这种「无成长阶段」的情况，返回年龄 0（原版失败后的回退值）。
    public static class MechAgeGuard
    {
        public static void Install()
        {
            try
            {
                MethodInfo[] ms = typeof(PawnGenerator).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                int n = 0;
                Harmony h = new Harmony("atian.rwfixes.mechage");
                MethodInfo pre = typeof(MechAgeGuard).GetMethod("Prefix");
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i].Name != "GenerateRandomAge") { continue; }
                    ParameterInfo[] ps = ms[i].GetParameters();
                    if (ps.Length == 0 || ps[0].ParameterType != typeof(Pawn)) { continue; }
                    h.Patch(ms[i], prefix: new HarmonyMethod(pre));
                    n++;
                }
                if (n > 0)
                {
                    Log.Message("[RW_Fixes] mech age guard installed (" + n + " overload(s), no 300-try loop)");
                }
            }
            catch (Exception e) { Log.Warning("[RW_Fixes] MechAgeGuard failed: " + e.Message); }
        }

        public static bool Prefix(Pawn pawn)
        {
            try
            {
                if (pawn == null || pawn.RaceProps == null) { return true; }
                if (pawn.RaceProps.lifeStageAges != null && pawn.RaceProps.lifeStageAges.Count > 0) { return true; }
                return false;   // 没有成长阶段可选：原版这里必然空转 300 次后报错，直接跳过
            }
            catch (Exception) { return true; }
        }
    }
}
