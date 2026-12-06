using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// SexSlaveCraft.TraitUtility.AddOrUpdateTrait(Pawn, TraitDef, int) 的接管补丁。
    ///
    /// 症状：日志里每 0.8~1 秒刷一条
    ///   "Pawn ... 未能获得 Trait SexSlaveCraft_SexSlave，目标等级 1."
    /// 静态 IL 分析显示原实现是「先 RemoveTrait 旧的同 def 特质 → 再 GainTrait 新的 → 校验」，
    /// 理论上必然成功；但运行时走的是校验失败分支。唯一能“加了却没进去”的路径是
    /// TraitSet.GainTrait 开头的两个静默早退：
    ///   1) !suppressConflicts && HasTrait(def)  → 只打 Warning "already has trait"
    ///   2) HasNonSuppressedTrait(trait)          → 直接 return
    /// 也就是移除之后又有东西（TraitSet 通知、gene、SSC 自己的 hediff/need 回调）把同 def
    /// 特质加了回来。所以这里：
    ///   - 保留原版 RemoveTrait 的副作用（能力清理、通知、缓存刷新）；
    ///   - 再做一次「裸剥离」，绕开会自我复活的回调；
    ///   - GainTrait；若仍被挡住，直接往 allTraits 里塞 + 补 pawn 字段 + 重算压制。
    /// 同时打一条明细（前 10 次），用于一次性确诊真实机制。
    /// </summary>
    public static class SscTraitGuard
    {
        private static FieldInfo traitPawnField;
        private static FieldInfo scenForcedField;
        private static MethodInfo recalcSuppression;
        private static int diagCount;
        private static bool installed;

        public static void Install()
        {
            if (installed) { return; }
            try
            {
                Type util = AccessTools.TypeByName("SexSlaveCraft.TraitUtility");
                if (util == null) { return; }
                MethodInfo target = AccessTools.Method(util, "AddOrUpdateTrait",
                    new Type[] { typeof(Pawn), typeof(TraitDef), typeof(int) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] SSC trait guard: AddOrUpdateTrait not found");
                    return;
                }
                traitPawnField = AccessTools.Field(typeof(Trait), "pawn");
                scenForcedField = AccessTools.Field(typeof(Trait), "scenForced");
                recalcSuppression = AccessTools.Method(typeof(TraitSet), "RecalculateSuppression");

                Harmony h = new Harmony("atian.rwfixes.ssctrait");
                h.Patch(target, prefix: new HarmonyMethod(
                    typeof(SscTraitGuard).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public)));
                installed = true;
                Log.Message("[RW_Fixes] SSC trait guard installed (trait add verified, no Error spam)");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] SSC trait guard failed: " + e);
            }
        }

        // 与目标的 (Pawn, TraitDef, int) 签名一一对应
        public static bool Prefix(Pawn pawn, TraitDef traitDef, int degree, ref bool __result)
        {
            try
            {
                TraitSet set = (pawn != null && pawn.story != null) ? pawn.story.traits : null;
                if (set == null || set.allTraits == null || traitDef == null)
                {
                    __result = false;
                    return false;
                }

                string before = Describe(set, traitDef);

                List<Trait> existing = new List<Trait>();
                for (int i = 0; i < set.allTraits.Count; i++)
                {
                    Trait t = set.allTraits[i];
                    if (t != null && t.def == traitDef) { existing.Add(t); }
                }
                if (existing.Count == 1 && existing[0].Degree == degree)
                {
                    __result = true;   // 与 SSC 原逻辑一致：已是目标等级
                    return false;
                }

                // 1) 走原版移除（保留能力清理/通知/缓存刷新等副作用）
                for (int i = 0; i < existing.Count; i++)
                {
                    Trait t = existing[i];
                    if (!t.Suppressed && set.GetTrait(traitDef) != null) { set.RemoveTrait(t, false); }
                }

                // 2) 裸剥离：RemoveTrait 的副作用可能把同 def 特质加回来
                StripAll(set, traitDef);

                // 3) 正常添加
                set.GainTrait(new Trait(traitDef, degree, false), false);
                bool ok = HasDegree(set, traitDef, degree);

                // 4) 仍被静默早退挡住 → 强制写入
                if (!ok)
                {
                    StripAll(set, traitDef);
                    Trait forced = new Trait(traitDef, degree, false);
                    set.allTraits.Add(forced);
                    if (traitPawnField != null) { traitPawnField.SetValue(forced, pawn); }
                    if (recalcSuppression != null)
                    {
                        try { recalcSuppression.Invoke(set, null); } catch { }
                    }
                    try { pawn.Notify_DisabledWorkTypesChanged(); } catch { }
                    ok = HasDegree(set, traitDef, degree);
                }

                __result = ok;

                if (diagCount < 10)
                {
                    diagCount++;
                    Log.Warning("[RW_Fixes] SSC trait " + (ok ? "applied" : "FAILED") + " " + traitDef.defName
                        + " deg " + degree + " | before=[" + before + "] after=[" + Describe(set, traitDef)
                        + "] defined=[" + DefineDegrees(traitDef) + "]");
                }
                return false;
            }
            catch (Exception e)
            {
                if (diagCount < 10)
                {
                    diagCount++;
                    Log.Warning("[RW_Fixes] SSC trait guard error, fallback to original: " + e.Message);
                }
                return true;
            }
        }

        private static void StripAll(TraitSet set, TraitDef traitDef)
        {
            for (int i = set.allTraits.Count - 1; i >= 0; i--)
            {
                Trait t = set.allTraits[i];
                if (t != null && t.def == traitDef) { set.allTraits.RemoveAt(i); }
            }
        }

        private static bool HasDegree(TraitSet set, TraitDef traitDef, int degree)
        {
            for (int i = 0; i < set.allTraits.Count; i++)
            {
                Trait t = set.allTraits[i];
                if (t != null && t.def == traitDef && t.Degree == degree) { return true; }
            }
            return false;
        }

        private static string Describe(TraitSet set, TraitDef traitDef)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < set.allTraits.Count; i++)
            {
                Trait t = set.allTraits[i];
                if (t == null || t.def != traitDef) { continue; }
                if (sb.Length > 0) { sb.Append(", "); }
                sb.Append("deg").Append(t.Degree);
                sb.Append(t.Suppressed ? "/sup" : "/free");
                if (scenForcedField != null && (bool)scenForcedField.GetValue(t)) { sb.Append("/scen"); }
                if (t.sourceGene != null) { sb.Append("/gene:").Append(t.sourceGene.def.defName); }
            }
            if (sb.Length == 0) { sb.Append("none"); }
            return sb.ToString();
        }

        private static string DefineDegrees(TraitDef traitDef)
        {
            if (traitDef.degreeDatas == null) { return "?"; }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < traitDef.degreeDatas.Count; i++)
            {
                if (i > 0) { sb.Append("/"); }
                sb.Append(traitDef.degreeDatas[i].degree);
            }
            return sb.ToString();
        }
    }
}
