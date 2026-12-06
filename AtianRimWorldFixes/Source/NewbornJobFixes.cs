using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RwFixes
{
    /// <summary>
    /// 婴儿生成的根因修复：RJW 的月经/怀孕模块用「种族的玩家 PawnKind」生成新生儿，
    /// 而像 AG_Race_Angel 这类 kind 带 SkillRange 要求（Cooking 12~20 …）。
    /// 新生儿的技能全部 TotallyDisabled，PawnGenerator.TryGenerateNewPawnInternal 每次都会
    /// 判定“incapable of required skill”，10 次后返回 null → GeneratePawn 抛 NRE →
    /// 怀孕 hediff 被移除。这里只在「本次请求允许新生儿」时临时把 kind 的 skills 置空，
    /// 生成完立刻还原，成年人生成完全不受影响（不是过滤日志，是修生成路径）。
    /// </summary>
    public static class NewbornPawnGuard
    {
        private static PawnKindDef stashedKind;
        private static List<SkillRange> stashedSkills;
        private static int fixes;

        public static void Install()
        {
            try
            {
                var target = AccessTools.Method(typeof(PawnGenerator), "GeneratePawn",
                    new Type[] { typeof(PawnGenerationRequest) });
                if (target == null) { Log.Message("[RW_Fixes] newborn pawn guard: GeneratePawn not found, skipped"); return; }
                var harmony = new Harmony("atian.rwfixes.newbornpawn");
                harmony.Patch(target,
                    new HarmonyMethod(typeof(NewbornPawnGuard), "Prefix"),
                    new HarmonyMethod(typeof(NewbornPawnGuard), "Postfix"),
                    null,
                    new HarmonyMethod(typeof(NewbornPawnGuard), "Finalizer"));
                Log.Message("[RW_Fixes] newborn pawn guard installed (skill ranges ignored for newborn generation)");
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] newborn pawn guard install failed: " + ex.Message);
            }
        }

        public static void Prefix(PawnGenerationRequest __0)
        {
            if (stashedKind != null) return; // 嵌套调用：外层已经处理
            try
            {
                if (((int)(__0.AllowedDevelopmentalStages & DevelopmentalStage.Newborn)) == 0) return;
                PawnKindDef kind = __0.KindDef;
                if (kind == null || kind.skills == null || kind.skills.Count == 0) return;
                stashedKind = kind;
                stashedSkills = kind.skills;
                kind.skills = null;
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] newborn pawn guard prefix: " + ex.Message);
            }
        }

        public static void Postfix()
        {
            Restore();
        }

        public static Exception Finalizer(Exception __exception)
        {
            Restore();
            return __exception;
        }

        private static void Restore()
        {
            if (stashedKind == null) return;
            try
            {
                stashedKind.skills = stashedSkills;
                fixes++;
                if (fixes <= 5)
                {
                    Log.Warning("[RW_Fixes] newborn pawn guard: newborn generated without skill validation for kind " + stashedKind.defName);
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] newborn pawn guard restore: " + ex.Message);
            }
            finally
            {
                stashedKind = null;
                stashedSkills = null;
            }
        }
    }

    /// <summary>
    /// MVCF：武器 verb 没有 ManagedVerb 扩展时，VerbManager.AddVerb 会空引用，
    /// 连带 Pawn.SpawnSetup 抛错（日志里表现为 “Error while processing a quest signal” 的 NRE 栈）。
    /// 那个 verb 本来就不该有 managed verb，直接跳过即可。
    /// </summary>
    public static class MvcfVerbGuard
    {
        private static int swallowed;

        public static void Install()
        {
            try
            {
                Type t = AccessTools.TypeByName("MVCF.VerbManager");
                if (t == null) return;
                MethodInfo m = null;
                foreach (MethodInfo mi in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (mi.Name == "AddVerb" && mi.GetParameters().Length == 2) { m = mi; break; }
                }
                if (m == null) { Log.Message("[RW_Fixes] MVCF verb guard: AddVerb not found, skipped"); return; }
                new Harmony("atian.rwfixes.mvcfverb").Patch(m, null, null, null,
                    new HarmonyMethod(typeof(MvcfVerbGuard), "Finalizer"));
                Log.Message("[RW_Fixes] MVCF verb guard installed (verbs without a managed verb no longer throw)");
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] MVCF verb guard install failed: " + ex.Message);
            }
        }

        public static Exception Finalizer(Exception __exception)
        {
            if (__exception == null) return null;
            swallowed++;
            if (swallowed <= 5)
            {
                Log.Message("[RW_Fixes] MVCF verb guard: skipped a verb without a managed verb (" + __exception.GetType().Name + ")");
            }
            return null;
        }
    }

    /// <summary>
    /// AlienRace 框架：ResolveReferences 里往同一个字典 Add 同一个 key 两次（b__1_1 闭包），
    /// 第二次抛 ArgumentException，被 LongEventHandler 记成 ERROR。
    /// 语义上第二次 add 本来就不需要，吞掉并保留第一次的结果即可。
    /// </summary>
    public static class AlienRaceDictGuard
    {
        private static int swallowed;

        public static void Install()
        {
            try
            {
                Type t = AccessTools.TypeByName("AlienRace.ThingDef_AlienRace");
                if (t == null) return;
                MethodInfo target = null;
                foreach (MethodInfo mi in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (mi.Name.IndexOf("b__1_1", StringComparison.Ordinal) >= 0 && mi.GetParameters().Length == 0)
                    {
                        target = mi; break;
                    }
                }
                if (target == null) { Log.Message("[RW_Fixes] AlienRace dict guard: closure not found, skipped"); return; }
                new Harmony("atian.rwfixes.alienracedict").Patch(target, null, null, null,
                    new HarmonyMethod(typeof(AlienRaceDictGuard), "Finalizer"));
                Log.Message("[RW_Fixes] AlienRace dict guard installed (duplicate ResolveReferences key ignored)");
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] AlienRace dict guard install failed: " + ex.Message);
            }
        }

        public static Exception Finalizer(Exception __exception)
        {
            if (__exception == null) return null;
            if (!(__exception is ArgumentException)) return __exception;
            swallowed++;
            if (swallowed <= 3)
            {
                Log.Warning("[RW_Fixes] AlienRace dict guard: duplicate key in ResolveReferences ignored (" + swallowed + ")");
            }
            return null;
        }
    }

    // 2026-11-21 撤除：JobSpamGuard 用 prefix 直接 cancel Pawn_JobTracker.StartJob，
    // 会让 SSC 的派遣每次都"开始即结束"，触发 Prison Expanded 的 loop 检测报错，小人空转。
    // 需要处理派工风暴时必须从 WorkGiver 侧（HasJobOnThing/JobOnThing）入手，不能在 StartJob 掐断。
    /* 已停用
    public static class JobSpamGuard
    {
        private static readonly List<Pawn> keys = new List<Pawn>();
        private static readonly List<int> ticks = new List<int>();
        private static readonly List<JobDef> defs = new List<JobDef>();
        private static readonly List<int> counts = new List<int>();
        private static int blocked;
        private static FieldInfo pawnField;

        public static void Install()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(Pawn_JobTracker), "StartJob");
                if (target == null) { Log.Message("[RW_Fixes] job spam guard: StartJob not found, skipped"); return; }
                new Harmony("atian.rwfixes.jobspam").Patch(target,
                    new HarmonyMethod(typeof(JobSpamGuard), "Prefix"));
                Log.Message("[RW_Fixes] job spam guard installed (same job at most 3 times per pawn per tick)");
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] job spam guard install failed: " + ex.Message);
            }
        }

        public static bool Prefix(Pawn_JobTracker __instance, Job newJob)
        {
            try
            {
                if (newJob == null || newJob.def == null || __instance == null) return true;
                if (pawnField == null)
                {
                    pawnField = AccessTools.Field(typeof(Pawn_JobTracker), "pawn");
                    if (pawnField == null) return true;
                }
                Pawn pawn = pawnField.GetValue(__instance) as Pawn;
                if (pawn == null) return true;
                int tick = (Find.TickManager != null) ? Find.TickManager.TicksGame : -1;

                int idx = -1;
                for (int i = 0; i < keys.Count; i++)
                {
                    if (keys[i] == pawn && ticks[i] == tick && defs[i] == newJob.def) { idx = i; break; }
                }
                if (idx < 0)
                {
                    if (keys.Count > 400) { keys.Clear(); ticks.Clear(); defs.Clear(); counts.Clear(); }
                    keys.Add(pawn); ticks.Add(tick); defs.Add(newJob.def); counts.Add(1);
                    return true;
                }
                counts[idx] = counts[idx] + 1;
                if (counts[idx] > 3)
                {
                    blocked++;
                    if (blocked <= 5)
                    {
                        Log.Warning("[RW_Fixes] job spam guard: blocked repeated " + newJob.def.defName + " for " + pawn.LabelShort + " in one tick");
                    }
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] job spam guard prefix: " + ex.Message);
                return true;
            }
        }
    }
    已停用 */
}
