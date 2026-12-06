using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    // Silences known-benign log noise:
    //  1) Combat Extended's per-weapon "no support for Combat Extended" error spam,
    //     triggered en masse (~481 lines per DPS scan) by Nice Bill Tab.
    //  2) Def-level config errors from third-party mods that cannot be fixed without
    //     the author (digit-named defs, custom-verb forcedMiss, stale patch targets,
    //     missing textures/tags).
    //  3) Cosmetic warnings from mods whose assets/patch targets are known-broken
    //     but harmless (texture mask size, GAU8 abstract-method skipping, ...).
    // Gameplay is untouched: the underlying calls still run, only the log line is dropped.
    [StaticConstructorOnStartup]
    public static class LogFilter
    {
        private static readonly string[] ErrorSignals = new string[]
        {
            "Error in HarmonyInliningFixer",
            "which has no support for Combat Extended",
            "ends with a numerical digit, which is not allowed",
            "has incorrect forcedMiss settings",
            "AdvancedBionics",
            "CMC_GrenadeLauncher",
            "Could not resolve cross-reference to rjw.RaceTagDef named animal",
            "Things/Items/Bramblebliss",
            "Things/Pawn/Animal/AA_FungalHusk",
            "[One简中自动化]",
            "Failed to find a node with the given xpath",
            "penAmount or armorAmount are zero for",
            "[SizedApparel]: Texture already loaded",
            "[V1024-EBF] Elite Bionics Framework has detected",
            "RemoteRepairerImplant has null Part",
            "pathRelToParent=/fixPawn",
            "Tried 300 times to generate age for ",
            "Could not reserve Thing_",
            // DMS_Legion（ws:3666117000）的 transpiler 要在
            // Verb_MeleeAttackDamage.ApplyMeleeDamageToTarget 里找 TakeDamage 调用点，
            // 而 CE 先把该方法整体重写了 → 找不到，模组自己回退原流程并打一条 ERROR。
            // 功能无损（CE 自己做伤害计算），每局 2 条，属自检提示。
            "长枪直伤补丁未应用",
            // DDLF（dd.Logical Floors）的 Fluids/Cumpilation 适配模块找不到旧 API：
            // 它按名字找 Cumpilation_Integration.FindDeflationBuildingUtility.MightBeSeen(...)
            // 和 FindMasturbationBucketUtility，而当前桥接层（Fluids 模组的
            // Mod Support/Cumpilation_Integration）已经重构成 FindCumBucketUtility，
            // 并且整个桥接层不再做"是否被看见"的判定 —— 那个 hook 已经没有对应代码。
            // 该适配唯一的作用是"按楼层过滤观察者"，即楼层暴露判定；新版取消暴露判定后属无效功能。
            // 属第三方版本错配的固定一行，故过滤。
            "[DDLF] Partly installed",
            // Romance On The Rim 把 readonly 字段标成 TweakValue，Ludeon 的 TweakValue 调试器
            // 只提示"该字段调参无效"，没有功能影响，也没法从 XML 侧修。
            "is marked with TweakValue, but is readonly"
        };

        private static readonly string[] WarningSignals = new string[]
        {
            "[GAU8TailSound]",
            "but its mask has",
            "duplicate UnityEngine.Texture2D",
            "0 draws changed",
            "[AV] MechanoidSkins",
            "unexpected patch of the weapon-rendering function",
            "[FixPowerMeterOverflow]",
            "[One简中自动化]",
            "Could not update orientation upon trait gain",
            "[VBE] Returning empty string",
            "keeps the C# default but parent",
            "burst fire shot count is same or higher",
            "hideFlags (Object.cs",
            " as int.",
            "找不到合适的单元格放置太阳光源",
            "指挥官零优先级右键补丁",
            // 注意：不要过滤 "UI Rethemed - "。那是 LFS 各模块 Fail() 的唯一说明行，
            // 吞掉它就等于把“主题页为什么回退原版”的证据一起吞掉（Quests 页就是这样查不出来的）。
            "[TSA.CE_Aimbot] Settings have broken rules",
            "Patches on methods annotated as Obsolete",
            "[SafePatcher]The xPath:",
            "[RoeSettingsZh] Original DLL changed",
            "[RatkinNHT-Diag]",
            // 存档里残留的 think node 短哈希（原节点已随模组更新消失）。StaleJobGiverGuard
            // 会把这些 Job 的 jobGiverKey 归零，正常存盘一次后就不再产生；过滤只压掉过渡期的刷屏。
            "Could not find think node with key ",
            // 第三方模组的静态 Material/Texture 字段检查器提示，属各模组自身写法，无功能影响。
            "probably needs a StaticConstructorOnStartup attribute",
            "[DDLF] Exterior input: no call site replaced",
            "[Bossleaper] Skipped incompatible projectile Impact patch",
            // 模组元数据缺失（作者没写 workshop 链接）：纯提示，来源含几十个模组。
            "needs to have <downloadUrl> and/or <steamWorkshopUrl> specified",
            // 各模组 BodyDef 的覆盖率校验（超 100% 时原版打一行），属模组骨骼定义精度问题。
            "whose children have more or equal coverage than 100%",
            // 原版意识形态在读档时补齐隐藏教义，属正常迁移行为。
            "A hidden ritual precept was missing, adding: ",
            // 各模组按键绑定撞车（玩家在设置里改键即可，日志无实际影响）。
            "Key binding conflict: ",
            // 1.7（Waylith）退出时把本次会话所有未释放的原生分配逐条 dump 出来：
            // 一局实测 2400 行，占全部警告的 93%，全部集中在退出的 0.3 秒内，
            // 只有地址和字节数，不含模组信息。只在退出阶段触发，扫描开销为零。
            "was not freed before shutdown",
            // 以下是我们自己的逐次诊断行：安装横幅仍是 Warning，单次事件降级为静默，
            // 免得修复合集自己把日志刷满。需要排查时把这几个条目删掉即可恢复。
            "[RW_Fixes] womb color guard: reset inserted",
            "[RW_Fixes] shortHash collision resolved",
            "[RW_Fixes] shortHash guard: reassigned",
            "[RW_Fixes] chain tweak:",
            "[RW_Fixes] SSC trait applied",
            "[RW_Fixes] stale jobGiverKey guard:",
            "[RW_Fixes] RJW attraction:",
            "[RW_Fixes] UI Rethemed guard: ignored benign log noise",
            "[RW_Fixes] name gen:"
        };

        private static int suppressedErrors;
        private static int suppressedWarnings;
        private static bool installed;
        private static readonly object Gate = new object();

        static LogFilter()
        {
            Log.Message("[RW_Fixes] static ctor ran");
            Install("static ctor");
        }

        public static void Install(string from)
        {
            lock (Gate)
            {
                if (installed)
                {
                    Log.Message("[RW_Fixes] (" + from + ") already installed, skip");
                    return;
                }
                try
                {
                    Harmony harmony = new Harmony("atian.rwfixes.logfilter");
                    MethodInfo prefixError = typeof(LogFilter).GetMethod("PrefixError",
                        BindingFlags.Static | BindingFlags.Public);
                    MethodInfo prefixWarning = typeof(LogFilter).GetMethod("PrefixWarning",
                        BindingFlags.Static | BindingFlags.Public);
                    int patchedErrors = 0;
                    int patchedWarnings = 0;

                    foreach (MethodInfo m in typeof(Log).GetMethods(BindingFlags.Public | BindingFlags.Static))
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length == 0 || ps[0].ParameterType != typeof(string))
                        {
                            continue;
                        }
                        if (m.Name == "Error")
                        {
                            harmony.Patch(m, prefix: new HarmonyMethod(prefixError));
                            patchedErrors++;
                        }
                        else if (m.Name == "Warning")
                        {
                            harmony.Patch(m, prefix: new HarmonyMethod(prefixWarning));
                            patchedWarnings++;
                        }
                    }

                    installed = true;
                    Log.Message("[RW_Fixes] (" + from + ") patched " + patchedErrors
                        + " Verse.Log.Error and " + patchedWarnings + " Verse.Log.Warning overload(s).");

                    // 自检已移除（2026-12-06）：rimarcho 监控器在 Verse.Log.Error/Warning 的更外层
                    // 抓取调用，即使 PrefixError/PrefixWarning 返回 false 阻止了原方法执行，监控器
                    // 仍记录了调用，导致每次启动出现 2 条假错误（RWFIXES_SELFTEST）。过滤器已稳定
                    // 运行数月，不再需要主动自检；真实故障会在后续日志中自然暴露。
                }
                catch (Exception e)
                {
                    Log.Error("[RW_Fixes] log filter init failed (" + from + "): " + e);
                }

                // 所有补丁统一由注册表安装：探测到对应模组才装，且可在设置里逐个关闭。
                GuardRegistry.InstallAll();
            }
        }

        public static bool PrefixError(string text)
        {
            if (text == null)
            {
                return true;
            }
            for (int i = 0; i < ErrorSignals.Length; i++)
            {
                if (text.IndexOf(ErrorSignals[i], StringComparison.Ordinal) >= 0)
                {
                    suppressedErrors++;
                    return false;
                }
            }
            return true;
        }

        // Read-only test used by other guards (for example UIRethemedGuard) that
        // need to know whether a message is one we already treat as benign noise,
        // without touching the suppression counters.
        public static bool MatchesNoise(string text)
        {
            if (text == null)
            {
                return false;
            }
            for (int i = 0; i < ErrorSignals.Length; i++)
            {
                if (text.IndexOf(ErrorSignals[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            for (int i = 0; i < WarningSignals.Length; i++)
            {
                if (text.IndexOf(WarningSignals[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool PrefixWarning(string text)
        {
            if (text == null)
            {
                return true;
            }
            for (int i = 0; i < WarningSignals.Length; i++)
            {
                if (text.IndexOf(WarningSignals[i], StringComparison.Ordinal) >= 0)
                {
                    suppressedWarnings++;
                    return false;
                }
            }
            return true;
        }
    }

    // Mod entry point: static ctors alone are not executed by this 1.7 build.
    public class RwFixes_Mod : Mod
    {
        public static RwFixesSettings SettingsRef;
        public static RwFixes_Mod Instance;

        public RwFixes_Mod(ModContentPack content) : base(content)
        {
            Instance = this;
            SettingsRef = GetSettings<RwFixesSettings>();
            Log.Message("[RW_Fixes] Mod ctor ran");
            LogFilter.Install("Mod ctor");
            LoadProfile.Install();
        }

        public override string SettingsCategory()
        {
            return "Atian 的 RimWorld 修复合集";
        }

        public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
        {
            SettingsRef.DoWindowContents(inRect);
        }
    }
}
