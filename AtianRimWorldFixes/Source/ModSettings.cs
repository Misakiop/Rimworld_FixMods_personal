using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RwFixes
{
    public class RwFixesSettings : ModSettings
    {
        public bool disableMechMasturbation = false;

        // 默认（true）＝平衡档：启动时把 XML 里的高数值改成较温和的一套。
        // false ＝保留 XML 原值（高数值档）。切换需要重启。
        public bool balancedCeValues = true;

        // true（默认）= 移除「性奴之锁链」对意识/语言/操作的负向能力偏移
        public bool removeChainDebuffs = true;

        // 只记录被关掉的对象（缺省=启用）
        public List<string> disabledGuards = new List<string>();
        public List<string> disabledPatchGroups = new List<string>();

        // 排障用：记录每个模组的 defs / patches 加载耗时（默认关闭，打完数据可关掉）
        public bool profileLoading = false;

        // ---------- 界面状态（不存档） ----------
        private readonly Dictionary<string, bool> folds = new Dictionary<string, bool>();
        private string search = string.Empty;
        private Vector2 scroll = Vector2.zero;

        public bool IsGuardDisabled(string id)
        {
            return disabledGuards != null && disabledGuards.Contains(id);
        }

        public void SetGuardEnabled(string id, bool enabled)
        {
            if (disabledGuards == null) disabledGuards = new List<string>();
            bool off = disabledGuards.Contains(id);
            if (enabled && off) disabledGuards.Remove(id);
            else if (!enabled && !off) disabledGuards.Add(id);
        }

        public bool IsPatchGroupDisabled(string id)
        {
            return disabledPatchGroups != null && disabledPatchGroups.Contains(id);
        }

        public void SetPatchGroupEnabled(string id, bool enabled)
        {
            if (disabledPatchGroups == null) disabledPatchGroups = new List<string>();
            bool off = disabledPatchGroups.Contains(id);
            if (enabled && off) disabledPatchGroups.Remove(id);
            else if (!enabled && !off) disabledPatchGroups.Add(id);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<bool>(ref disableMechMasturbation, "disableMechMasturbation", false);
            Scribe_Values.Look<bool>(ref balancedCeValues, "balancedCeValues", true);
            Scribe_Values.Look<bool>(ref removeChainDebuffs, "removeChainDebuffs", true);
            Scribe_Values.Look<bool>(ref profileLoading, "profileLoading", false);
            Scribe_Collections.Look(ref disabledGuards, "disabledGuards", LookMode.Value);
            if (disabledGuards == null) disabledGuards = new List<string>();
            Scribe_Collections.Look(ref disabledPatchGroups, "disabledPatchGroups", LookMode.Value);
            if (disabledPatchGroups == null) disabledPatchGroups = new List<string>();
        }

        // ================= 界面 =================

        private const string OwnMod = "本体";
        private const float HeaderHeight = 74f;

        private bool Fold(string key, bool defaultOpen)
        {
            if (!folds.ContainsKey(key)) folds[key] = defaultOpen;
            return folds[key];
        }

        private bool Match(string text)
        {
            if (string.IsNullOrEmpty(search)) return true;
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public void DoWindowContents(Rect inRect)
        {
            DrawHeader(new Rect(0f, 0f, inRect.width, HeaderHeight));

            Rect body = new Rect(0f, HeaderHeight + 4f, inRect.width, inRect.height - HeaderHeight - 4f);
            float contentHeight = Mathf.Max(body.height, EstimateHeight());
            Rect view = new Rect(0f, 0f, body.width - 22f, contentHeight);

            Widgets.BeginScrollView(body, ref scroll, view);
            Listing_Standard l = new Listing_Standard();
            l.Begin(view);

            DrawMountedSection(l);
            DrawSkippedSection(l);
            DrawGeneralSection(l);
            DrawOwnGuards(l);
            DrawModSections(l);
            DrawPatchGroups(l);

            l.End();
            Widgets.EndScrollView();
        }

        /// <summary>顶部：数量 + 搜索框（右上角）。</summary>
        private void DrawHeader(Rect r)
        {
            Widgets.DrawMenuSection(r);

            List<GuardEntry> entries = GuardRegistry.Entries;
            int mounted = 0, skipped = 0, absent = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                GuardEntry e = entries[i];
                if (e.Enabled) mounted++;
                else if (e.Skipped) skipped++;
                else if (!e.Detected) absent++;
            }

            Rect line1 = new Rect(r.x + 14f, r.y + 10f, r.width - 280f, 24f);
            GUI.color = new Color(0.86f, 0.93f, 1f);
            Widgets.Label(line1, "已挂载 " + mounted + " 个修复补丁");
            GUI.color = Color.white;

            Rect line2 = new Rect(r.x + 14f, r.y + 34f, r.width - 280f, 22f);
            GUI.color = skipped > 0 ? new Color(0.75f, 0.95f, 0.75f) : new Color(0.62f, 0.62f, 0.62f);
            Widgets.Label(line2, skipped > 0
                ? "模组已修复、补丁已跳过：" + skipped + " 个（展开查看）"
                : "模组已修复、补丁已跳过：0 个");
            GUI.color = Color.white;

            if (absent > 0)
            {
                Rect line3 = new Rect(r.x + 14f, r.y + 54f, r.width - 280f, 18f);
                GUI.color = new Color(0.62f, 0.62f, 0.62f);
                Widgets.Label(line3, "未启用模组、因此未挂载的补丁：" + absent + " 个");
                GUI.color = Color.white;
            }

            float boxW = 210f;
            Rect label = new Rect(r.xMax - boxW - 70f, r.y + 14f, 66f, 24f);
            GUI.color = new Color(0.72f, 0.82f, 0.95f);
            Widgets.Label(label, "搜索：");
            GUI.color = Color.white;
            Rect box = new Rect(r.xMax - boxW - 12f, r.y + 12f, boxW, 26f);
            search = Widgets.TextField(box, search);
            if (!string.IsNullOrEmpty(search))
            {
                Rect clear = new Rect(box.xMax + 2f, box.y + 2f, 22f, 22f);
                if (Widgets.ButtonText(clear, "×")) search = string.Empty;
            }
        }

        private float EstimateHeight()
        {
            return 240f + GuardRegistry.Entries.Count * 30f + PatchGate.Groups.Count * 30f;
        }

        private bool Section(Listing_Standard l, string key, string title, bool defaultOpen)
        {
            bool open = search.Length > 0 ? true : Fold(key, defaultOpen);
            Rect r = l.GetRect(26f);
            if (Widgets.ButtonText(r, (open ? "▼  " : "▶  ") + title))
            {
                folds[key] = !open;
                open = !open;
            }
            return open;
        }

        // ---------- 一、已挂载名单 ----------
        private void DrawMountedSection(Listing_Standard l)
        {
            List<GuardEntry> entries = GuardRegistry.Entries;
            List<string> names = new List<string>();
            List<string> mods = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (!entries[i].Enabled) continue;
                names.Add(entries[i].Label);
                if (!mods.Contains(entries[i].Requires)) mods.Add(entries[i].Requires);
            }

            l.Gap(2f);
            if (!Section(l, "mounted", "已挂载的补丁（" + names.Count + " 个 · " + mods.Count + " 个模组）", false)) return;
            if (names.Count == 0)
            {
                l.Label("  本次没有挂载任何补丁。");
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                GuardEntry e = entries[i];
                if (!e.Enabled) continue;
                if (!Match(e.Label) && !Match(e.Requires)) continue;
                l.Label("   · " + e.Label + "   —   " + e.Requires);
            }
        }

        // ---------- 二、模组已修复、补丁已跳过 ----------
        private void DrawSkippedSection(Listing_Standard l)
        {
            List<GuardEntry> entries = GuardRegistry.Entries;
            List<string> lines = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                GuardEntry e = entries[i];
                if (!e.Skipped) continue;
                string problem = (e.Problem != null && e.Problem.Length > 0) ? e.Problem : e.Label;
                lines.Add("《" + e.Requires + " 已修复 " + problem + "，相关修复补丁已跳过》");
            }

            l.Gap(2f);
            if (!Section(l, "skipped", "模组已修复、补丁已跳过（" + lines.Count + " 个）", lines.Count > 0)) return;
            if (lines.Count == 0)
            {
                GUI.color = new Color(0.62f, 0.62f, 0.62f);
                l.Label("  本次没有被跳过的补丁：没有检测到「模组已自己修好」的情况。");
                GUI.color = Color.white;
                return;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                if (!Match(lines[i])) continue;
                GUI.color = new Color(0.75f, 0.95f, 0.75f);
                l.Label("   " + lines[i]);
                GUI.color = Color.white;
            }
        }

        // ---------- 三、常规 ----------
        private void DrawGeneralSection(Listing_Standard l)
        {
            l.Gap(6f);
            if (!Section(l, "general", "常规 · 玩法与数值", true)) return;

            l.CheckboxLabeled("   禁止殖民者利用机械体自慰（ElToro 机性恋）", ref disableMechMasturbation,
                "勾选后，殖民者不会把友好机械体当成自慰对象；机械体主动发起的互动不受影响。");
            l.Gap(2f);

            bool beforeCe = balancedCeValues;
            l.CheckboxLabeled("   CE 数值使用「平衡档」（推荐）", ref balancedCeValues,
                "勾选（默认）＝较温和的一套穿甲/护甲数值；取消＝保留模组原本的高数值档。切换后需重启游戏。");
            l.Gap(2f);

            bool beforeChain = removeChainDebuffs;
            l.CheckboxLabeled("   移除「性奴之锁链」的负面能力（意识/语言/操作）", ref removeChainDebuffs,
                "勾选（默认）＝把前两个阶段的负向偏移归零。切换立即生效。");
            if (beforeChain != removeChainDebuffs) ChainTweak.Apply();

            if (beforeCe != balancedCeValues)
            {
                GUI.color = new Color(1f, 0.85f, 0.5f);
                l.Label("   CE 数值档位已改变，重启游戏后生效。");
                GUI.color = Color.white;
            }

            l.Gap(2f);
            l.CheckboxLabeled("   记录加载耗时（排障用）", ref profileLoading,
                "勾选后，本次启动会统计每个模组的 Defs 解析与 Patches 执行耗时，加载结束时在日志里输出前 15 名。"
                + "平时可以关掉，重启后生效。");
        }

        // ---------- 四、本体修复 ----------
        private void DrawOwnGuards(Listing_Standard l)
        {
            List<GuardEntry> entries = GuardRegistry.Entries;
            List<GuardEntry> own = new List<GuardEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Requires == OwnMod) own.Add(entries[i]);
            }
            if (own.Count == 0) return;

            l.Gap(6f);
            if (!Section(l, "own", "本体修复（" + own.Count + " 项 · 不依赖第三方模组）", true)) return;
            for (int i = 0; i < own.Count; i++)
            {
                if (!Match(own[i].Label)) continue;
                DrawGuard(l, own[i]);
            }
        }

        // ---------- 五、按模组分类 ----------
        private void DrawModSections(Listing_Standard l)
        {
            List<GuardEntry> entries = GuardRegistry.Entries;

            List<string> keys = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                GuardEntry e = entries[i];
                if (e.Requires == OwnMod) continue;
                if (!e.Detected) continue;              // 模组没启用就不出现开关
                if (!keys.Contains(e.Requires)) keys.Add(e.Requires);
            }
            if (keys.Count == 0) return;

            l.Gap(8f);
            GUI.color = new Color(0.72f, 0.82f, 0.95f);
            l.Label("第三方模组适配（按模组折叠 · 只列出已启用的模组）");
            GUI.color = Color.white;

            for (int k = 0; k < keys.Count; k++)
            {
                string key = keys[k];
                int total = 0, on = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    GuardEntry e = entries[i];
                    if (e.Requires != key || !e.Detected) continue;
                    total++;
                    if (e.Enabled) on++;
                }
                if (!Match(key))
                {
                    bool anyMatch = false;
                    for (int i = 0; i < entries.Count; i++)
                    {
                        GuardEntry e = entries[i];
                        if (e.Requires == key && e.Detected && Match(e.Label)) { anyMatch = true; break; }
                    }
                    if (!anyMatch) continue;
                }

                l.Gap(2f);
                string title = key + "    " + on + "/" + total + " 已启用";
                if (!Section(l, "mod:" + key, title, false)) continue;

                for (int i = 0; i < entries.Count; i++)
                {
                    GuardEntry e = entries[i];
                    if (e.Requires != key || !e.Detected) continue;
                    if (!Match(e.Label)) continue;
                    DrawGuard(l, e);
                }
            }
        }

        // ---------- 六、XML 补丁组 ----------
        private void DrawPatchGroups(Listing_Standard l)
        {
            List<PatchGroup> groups = PatchGate.Groups;
            List<string> absent = new List<string>();
            List<PatchGroup> active = new List<PatchGroup>();
            for (int i = 0; i < groups.Count; i++)
            {
                PatchGroup g = groups[i];
                bool ok = false;
                try { ok = g.ModsActive(); } catch { ok = false; }
                if (ok) active.Add(g);
                else if (Match(g.Label) || Match(g.ModList())) absent.Add(g.Label);
            }
            if (active.Count == 0 && absent.Count == 0) return;

            l.Gap(8f);
            GUI.color = new Color(0.72f, 0.82f, 0.95f);
            l.Label("XML 兼容补丁（整组开关 · 对应模组未启用时自动跳过）");
            GUI.color = Color.white;

            if (!Section(l, "groups", "补丁组（" + active.Count + " 组可用 / " + groups.Count + " 组）", true)) return;

            for (int i = 0; i < active.Count; i++)
            {
                PatchGroup g = active[i];
                if (!Match(g.Label) && !Match(g.ModList())) continue;
                bool on = !IsPatchGroupDisabled(g.Id);
                bool now = on;
                l.CheckboxLabeled("   " + g.Label, ref now,
                    "依赖：" + g.ModList() + "\n取消勾选后，下次启动不再应用这组补丁。");
                if (now != on) SetPatchGroupEnabled(g.Id, now);
            }

            if (absent.Count > 0)
            {
                l.Gap(4f);
                GUI.color = new Color(0.62f, 0.62f, 0.62f);
                l.Label("   对应模组未启用、已自动跳过：" + string.Join("、", absent.ToArray()));
                GUI.color = Color.white;
            }
        }

        private void DrawGuard(Listing_Standard l, GuardEntry e)
        {
            string state;
            Color c = Color.white;
            if (!e.Detected) { state = "未启用"; c = new Color(0.62f, 0.62f, 0.62f); }
            else if (e.Enabled) { state = "已挂载"; c = new Color(0.7f, 0.95f, 0.7f); }
            else if (e.Skipped) { state = "模组已修复"; c = new Color(0.75f, 0.9f, 1f); }
            else state = (e.Note != null) ? e.Note : "已关闭";

            bool on = e.Detected && !e.Skipped && !IsGuardDisabled(e.Id);
            bool now = on;
            GUI.color = c;
            l.CheckboxLabeled("   " + e.Label + "    [" + state + "]", ref now,
                e.Skipped ? "该模组已自己修好这个问题，补丁已自动跳过。" : null);
            GUI.color = Color.white;

            if (now != on && !e.Skipped)
            {
                SetGuardEnabled(e.Id, now);
                if (now) GuardRegistry.ApplyOne(e);
                else e.Enabled = false;
            }
        }
    }
}
