using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace AtianEarlyLogFilter
{
    /// <summary>
    /// 早期日志过滤器：只过滤经核实「无法在不改动第三方工坊原文件前提下修复」的良性报错与警告。
    /// 任何可从源头修复的 bug / XML / 贴图 / 数值问题都应放入 AtianRimWorldFixes，不在此吞掉。
    /// </summary>
    public class EarlyFilterMod : Mod
    {
        // 只放无法修复的第三方固定 Error 文本
        private static readonly string[] UnfixableErrors = new string[]
        {
            // LunarFramework 的 HarmonyInliningFixer 早期兼容提示
            "Error in HarmonyInliningFixer",
            // CeleTech Arsenal MKIII (ws:3446237098) 自身 1.7/CombatExtended/Patches/CE_Weapon_Ranged.xml
            // 对不存在的 CompProperties_SecondaryVerb_Rework 执行无条件 PatchOperationRemove，排在本地补丁之前
            "CompProperties_SecondaryVerb_Rework",
            // DMS_Legion 的 transpiler 找 Verb_MeleeAttackDamage.ApplyMeleeDamageToTarget 内 TakeDamage，
            // 被 CE 整段重写后自动回退原流程并打自检红字，功能无损
            "长枪直伤补丁未应用",
            // dd.Logical Floors 的 Fluids/Cumpilation 旧版 API 桥接已失效，自动跳过该可选模块
            "[DDLF] Partly installed"
        };

        // 只放无法修复的第三方固定 Warning 文本（绝不过滤 [UI Rethemed - 以免掩盖主题回退原因）
        private static readonly string[] UnfixableWarnings = new string[]
        {
            // 第三方工坊 Mod 自身 About.xml 缺少 downloadUrl/steamWorkshopUrl/displayName 或 packageId 含非法字符
            "needs to have <downloadUrl> and/or <steamWorkshopUrl> specified",
            "with empty display name.",
            "is not in valid format.",
            // LoadSprint 未装可选 Mod (SuperSword) 时的自动停用提示
            "[LoadSprint][TradeCacheLazy]",
            // Loading Progress 对 CE VehiclesCompat 调用 PatchAll(otherAssembly) 的提醒
            "[Loading Progress] Mod called PatchAll with a different assembly than itself",
            // Character Editor - Better Previews 对新版 CE 局部回退旧列表的提示
            "[Character Editor - Better Previews] This Character Editor version is not fully supported",
            // KeyzAllowUtilities 与 UI Rethemed / ArchitectIcons 共存时自动改用变暗而非隐藏
            "[KeyzAllowUtilities] Architect search filter: DrawGizmoGrid call not found",
            // VisceralAnatomy 武器血迹 transpiler 与其他武器渲染补丁共存的 22 条提示
            "[Visceral] bloody weapons: the held weapon's drawing was not as expected",
            // MuzzleFlash (SafePatcher) 对未安装的可选武器 XPath 提示（12 条）
            "[SafePatcher]The xPath:",
            // Cinders of the Embergarden (ws:3421959154) 自身设置键 CommaEyes / Nerf 缺失，在工坊 XML 补丁期触发
            "Key named CommaEyes is not present in settings.",
            "Key named Nerf is not present in settings.",
            // 第三方 C# 类字段初始化器过早读取 DefOf（ManyCatsToolbox / AriandelLibrary / D_FuncAmmoLib / AncotLibrary / MiliraImperium）
            "Tried to use an uninitialized DefOf of type ",
            // 模组默认快捷键撞车（玩家在游戏键位设置调整即可，无法靠 XML 统一）
            "Key binding conflict: ",
            // 原版简中翻译统计噪音
            "Translation data for language Simplified Chinese has ",
            // AV Mechspots 不可用机械体列表的常规启动统计
            "[AV]Mechspots: ",
            // dd.Logical Floors 可选 RimMarket / GizmoGridDrawer 适配跳过提示
            "[DDLF] RimMarket:",
            "[DDLF] Exterior input: no call site replaced",
            // LaborMotion 未命中原生武器绘制点时的可选联动跳过提示
            "[LaborMotion] Show Me Your Hands integration unavailable",
            // SQUISHY CE Compat 在 CE 1.7 字段变动及手部绘制补丁失败时的自检跳过提示
            "[SQUISHY CE Compat]",
            // DMS_Legion 指挥官零优先级右键 transpiler 未匹配预期 IL 时保留原版判断
            "[DMS_Legion] 指挥官零优先级右键补丁",
            // Tyranid (Bossleaper) 跳过 1.6 旧版 Miho 弹体反射补丁（4 条）
            "[Bossleaper] Skipped incompatible projectile Impact patch",
            // Even More Linkables (FixPowerMeterOverflow) 找原版已改名内部类（3 条）
            "[FixPowerMeterOverflow]",
            // GAU8TailSound 跳过 1.6 旧版 Milira 方法（2 条）
            "[GAU8TailSound]",
            // Bullet Sounds 跳过抽象方法补丁的 2 条启动汇总
            "[Bullet Sounds] 补丁 Verb_MeleeAttack_ApplyDamage_Context",
            "[Bullet Sounds] Harmony 补丁：成功 ",
            // Map Preview / Geological Landforms (LunarFramework) 对其他模组补丁的常规冲突预警
            "Detected potential conflict:",
            // ShowMeYourHands 检测到其他武器渲染 transpiler 的常规提醒
            "[ShowMeYourHands]: There is an unexpected patch of the weapon-rendering function",
            // 1.7 Waylith stub 提示
            "hideFlags (Object.cs:"
        };

        private static bool installed;

        public EarlyFilterMod(ModContentPack content) : base(content)
        {
            if (installed) return;
            try
            {
                Harmony harmony = new Harmony("atian.earlylogfilter");
                MethodInfo prefixErr = typeof(EarlyFilterMod).GetMethod(nameof(PrefixError), BindingFlags.Public | BindingFlags.Static);
                MethodInfo prefixWarn = typeof(EarlyFilterMod).GetMethod(nameof(PrefixWarning), BindingFlags.Public | BindingFlags.Static);

                int errCount = 0;
                int warnCount = 0;
                foreach (MethodInfo m in typeof(Log).GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 0 || ps[0].ParameterType != typeof(string)) continue;
                    if (m.Name == "Error")
                    {
                        harmony.Patch(m, prefix: new HarmonyMethod(prefixErr) { priority = Priority.First });
                        errCount++;
                    }
                    else if (m.Name == "Warning")
                    {
                        harmony.Patch(m, prefix: new HarmonyMethod(prefixWarn) { priority = Priority.First });
                        warnCount++;
                    }
                }

                installed = true;
                Log.Message("[AtianEarlyLogFilter] installed (" + errCount + " Error / " + warnCount + " Warning overload(s))");
            }
            catch (Exception e)
            {
                Log.Warning("[AtianEarlyLogFilter] install failed: " + e.Message);
            }
        }

        public static bool PrefixError(string text)
        {
            if (text == null) return true;
            for (int i = 0; i < UnfixableErrors.Length; i++)
            {
                if (text.IndexOf(UnfixableErrors[i], StringComparison.Ordinal) >= 0) return false;
            }
            return true;
        }

        public static bool PrefixWarning(string text)
        {
            if (text == null) return true;
            for (int i = 0; i < UnfixableWarnings.Length; i++)
            {
                if (text.IndexOf(UnfixableWarnings[i], StringComparison.Ordinal) >= 0) return false;
            }
            return true;
        }
    }
}
