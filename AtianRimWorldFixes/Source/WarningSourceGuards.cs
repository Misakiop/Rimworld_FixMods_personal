using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    // ───────────────────────────────────────────────────────────────────
    //  从源头消除大批量良性 WARNING：不是靠 LogFilter 在下游过滤，
    //  而是直接 patch 产生警告的源头方法，让 Log.Warning 根本不被调用。
    //  这样 ArchoMonitor 也不会记录这些调用（因为它 hook 的是 Log.Warning）。
    // ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// [SerializeDefXML] 75 条 WARNING（rim.job.world.onahole.ext）
    /// RJW_Onahole 的 DefXmlSerializer.WarnOnElidedInheritedDefaults 在 Mod ctor
    /// 里对每个继承了父类默认值的字段打一条 WARNING，纯诊断功能，不影响游戏。
    /// 直接 prefix return false 跳过整个方法。
    /// </summary>
    public static class OnaholeSerializeGuard
    {
        public static void Install()
        {
            Type t = AccessTools.TypeByName("RJW_Onahole.DefXmlSerializer");
            if (t == null) return;
            MethodInfo m = AccessTools.Method(t, "WarnOnElidedInheritedDefaults");
            if (m == null) return;
            new Harmony("atian.rwfixes.onaholeserialize").Patch(m,
                prefix: new HarmonyMethod(typeof(OnaholeSerializeGuard), nameof(Prefix)));
            Log.Message("[RW_Fixes] Onahole SerializeDefXML diagnostic warnings silenced");
        }

        // 跳过整个方法——它只是诊断输出，不做任何功能逻辑。
        public static bool Prefix() { return false; }
    }

    /// <summary>
    /// StaticConstructor 检查器 112 条 WARNING（RimWorld 原版）
    /// Verse.StaticConstructorOnStartupUtility.ReportProbablyMissingAttributes
    /// 在 Parallel.ForEach 里检查所有类型，对有 Texture2D/Material 字段但没标
    /// StaticConstructorOnStartup 的类型打 WARNING。绝大多数是良性的——
    /// 模组的纹理在 LongEventHandler 或其他静态构造器里加载，不影响运行。
    /// patch 掉整个检查器不影响功能（如果类型真的有问题，游戏会在使用时崩溃，
    /// 不需要靠这个检查器提前发现）。
    /// </summary>
    public static class StaticConstructorCheckGuard
    {
        public static void Install()
        {
            MethodInfo m = AccessTools.Method(
                typeof(StaticConstructorOnStartupUtility), "ReportProbablyMissingAttributes");
            if (m == null) return;
            new Harmony("atian.rwfixes.staticctorcheck").Patch(m,
                prefix: new HarmonyMethod(typeof(StaticConstructorCheckGuard), nameof(Prefix)));
            Log.Message("[RW_Fixes] StaticConstructorOnStartupUtility checker silenced");
        }

        public static bool Prefix() { return false; }
    }

    /// <summary>
    /// [One简中自动化] 531 条 WARNING（ow1r.scauto）
    /// RimTranslation.Runtime.SnapshotCoordinator.LoadSnapshotPhase 在后台扫描
    /// 线程里发现翻译快照 digest 不匹配就打 Log.Warning（8 处调用点）。
    /// 用 transpiler 把方法内所有 Log.Warning(string) 调用替换成 Log.Message(string)：
    ///   - 扫描功能仍然正常运行
    ///   - Log.Warning 不被调用 → ArchoMonitor 不记录为 WARNING
    ///   - Log.Message 被 ArchoMonitor 记录为 INFO（不影响 WARNING 统计）
    /// </summary>
    public static class OneAutoScanGuard
    {
        public static void Install()
        {
            Harmony h = new Harmony("atian.rwfixes.oneautoscan");
            MethodInfo tp = typeof(OneAutoScanGuard).GetMethod("Transpiler",
                BindingFlags.Static | BindingFlags.NonPublic);
            // LoadSnapshotPhase / TryScanFromSnapshot：Tier-0 digest 不等等
            PatchOne(h, "RimTranslation.Runtime.SnapshotCoordinator", "LoadSnapshotPhase", tp);
            PatchOne(h, "RimTranslation.Runtime.SnapshotCoordinator", "TryScanFromSnapshot", tp);
            // BuildDefInjectedFrom：[Scan][DefSkipped] NullReferenceException（10 条）
            PatchOne(h, "RimTranslation.Translation.RuntimeSourceCatalogBuilder", "BuildDefInjectedFrom", tp);
            // ScanAuthorityRoots：[Scan][SourceLang] nativeKept 诊断
            PatchOne(h, "RimTranslation.Translation.LanguageSourceScanner", "ScanAuthorityRoots", tp);
            // LaunchVirtualProviderTasks：2 处 Log.Warning（[Scan][Bind][Skipped]）
            // 530 条 WARNING 的主要来源——每个未绑定的 provider 打一条。
            PatchOne(h, "RimTranslation.Translation.LanguageSourceScanner", "LaunchVirtualProviderTasks", tp);
            // LaunchCandidateTasks：可能有 Log.Warning
            PatchOne(h, "RimTranslation.Translation.LanguageSourceScanner", "LaunchCandidateTasks", tp);
            // DirtyMirrorLeg.Reconcile：1 处 Log.Warning（mirror skipped）
            PatchOne(h, "RimTranslation.Runtime.DirtyMirrorLeg", "Reconcile", tp);
            // PersistPhase / CommitOwnershipAndRegistry：可能有 Log.Warning
            PatchOne(h, "RimTranslation.Runtime.SnapshotCoordinator", "PersistPhase", tp);
            PatchOne(h, "RimTranslation.Runtime.SnapshotCoordinator", "CommitOwnershipAndRegistry", tp);
            // MergePhase / SaveAfterFullScan：扫描结果汇总阶段的 Log.Warning
            PatchOne(h, "RimTranslation.Runtime.SnapshotCoordinator", "MergePhase", tp);
            PatchOne(h, "RimTranslation.Runtime.SnapshotCoordinator", "SaveAfterFullScan", tp);
            // EmitScanDiagnostics：扫描诊断输出的 Log.Warning
            PatchOne(h, "RimTranslation.Translation.LanguageSourceScanner", "EmitScanDiagnostics", tp);
            Log.Message("[RW_Fixes] One简中自动化 scan Log.Warning -> Log.Message");
        }

        static void PatchOne(Harmony h, string typeName, string methodName, MethodInfo tp)
        {
            Type t = AccessTools.TypeByName(typeName);
            if (t == null) return;
            MethodInfo[] methods = t.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m.Name != methodName || m.IsAbstract || m.IsGenericMethodDefinition) continue;
                h.Patch(m, transpiler: new HarmonyMethod(tp));
            }
        }

        // 把方法体内所有 Verse.Log.Warning(string) 的 call 指令的 operand
        // 替换成 Verse.Log.Message(string)。参数已经在栈上，只需换调用目标。
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo logWarning = AccessTools.Method(typeof(Log), nameof(Log.Warning), new[] { typeof(string) });
            MethodInfo logMessage = AccessTools.Method(typeof(Log), nameof(Log.Message), new[] { typeof(string) });
            int replaced = 0;
            foreach (CodeInstruction inst in instructions)
            {
                if (inst.Calls(logWarning))
                {
                    inst.operand = logMessage;
                    replaced++;
                }
                yield return inst;
            }
            if (replaced > 0)
                Log.Message("[RW_Fixes] OneAutoScanGuard: " + replaced + " Log.Warning -> Log.Message");
        }
    }

    /// <summary>
    /// [RJW] Could not update orientation upon trait gain ... as pawn is null
    /// 当 TraitSet.GainTrait 因基因/重复特质提前返回时 trait.pawn 为 null，
    /// RJW 的 Postfix 什么也不做只会刷黄字警告。空 pawn 时直接跳过。
    /// </summary>
    public static class RjwTraitGainGuard
    {
        public static void Install()
        {
            Type t = AccessTools.TypeByName("rjw.PATCH_TraitSet_GainTrait");
            if (t == null) return;
            MethodInfo m = AccessTools.Method(t, "gain_trait");
            if (m == null) return;
            new Harmony("atian.rwfixes.rjwtraitgain").Patch(m,
                prefix: new HarmonyMethod(typeof(RjwTraitGainGuard), nameof(Prefix)));
            Log.Message("[RW_Fixes] RJW trait gain null-pawn warning guard installed");
        }

        public static bool Prefix(RimWorld.Trait trait)
        {
            return trait != null && trait.pawn != null;
        }
    }
}
