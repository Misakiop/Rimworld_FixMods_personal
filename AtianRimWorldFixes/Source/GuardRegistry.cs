using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 所有修复补丁的统一登记处：
    /// 1) 只有探测到对应模组（目标类型存在）才安装，模组被删掉后不会有空补丁；
    /// 2) 每个补丁在模组设置里有一个开关 + 本次启动的检测结果。
    /// </summary>
    public sealed class GuardEntry
    {
        public string Id;          // 设置里的持久化 key
        public string Label;       // 中文显示名
        public string Requires;    // 依赖说明（"框架内建" / "Combat Extended" …）
        public Func<bool> Detect;  // 探测：目标模组是否在运行
        public Action Install;     // 真正的安装动作

        /// <summary>该补丁要解决的问题（用于「模组已修复」文案）。空则用 Label。</summary>
        public string Problem;

        /// <summary>返回非空 = 模组本体已经修好 / 问题已不存在，本次跳过，返回值是证据说明。</summary>
        public Func<string> UpstreamFixed;

        public bool Detected;      // 本次启动的探测结果
        public bool Enabled;       // 本次启动是否真的装了
        public bool Skipped;       // 本次启动因「模组已修复」跳过
        public string SkipReason;  // 跳过的证据
        public string Note;        // 未安装原因
    }

    public static class GuardRegistry
    {
        private static List<GuardEntry> entries;

        public static List<GuardEntry> Entries
        {
            get
            {
                if (entries == null) entries = Build();
                return entries;
            }
        }

        private static Func<bool> TypeProbe(string typeName)
        {
            return delegate { return AccessTools.TypeByName(typeName) != null; };
        }

        private static Func<bool> Always()
        {
            return delegate { return true; };
        }

        private static void Add(List<GuardEntry> list, string id, string label, string requires,
            Func<bool> detect, Action install)
        {
            GuardEntry e = new GuardEntry();
            e.Id = id; e.Label = label; e.Requires = requires; e.Detect = detect; e.Install = install;
            list.Add(e);
        }

        private static List<GuardEntry> Build()
        {
            List<GuardEntry> list = new List<GuardEntry>();

            // ---- 不依赖第三方模组 ----
            Add(list, "backcompat", "读档早期机械族转换保护", "本体",
                Always(), BackCompatGuard.Install);
            Add(list, "shorthash", "重复短哈希重分配（读档）", "本体",
                Always(), ShortHashGuard.Install);
            Add(list, "stalejob", "清掉存档里失效的 think node 键", "本体",
                Always(), StaleJobGiverGuard.Install);
            Add(list, "namegen", "单一固定名字规则放行重名", "本体",
                Always(), NameGenGuard.Install);
            Add(list, "newborn", "新生儿不再因技能要求被拒", "本体",
                Always(), NewbornPawnGuard.Install);
            Add(list, "jobguards", "无地图 pawn 的 AI 保护", "本体",
                Always(), JobGuards.Install);
            Add(list, "killfeed", "击杀提示图标尺寸修正", "本体",
                Always(), KillFeedIconFix.Install);
            Add(list, "shadowdata", "有 shadowData 的 ThingDef 静态阴影高度归零", "本体",
                Always(), ShadowDataGuard.Install);
            Add(list, "bodycoverage", "BodyDef 子部位覆盖率微超 100% 自动等比归一", "本体",
                Always(), BodyCoverageGuard.Install);

            // ---- 需要对应模组 ----
            Add(list, "srm", "SRM 通讯台头像（缺 shader 时兜底）", "SRM / Star Ring Corporation",
                TypeProbe("SRM.Dialog_SRInteraction"), SrmGuard.Install);
            Add(list, "azweaponlib", "AzWeaponLib 能力追踪空 pawn 保护", "AzWeaponLib",
                TypeProbe("AzWeaponLib.Pawn_AbilityTracker"), AbilityGuard.Install);
            Add(list, "ufce", "UFCE 弹药口径说明（非游戏阶段跳过）", "UF 系列 CE Patch",
                TypeProbe("UFCE.Fixes.UFAmmoCaliberReadoutPatch"), AmmoReadoutGuard.Install);
            Add(list, "wtmce", "What's That Mod 的 CE 弹药说明改用 CE 1.7 接口", "What's That Mod",
                TypeProbe("WhatsThatMod.CE_Compat"), WtmCeGuard.Install);
            Add(list, "cebodytool", "Character Editor 体表分组列表的空 ModContentPack 保护", "Character Editor",
                TypeProbe("CharacterEditor.BodyTool"), CeBodyToolGuard.Install);
            Add(list, "rjwterminate", "月经怀孕时隐藏原版「终止妊娠」手术", "RJW 月经周期",
                TypeProbe("RJW_Menstruation.MenstruationUtility"), TerminatePregnancyGuard.Install);
            Add(list, "nmm", "NMM 迷恋对象引用保护", "Nudity Matters More",
                TypeProbe("NudityMattersMore.Fixation"), NmmFixationGuard.Install);
            Add(list, "srabeam", "SRA 光束目标放行（快子光矛）", "SRA / 联合重工",
                TypeProbe("SRA.Verb_SRAShootBeam"), BeamTargetGuard.Install);
            Add(list, "nbt", "NiceBillTab 近战 DPS 保护", "Nice Bill Tab",
                TypeProbe("NiceBillTab.StatRequestWorker"), NbtDpsGuard.Install);
            Add(list, "elteromech", "禁止殖民者对机械体自慰", "ElToro 机性恋",
                TypeProbe("ElToro_MAddon.ThinkNode_Chance_MAddonMCP"), MechMasturbationGuard.Install);
            Add(list, "cemelee", "CE 近战 DPS 不再打 Error", "Combat Extended",
                TypeProbe("CombatExtended.StatWorker_MeleeDamageAverage"), CeMeleeStatGuard.Install);
            Add(list, "cecropvertical", "CE 母树全透明贴图裁剪保护", "Combat Extended",
                TypeProbe("CombatExtended.Def_Extensions"), CeCropVerticalGuard.Install);
            Add(list, "cefiremodes", "CE 武器点射数>=连射数自动校正（消除开火模式警告）", "Combat Extended",
                TypeProbe("CombatExtended.CompFireModes"), CeFireModesGuard.Install);
            Add(list, "quietwondersfloor", "四季小细节×多层楼板×无尽地平线 越界查询保护", "四季小细节",
                QuietWondersFloorGuard.IsApplicable, QuietWondersFloorGuard.Install);
            Add(list, "realhitboxeszh", "CE 真实受击箱简中「左/右」部位识别修复", "CE 真实受击箱",
                TypeProbe("RealisticHitboxes.PartResolver"), RealHitboxesZhGuard.Install);
            Add(list, "sunlight", "Sun & Moon Beams 地图中心受阻时全图回退生成太阳光源", "Sun & Moon Beams",
                TypeProbe("SunAndMoonBeams.SunLightManager"), SunLightGuard.Install);
            Add(list, "rjwtraitgain", "RJW 特质变动空 pawn 警告静默", "RJW",
                TypeProbe("rjw.PATCH_TraitSet_GainTrait"), RjwTraitGainGuard.Install);
            // 从源头消除大批量良性 WARNING（不是靠 LogFilter 过滤，而是 patch
            // 产生警告的源头方法，让 Log.Warning 根本不被调用）。
            Add(list, "onaholeserialize", "RJW_Onahole 序列化器诊断警告静默", "RJW Onahole Extension",
                TypeProbe("RJW_Onahole.DefXmlSerializer"), OnaholeSerializeGuard.Install);
            Add(list, "staticctorcheck", "StaticConstructor 检查器警告静默", "本体",
                Always(), StaticConstructorCheckGuard.Install);
            Add(list, "oneautoscan", "One简中自动化扫描警告降级为消息", "One简中自动化",
                TypeProbe("RimTranslation.Runtime.SnapshotCoordinator"), OneAutoScanGuard.Install);
            Add(list, "rimiris", "RimIris 场景信号 tile 越界保护", "RimIris",
                TypeProbe("RimIris.WetnessGrid"), RimIrisGuard.Install);
            Add(list, "ltstail", "LTS 基因尾巴 postfix 异常兜底", "LTS Implants",
                TypeProbe("LTS_Implants.Gene_Active_Patch"), LtsTailGuard.Install);
            Add(list, "ssctrait", "性奴特质写入校验（SSC）", "RJW-SexSlaveCraft",
                TypeProbe("SexSlaveCraft.TraitUtility"), SscTraitGuard.Install);
            Add(list, "rjwfilth", "RJW 体液 postfix 空引用兜底", "RJW 月经周期",
                TypeProbe("RJW_Menstruation_Fluids.Patch_SexUtility_GetFilthAmount"), RjwFilthGuard.Install);
            Add(list, "mechage", "机械族年龄生成 300 次空转", "DMS 兼容 / Character Editor",
                TypeProbe("DMSCompatibility.CharacterEditorMechAge"), MechAgeGuard.Install);
            Add(list, "updatelog", "Vehicle Framework 更新日志正则保护", "Vehicle Framework",
                TypeProbe("UpdateLogTool.Listing_Rich"), UpdateLogGuard.Install);
            Add(list, "uirethemed", "UI Rethemed 主题不再被日志噪音打回原版", "UI Rethemed",
                TypeProbe("UIRethemed.Core.Failsafe"), UIRethemedGuard.Install);
            Add(list, "questtab", "UI Rethemed 任务页守卫", "UI Rethemed - Quests",
                TypeProbe("UIRethemed.Quests.QuestsTab"), QuestTabGuard.Install);
            Add(list, "rjwattraction", "RJW 吸引值（无地图 pawn）保护", "RJW",
                TypeProbe("rjw.Modules.Attraction.AttractionUtility"), RjwAttractionGuard.Install);
            Add(list, "wombcolor", "月经界面子宫图红滤镜修正", "RJW 月经周期",
                TypeProbe("RJW_Menstruation.Dialog_WombStatus"), WombColorGuard.Install);
            Add(list, "mvcf", "MVCF 无托管 verb 的空引用兜底", "MVCF / VEF",
                TypeProbe("MVCF.VerbManager"), MvcfVerbGuard.Install);
            Add(list, "alienrace", "AlienRace 重复 key 兜底", "Humanoid Alien Races",
                TypeProbe("AlienRace.ThingDef_AlienRace"), AlienRaceDictGuard.Install);

            return list;
        }

        /// <summary>
        /// 「模组本体已修复」表：装了该版本及以上的模组时，对应的补丁直接跳过，避免覆盖上游修复。
        /// 一行一个：{ 包名, 守护 id, 修好的版本, 问题描述 }。
        /// 版本比较按点分段数字进行（"1.6.3" &gt; "1.6"）；包名与版本都取 About.xml 的 packageId / modVersion。
        /// 目前没有可靠证据表明哪个上游版本修好了这些问题，所以表是空的 —— 但机制在，
        /// 拿到作者的更新说明后加一行即可，设置页会自动出现「已修复、已跳过」的条目。
        /// </summary>
        private static readonly object[][] UpstreamFixTable = new object[0][];

        private static string VersionOf(string packageId)
        {
            try
            {
                ModMetaData mod = ModLister.GetActiveModWithIdentifier(packageId, false);
                if (mod == null) return null;
                return mod.ModVersion;
            }
            catch
            {
                return null;
            }
        }

        private static bool VersionAtLeast(string have, string need)
        {
            if (string.IsNullOrEmpty(have) || string.IsNullOrEmpty(need)) return false;
            string[] a = have.Split(new char[] { '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
            string[] b = need.Split(new char[] { '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
            int n = Math.Max(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                int x = 0, y = 0;
                if (i < a.Length) int.TryParse(a[i], out x);
                if (i < b.Length) int.TryParse(b[i], out y);
                if (x != y) return x > y;
            }
            return true;
        }

        /// <summary>看这张表：该守护对应的模组是否已经自己修好了。</summary>
        private static string UpstreamFixEvidence(GuardEntry e)
        {
            for (int i = 0; i < UpstreamFixTable.Length; i++)
            {
                object[] row = UpstreamFixTable[i];
                if ((string)row[1] != e.Id) continue;
                string version = VersionOf((string)row[0]);
                if (version == null || !VersionAtLeast(version, (string)row[2])) continue;
                return (string)row[0] + " " + version;
            }
            if (e.UpstreamFixed != null)
            {
                try { return e.UpstreamFixed(); }
                catch { return null; }
            }
            return null;
        }

        /// <summary>按注册表安装：未检测到 → 跳过；模组已修好 → 跳过；被设置关掉 → 跳过。
        /// 成功只打一条汇总（数量 + 名称），警告/错误只留给真正的异常。</summary>
        public static void InstallAll()
        {
            RwFixesSettings settings = RwFixes_Mod.SettingsRef;
            List<string> mounted = new List<string>();
            List<string> skippedFixed = new List<string>();
            int skippedMissing = 0, skippedOff = 0, failed = 0;

            foreach (GuardEntry e in Entries)
            {
                try
                {
                    e.Detected = e.Detect();
                }
                catch (Exception ex)
                {
                    e.Detected = false;
                    e.Note = "探测异常: " + ex.Message;
                }

                if (!e.Detected)
                {
                    e.Note = "未启用（" + e.Requires + "）";
                    skippedMissing++;
                    continue;
                }

                string evidence = UpstreamFixEvidence(e);
                if (evidence != null)
                {
                    e.Skipped = true;
                    e.SkipReason = evidence;
                    e.Note = "模组已修复，已跳过";
                    skippedFixed.Add(e.Requires + "|" + (e.Problem ?? e.Label));
                    continue;
                }

                if (settings != null && settings.IsGuardDisabled(e.Id))
                {
                    e.Note = "已在设置里关闭";
                    skippedOff++;
                    continue;
                }

                try
                {
                    e.Install();
                    e.Enabled = true;
                    mounted.Add(e.Label);
                }
                catch (Exception ex)
                {
                    e.Note = "安装失败: " + ex.Message;
                    failed++;
                    Log.Error("[RW_Fixes] guard " + e.Id + " install failed: " + ex);
                }
            }

            LogSummary(mounted, skippedFixed, skippedOff, failed);
        }

        private static void LogSummary(List<string> mounted, List<string> skippedFixed, int skippedOff, int failed)
        {
            if (mounted.Count > 0)
            {
                // 一条就行；名字太长时按 6 个一行续行，只在游戏控制台可见（不进 Player.log）。
                const int perLine = 6;
                for (int i = 0; i < mounted.Count; i += perLine)
                {
                    int end = Math.Min(i + perLine, mounted.Count);
                    List<string> part = mounted.GetRange(i, end - i);
                    string head = (i == 0)
                        ? "[RW_Fixes] 已挂载 " + mounted.Count + " 个补丁："
                        : "[RW_Fixes] …以及：";
                    Log.Message(head + string.Join("、", part.ToArray()));
                }
            }
            else
            {
                Log.Message("[RW_Fixes] 已挂载 0 个补丁（没有检测到需要修复的模组）");
            }

            if (skippedFixed.Count > 0)
            {
                List<string> lines = new List<string>();
                foreach (string raw in skippedFixed)
                {
                    string[] kv = raw.Split('|');
                    lines.Add("《" + kv[0] + " 已修复 " + kv[1] + "，相关修复补丁已跳过》");
                }
                const int perLine = 3;
                for (int i = 0; i < lines.Count; i += perLine)
                {
                    int end = Math.Min(i + perLine, lines.Count);
                    List<string> part = lines.GetRange(i, end - i);
                    Log.Message("[RW_Fixes] 已跳过 " + skippedFixed.Count + " 个补丁：" + string.Join("；", part.ToArray()));
                }
            }

            if (skippedOff > 0)
            {
                Log.Message("[RW_Fixes] " + skippedOff + " 个补丁在设置里被关闭");
            }
            if (failed > 0)
            {
                Log.Warning("[RW_Fixes] " + failed + " 个补丁安装失败，详见上面的错误行");
            }
        }

        /// <summary>设置界面用：给某个补丁改名/改探测结果后重新安装它（运行中即时生效）。</summary>
        public static void ApplyOne(GuardEntry e)
        {
            if (e == null || !e.Detected || e.Enabled) return;
            try
            {
                e.Install();
                e.Enabled = true;
                e.Note = null;
            }
            catch (Exception ex)
            {
                e.Note = "安装失败: " + ex.Message;
            }
        }
    }
}
