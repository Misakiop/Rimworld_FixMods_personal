using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Grammar;

namespace RwFixes
{
    /// <summary>
    /// 修「Could not get new name (first rule pack: XXX)」：
    /// 有些模组的 RulePackDef 里只有一条固定的 r_name 规则（例如 Alpha Genes 的
    /// AG_NameMaker 只有 `r_name-> Visca "Chaos"`）。NameGenerator 会拿唯一性校验器
    /// 反复重试同一个名字，30 次后必然失败并打 Log.Error；Rimdex 的百科预览每画一个
    /// 小人就触发一次，于是刷屏。
    /// 这里对「只有一条不含变量的 r_name 规则」的 pack 放宽校验器（允许重名），
    /// 名字照旧，只是不再因为「本局已用过」而报错。
    /// </summary>
    public static class NameGenGuard
    {
        private static readonly List<string> reported = new List<string>();

        public static void Install()
        {
            try
            {
                MethodInfo target = AccessTools.Method(
                    typeof(NameGenerator),
                    "GenerateName",
                    new Type[]
                    {
                        typeof(RulePackDef),
                        typeof(Predicate<string>),
                        typeof(bool),
                        typeof(string),
                        typeof(string),
                        typeof(List<Rule>)
                    });

                if (target == null)
                {
                    Log.Message("[RW_Fixes] name generator guard: target method not found, skipped");
                    return;
                }

                Harmony harmony = new Harmony("atian.rwfixes.namegen");
                harmony.Patch(target, new HarmonyMethod(typeof(NameGenGuard), "Prefix", null), null);
                Log.Message("[RW_Fixes] name generator guard installed (single-literal-name rule packs accept duplicates)");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] name generator guard install failed: " + e);
            }
        }

        public static void Prefix(RulePackDef rootPack, ref Predicate<string> validator)
        {
            try
            {
                if (rootPack == null || validator == null || !IsSingleLiteralName(rootPack))
                {
                    return;
                }

                if (!reported.Contains(rootPack.defName))
                {
                    reported.Add(rootPack.defName);
                    Log.Message("[RW_Fixes] name gen: lenient validator for " + rootPack.defName
                        + " (single literal name; uniqueness check would always fail)");
                }

                validator = delegate(string s) { return true; };
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] name generator guard prefix failed: " + e);
            }
        }

        /// <summary>pack 里只有一条 r_name 规则，且这条规则是固定文本（没有 [xxx] / &lt;xxx&gt; 变量）。</summary>
        private static bool IsSingleLiteralName(RulePackDef pack)
        {
            List<Rule> rules = pack.RulesImmediate;
            if (rules == null)
            {
                return false;
            }

            int nameRules = 0;
            foreach (Rule rule in rules)
            {
                if (rule == null || rule.keyword == null)
                {
                    continue;
                }
                if (rule.keyword != "r_name" && !rule.keyword.StartsWith("r_name_", StringComparison.Ordinal))
                {
                    continue;
                }

                nameRules++;
                if (nameRules > 1)
                {
                    return false;
                }

                string text;
                try
                {
                    text = rule.Generate();
                }
                catch (Exception)
                {
                    return false;
                }

                if (text == null
                    || text.IndexOf('[') >= 0
                    || text.IndexOf('<') >= 0
                    || text.IndexOf('{') >= 0)
                {
                    return false;
                }
            }

            return nameRules == 1;
        }
    }
}
