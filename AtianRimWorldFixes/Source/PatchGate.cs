using System;
using System.Collections.Generic;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 一组 XML 补丁的元信息：用于设置界面显示「检测结果」，并允许玩家在设置里关掉整组。
    /// 「模组不存在就跳过」由 LoadFolders.xml 的 IfModActive 目录条件加载实现（本类只负责显示）。
    /// </summary>
    public sealed class PatchGroup
    {
        public string Id;
        public string Label;
        public string[] RequiredMods;
        public string[] Files;
        /// <summary>true = RequiredMods 任一启用即可（同文件服务多个模组时用）。</summary>
        public bool AnyActive;

        public bool ModsActive()
        {
            if (RequiredMods == null || RequiredMods.Length == 0) return true;
            for (int i = 0; i < RequiredMods.Length; i++)
            {
                if (ModsConfig.IsActive(RequiredMods[i]))
                {
                    if (AnyActive) return true;
                }
                else if (!AnyActive)
                {
                    return false;
                }
            }
            return !AnyActive ? true : false;
        }

        public string ModList()
        {
            return (RequiredMods == null || RequiredMods.Length == 0) ? "（无）" : string.Join(", ", RequiredMods);
        }

        /// <summary>某组是否被玩家在设置里关掉（关闭后需重启才生效，因为补丁只在加载时跑一次）。</summary>
        public bool DisabledInSettings
        {
            get
            {
                RwFixesSettings s = RwFixes_Mod.SettingsRef;
                return s != null && s.IsPatchGroupDisabled(Id);
            }
        }
    }

    public static class PatchGate
    {
        private static List<PatchGroup> groups;

        public static List<PatchGroup> Groups
        {
            get
            {
                if (groups == null) groups = Build();
                return groups;
            }
        }

        private static List<PatchGroup> Build()
        {
            List<PatchGroup> l = new List<PatchGroup>();
            l.Add(new PatchGroup { Id = "ufhi", Label = "联合重工 / 联合重工 CE 补丁（PA-22、巨蟒、快子光矛、同轴副炮弹）", RequiredMods = new string[] { "KindSeal.LOL" }, Files = new string[] { "UFHI_CE_Fixes.xml", "UFHI_MupaCE.xml" } });
            l.Add(new PatchGroup { Id = "mugirl", Label = "雪牛娘（原种族武器 CE 化）", RequiredMods = new string[] { "HAR.MugirlRace" }, Files = new string[] { "MugirlCE/Core/Mugirl_Weapons_CE.xml", "MugirlCE/Core/Mugirl_Missing.xml" } });
            l.Add(new PatchGroup { Id = "ssc", Label = "星怒工艺（纳米武器 / 堕落维持装置 / 恶堕战衣）", RequiredMods = new string[] { "rjw.sexslavecraft.TieJinVer" }, Files = new string[] { "SexSlaveCraftCE/SSC_Weapons_CE.xml", "SexSlaveCraftCE/SSC_Apparel_CE.xml" } });
            l.Add(new PatchGroup { Id = "yuran", Label = "Yuran 种族（武器 CE 化 + 非法 comp 清理）", RequiredMods = new string[] { "rooandgloomy.yuranracemod" }, Files = new string[] { "YuranCE/ThingDefs_Weapon/*.xml" } });
            l.Add(new PatchGroup { Id = "koelime", Label = "Koelime 种族（服装 mm 装甲）", RequiredMods = new string[] { "draconis.koelime" }, Files = new string[] { "KoelimeCE/Koelime_CE_Armor.xml" } });
            // 同一份 NewModCompat.xml 服务四个模组，合并成一个开关（原来四个重复条目）
            l.Add(new PatchGroup
            {
                Id = "newmodcompat",
                Label = "NewModCompat：VFE-Power 电池阴影 / Progression 车库·船库 / 垃圾车 / Navistar 成本",
                RequiredMods = new string[] { "vanillaexpanded.vfepower", "ferny.progressionvehicles", "ferny.progressionwaste", "Killerbot.NavistarMaxxPro" },
                Files = new string[] { "NewModCompat.xml" },
                AnyActive = true
            });            // Fixes.xml 同时服务 Milira 与 Yuran（萨姆莱机枪 comp 清理、导弹塔 forcedMiss）：合并为一个开关
            l.Add(new PatchGroup
            {
                Id = "fixesxml",
                Label = "Fixes.xml：Milira 导弹塔 forcedMiss / Yuran 萨姆莱机枪非法 comp",
                RequiredMods = new string[] { "ancot.milirarace", "rooandgloomy.yuranracemod" },
                Files = new string[] { "Fixes.xml" },
                AnyActive = true
            });
            l.Add(new PatchGroup { Id = "ffr", Label = "消防炮塔 FFR（补 damageAmountBase，灭火才生效）", RequiredMods = new string[] { "Kindseal.FFR" }, Files = new string[] { "Conditional/FFR/Patches/FFR_Firefigher.xml" } });
            l.Add(new PatchGroup { Id = "ffrce", Label = "消防炮塔 FFR（CE 化：弹药集 / CE 弹丸 / 炮塔与枪）", RequiredMods = new string[] { "Kindseal.FFR", "ceteam.combatextended" }, Files = new string[] { "Conditional/FFRCE/Defs/FFR_Firefigher_CE.xml", "Conditional/FFRCE/Patches/FFR_Firefigher_CE.xml" } });
            l.Add(new PatchGroup { Id = "ceammorecipe", Label = "CE 弹药配方修正（RK 龙弹 / Miho 导弹 / USAC 贫铀弹）", RequiredMods = new string[] { "ceteam.combatextended" }, Files = new string[] { "1.7/Patches/CEAmmoRecipeFix.xml" } });
            l.Add(new PatchGroup { Id = "bramblebliss", Label = "无限精液工坊 Bramblebliss 缺失贴图重定向", RequiredMods = new string[] { "worldie.unlimitedcumworks" }, Files = new string[] { "1.7/Patches/BrambleblissTexFix.xml" } });
            l.Add(new PatchGroup { Id = "yuranint", Label = "Yuran 蛇巫女 growthAges 浮点转整数修正（消除 37 条警告）", RequiredMods = new string[] { "rooandgloomy.yuranracemod" }, Files = new string[] { "1.7/Patches/YuranIntFix.xml" } });
            l.Add(new PatchGroup { Id = "dlibguidance", Label = "SRC 智能弹药过时 KeepTracking 迁移为 GuidanceMode", RequiredMods = new string[] { "src.core.markeazzyh", "dws.functionalammunition.library" }, Files = new string[] { "1.7/Patches/DlibGuidanceFix.xml" } });
            l.Add(new PatchGroup { Id = "taotieint", Label = "CeleTech 饕餮 ScatterRadius 浮点转整数修正", RequiredMods = new string[] { "tot.celetech.mkiii" }, Files = new string[] { "1.7/Patches/TaoTieIntFix.xml" } });
            l.Add(new PatchGroup { Id = "argusmask", Label = "SRC Argus 机甲遮罩文件名空格补齐（Argus_east.png）", RequiredMods = new string[] { "src.core.markeazzyh" }, Files = new string[] { "Textures/Mech/Argus/Mask/Argus_east.png" } });
            return l;
        }

        public static PatchGroup Get(string id)
        {
            List<PatchGroup> all = Groups;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id) return all[i];
            }
            return null;
        }
    }
}
