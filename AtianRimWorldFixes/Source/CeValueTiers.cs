using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// CE 数值档位。XML 里写的是较高的一套数值（历史默认）；
    /// 现在的默认是「平衡档」：启动加载完成后把这批数值改到温和档。
    /// 玩家在设置里取消「平衡档」时不动 XML，即保留原始高数值。
    /// 之所以做成代码覆盖而不是两套 XML：补丁只能应用一次，切换档位需要重启才生效。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class CeValueTiers
    {
        static CeValueTiers()
        {
            try
            {
                Apply();
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] CE value tier apply failed: " + e);
            }
        }

        public static void Apply()
        {
            if (RwFixes_Mod.SettingsRef == null || !RwFixes_Mod.SettingsRef.balancedCeValues)
            {
                Log.Message("[RW_Fixes] CE 数值：保留模组原始高数值档");
                return;
            }

            int changed = 0;

            // ---- Koelime 五件服装 ----
            changed += Armor("Koelime_Apparel_Cheongsam", 7f, 14f, 4f);
            changed += Armor("Koelime_Apparel_WesternStyleDress", 2.5f, 5f, 2f);
            changed += Armor("Koelime_Apparel_SilverHeadwear", 2f, 4f, 1.5f);
            changed += Armor("Koelime_Apparel_GoldHeadwear", 3.5f, 7f, 2.5f);
            changed += Armor("Koelime_Apparel_Pajamas", 0.6f, 1.2f, 0.4f);

            // ---- 星怒工艺两件服装 ----
            changed += Armor("Apparel_EFOutfit", 13f, 26f, 9f);
            changed += Armor("Apparel_BulletproofSuit", 3f, 6f, 2f);

            // ---- 星怒工艺弹丸 AP（伤害不变，只是穿甲档位） ----
            changed += Projectile("Bullet_SSC_PnaDart_CE", 4f, 2f);
            changed += Projectile("Bullet_SSC_PnaBolt_CE", 8f, 3f);
            changed += Projectile("Bullet_SSC_PnaRepeaterNeedle_CE", 10f, 4f);
            changed += Projectile("Bullet_SSC_PnaRifleNeedle_CE", 14f, 5f);
            changed += Projectile("Bullet_SSC_PnaPulse_CE", 18f, 6f);
            changed += Projectile("Bullet_SSC_PnaProjection_CE", 27f, 8f);

            // ---- 星怒工艺近战 tool（power / AP 锐 / AP 钝） ----
            changed += Tool(0, "SSC_Weapon_PnaShortWhip", 6f, 4f, 4f);
            changed += Tool(0, "SSC_Weapon_PnaSpikeStaff", 9f, 9f, 4f);
            changed += Tool(0, "SSC_Weapon_PnaSilkWhip", 2f, 20f, 3f);

            Log.Message("[RW_Fixes] CE 数值：平衡档 — 改写 " + changed + " 处数值（重启可切回高数值档）");
        }

        static ThingDef Def(string defName)
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        }

        static int Armor(string defName, float sharp, float blunt, float heat)
        {
            ThingDef def = Def(defName);
            if (def == null)
            {
                return 0;
            }
            int n = 0;
            if (SetStat(def, "ArmorRating_Sharp", sharp)) n++;
            if (SetStat(def, "ArmorRating_Blunt", blunt)) n++;
            if (SetStat(def, "ArmorRating_Heat", heat)) n++;
            return n;
        }

        static bool SetStat(ThingDef def, string statDefName, float value)
        {
            if (def.statBases == null)
            {
                return false;
            }
            StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(statDefName);
            if (stat == null)
            {
                return false;
            }
            for (int i = 0; i < def.statBases.Count; i++)
            {
                if (def.statBases[i] != null && def.statBases[i].stat == stat)
                {
                    def.statBases[i].value = value;
                    return true;
                }
            }
            def.statBases.Add(new StatModifier { stat = stat, value = value });
            return true;
        }

        static int Projectile(string defName, float apSharp, float apBlunt)
        {
            ThingDef def = Def(defName);
            if (def == null || def.projectile == null)
            {
                return 0;
            }
            int n = 0;
            if (SetMember(def.projectile, "armorPenetrationSharp", apSharp)) n++;
            if (SetMember(def.projectile, "armorPenetrationBlunt", apBlunt)) n++;
            return n;
        }

        static int Tool(int index, string defName, float power, float apSharp, float apBlunt)
        {
            ThingDef def = Def(defName);
            if (def == null || def.tools == null || def.tools.Count <= index)
            {
                return 0;
            }
            object tool = def.tools[index];
            int n = 0;
            if (SetMember(tool, "power", power)) n++;
            if (SetMember(tool, "armorPenetrationSharp", apSharp)) n++;
            if (SetMember(tool, "armorPenetrationBlunt", apBlunt)) n++;
            return n;
        }

        /// <summary>写字段或属性：CE 的 ToolCE / ProjectilePropertiesCE 用字段，原版 ProjectileProperties 用属性。</summary>
        static bool SetMember(object obj, string name, float value)
        {
            if (obj == null)
            {
                return false;
            }
            Type t = obj.GetType();
            FieldInfo f = AccessTools.Field(t, name);
            if (f != null)
            {
                f.SetValue(obj, value);
                return true;
            }
            PropertyInfo p = AccessTools.Property(t, name);
            if (p != null && p.CanWrite)
            {
                p.SetValue(obj, value, null);
                return true;
            }
            return false;
        }
    }
}
