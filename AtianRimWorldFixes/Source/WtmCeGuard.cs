using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    // What's That Mod 在 1.7 + CE 下拿不到弹药数据，根因有两层：
    //
    // 1) WTM 的 ModCore.DefWriter 只处理「有 description 的 def」（IL_0115: ldfld Def::description;
    //    brtrue）——而 CE 的 908 个 AmmoDef 里有 886 个根本没写 <description>，
    //    于是整块弹药说明（连「没有CE兼容性补丁」都不会出现）被直接跳过，看起来就是「空的」。
    //    处理：在 ModCore.WriteToDefs 之前，把缺 description 的 AmmoDef 补成它的 label。
    //
    // 2) WTM 自带的 CE 兼容（CE_Compat.GetProjectileReadout）把「弹药本体」交给
    //    CombatExtended.AmmoUtility.GetProjectileReadout，而 CE 1.7 的实现是
    //      props = ammoThingDef?.projectile as ProjectilePropertiesCE;
    //      if (props == null) { Log.Warning(...); return "CE_UnpatchedWeaponShort".Translate(); }
    //    AmmoDef 既没有覆写 projectile，ResolveReferences 也不把 detonateProjectile 拷进 projectile，
    //    所以永远拿到 null props。真正的弹丸在 AmmoSetDef.ammoTypes 的 AmmoLink.projectile 上
    //    （AmmoLink 字段：AmmoDef ammo; ThingDef projectile）。这里先解析出那个弹丸 def 再问 CE。
    public static class WtmCeGuard
    {
        private static MethodInfo ceReadout;
        private static bool ceSearched;
        private static string unpatchedSentinel;
        private static bool sentinelSearched;
        private static bool logged;

        public static void Install()
        {
            try
            {
                Type compat = AccessTools.TypeByName("WhatsThatMod.CE_Compat");
                if (compat == null)
                {
                    Log.Message("[RW_Fixes] What's That Mod CE_Compat not found, skip guard");
                    return;
                }

                MethodInfo target = AccessTools.Method(compat, "GetProjectileReadout", new Type[] { typeof(ThingDef) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] What's That Mod CE_Compat.GetProjectileReadout not found, skip guard");
                    return;
                }

                Harmony harmony = new Harmony("atian.rwfixes.wtmce");
                harmony.Patch(target, prefix: new HarmonyMethod(
                    typeof(WtmCeGuard).GetMethod("Prefix", BindingFlags.Public | BindingFlags.Static)));

                // WTM 会跳过没有 description 的 def；CE 弹药绝大多数没有 description。
                Type modCore = AccessTools.TypeByName("WhatsThatMod.ModCore");
                MethodInfo writeToDefs = modCore == null ? null : AccessTools.Method(modCore, "WriteToDefs", new Type[0]);
                if (writeToDefs != null)
                {
                    harmony.Patch(writeToDefs, prefix: new HarmonyMethod(
                        typeof(WtmCeGuard).GetMethod("EnsureAmmoDescriptions", BindingFlags.Public | BindingFlags.Static)));
                }
                else
                {
                    Log.Message("[RW_Fixes] What's That Mod ModCore.WriteToDefs not found; ammo without description stays hidden");
                }

                Log.Message("[RW_Fixes] What's That Mod CE ammo readout guard installed (via CE AmmoUtility, AmmoSet projectile aware)");
            }
            catch (Exception e)
            {
                Log.Error("[RW_Fixes] wtm ce guard init failed: " + e);
            }
        }

        // 前缀（void = 不改动原方法）。把 CE 弹药里缺失的 description 补成 label，
        // 这样 WTM 的 DefWriter 才会给它追加弹药数据块。
        public static void EnsureAmmoDescriptions()
        {
            try
            {
                Type ammoType = AccessTools.TypeByName("CombatExtended.AmmoDef");
                if (ammoType == null)
                {
                    return;
                }
                int filled = 0;
                int scanned = 0;
                foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    if (def == null || !ammoType.IsInstanceOfType(def))
                    {
                        continue;
                    }
                    scanned++;
                    if (!string.IsNullOrEmpty(def.description))
                    {
                        continue;
                    }
                    def.description = def.label;
                    filled++;
                }
                if (filled > 0)
                {
                    Log.Message("[RW_Fixes] What's That Mod: filled " + filled + " CE ammo description(s) so the ammo stats block can be written");
                }
                else
                {
                    Log.Message("[RW_Fixes] What's That Mod: WriteToDefs reached, but no CE ammo def needed a description (scanned " + scanned + ", filled 0)");
                }
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] wtm ce guard: description fill failed: " + e.Message);
            }
        }

        // false = 我们已经给出结果；true = 交回 WTM 原本的实现。
        public static bool Prefix(ThingDef __0, ref string __result)
        {
            ThingDef def = __0;
            if (def == null)
            {
                return true;
            }

            ThingDef readoutDef = PickReadoutDef(def);
            if (readoutDef == null)
            {
                // 没有 CE 弹丸属性：不要问 CE（它会打 null props 警告）。
                return true;
            }

            if (!ceSearched)
            {
                ceSearched = true;
                try
                {
                    Type util = AccessTools.TypeByName("CombatExtended.AmmoUtility");
                    if (util != null)
                    {
                        foreach (MethodInfo m in util.GetMethods(BindingFlags.Public | BindingFlags.Static))
                        {
                            if (m.Name != "GetProjectileReadout")
                            {
                                continue;
                            }
                            ParameterInfo[] ps = m.GetParameters();
                            if (ps.Length == 2 && ps[0].ParameterType == typeof(ThingDef))
                            {
                                ceReadout = m;
                                break;
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Warning("[RW_Fixes] wtm ce guard: AmmoUtility lookup failed: " + e.Message);
                }
            }

            if (ceReadout == null)
            {
                return true;
            }

            try
            {
                string text = ceReadout.Invoke(null, new object[] { readoutDef, null }) as string;
                if (text == null)
                {
                    return true;
                }
                text = text.TrimEnd();
                if (text.Length == 0)
                {
                    return true;
                }
                if (IsUnpatchedSentinel(text))
                {
                    return true;
                }

                __result = text;
                if (!logged)
                {
                    logged = true;
                    string sample = text.Length > 120 ? text.Substring(0, 120) + "..." : text;
                    Log.Message("[RW_Fixes] WTM CE ammo readout active, sample " + def.defName + " -> " + readoutDef.defName + ": " + sample.Replace("\n", " | "));
                }
                return false;
            }
            catch (Exception e)
            {
                if (!logged)
                {
                    logged = true;
                    Log.Warning("[RW_Fixes] wtm ce guard: CE readout failed (" + e.GetType().Name + ": " + e.Message + "), falling back to What's That Mod");
                }
                return true;
            }
        }

        // 找到真正带 ProjectilePropertiesCE 的 def：自身 → AmmoSetDef 里的弹丸 → detonateProjectile。
        private static ThingDef PickReadoutDef(ThingDef def)
        {
            if (HasCeProjectile(def))
            {
                return def;
            }

            ThingDef fromSet = LookupAmmoSetProjectile(def);
            if (fromSet != null)
            {
                return fromSet;
            }

            ThingDef detonate = GetDetonateProjectile(def);
            if (detonate != null && HasCeProjectile(detonate))
            {
                return detonate;
            }

            return null;
        }

        private static bool HasCeProjectile(ThingDef def)
        {
            if (def == null)
            {
                return false;
            }
            return IsCeProjectileProps(GetProjectileField(def));
        }

        // Verse.ThingDef.projectile 是字段（CE 的 IL 用的是 ldfld）。
        private static FieldInfo projectileField;
        private static bool projectileSearched;

        private static object GetProjectileField(ThingDef def)
        {
            if (!projectileSearched)
            {
                projectileSearched = true;
                projectileField = typeof(ThingDef).GetField("projectile", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            }
            if (projectileField == null)
            {
                return null;
            }
            try
            {
                return projectileField.GetValue(def);
            }
            catch
            {
                return null;
            }
        }

        // CombatExtended.AmmoDef.detonateProjectile（公共字段）；不是 CE 弹药时返回 null。
        private static ThingDef GetDetonateProjectile(ThingDef def)
        {
            if (def == null)
            {
                return null;
            }
            try
            {
                FieldInfo f = def.GetType().GetField("detonateProjectile", BindingFlags.Public | BindingFlags.Instance);
                if (f == null)
                {
                    return null;
                }
                return f.GetValue(def) as ThingDef;
            }
            catch
            {
                return null;
            }
        }

        // CE 用 AmmoSetDef.ammoTypes（List<AmmoLink>）把弹药映射到弹丸；
        // AmmoLink 字段：CombatExtended.AmmoDef ammo; Verse.ThingDef projectile。
        // 一次性建表，避免 900 个弹药逐个扫描全部 AmmoSet。
        private static Dictionary<ThingDef, ThingDef> ammoToProjectile;
        private static bool ammoMapTried;

        private static void BuildAmmoMap()
        {
            if (ammoMapTried)
            {
                return;
            }
            ammoMapTried = true;
            try
            {
                Type setType = AccessTools.TypeByName("CombatExtended.AmmoSetDef");
                if (setType == null)
                {
                    return;
                }
                Type dbType = typeof(DefDatabase<>).MakeGenericType(setType);
                PropertyInfo all = dbType.GetProperty("AllDefsListForReading", BindingFlags.Public | BindingFlags.Static);
                if (all == null)
                {
                    return;
                }
                IEnumerable sets = all.GetValue(null, null) as IEnumerable;
                if (sets == null)
                {
                    return;
                }
                FieldInfo ammoTypesField = setType.GetField("ammoTypes", BindingFlags.Public | BindingFlags.Instance);
                if (ammoTypesField == null)
                {
                    return;
                }
                Dictionary<ThingDef, ThingDef> map = new Dictionary<ThingDef, ThingDef>();
                FieldInfo ammoField = null;
                FieldInfo projField = null;
                foreach (object set in sets)
                {
                    if (set == null)
                    {
                        continue;
                    }
                    IEnumerable links = ammoTypesField.GetValue(set) as IEnumerable;
                    if (links == null)
                    {
                        continue;
                    }
                    foreach (object link in links)
                    {
                        if (link == null)
                        {
                            continue;
                        }
                        if (ammoField == null)
                        {
                            ammoField = link.GetType().GetField("ammo", BindingFlags.Public | BindingFlags.Instance);
                            projField = link.GetType().GetField("projectile", BindingFlags.Public | BindingFlags.Instance);
                            if (ammoField == null || projField == null)
                            {
                                return;
                            }
                        }
                        ThingDef ammo = ammoField.GetValue(link) as ThingDef;
                        ThingDef proj = projField.GetValue(link) as ThingDef;
                        if (ammo != null && proj != null && HasCeProjectile(proj))
                        {
                            map[ammo] = proj;
                        }
                    }
                }
                ammoToProjectile = map;
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] wtm ce guard: ammo set scan failed: " + e.Message);
            }
        }

        private static ThingDef LookupAmmoSetProjectile(ThingDef def)
        {
            BuildAmmoMap();
            ThingDef proj;
            if (ammoToProjectile != null && ammoToProjectile.TryGetValue(def, out proj))
            {
                return proj;
            }
            return null;
        }

        private static bool IsCeProjectileProps(object props)
        {
            if (props == null)
            {
                return false;
            }
            Type t = props.GetType();
            while (t != null)
            {
                if (t.FullName == "CombatExtended.ProjectilePropertiesCE")
                {
                    return true;
                }
                t = t.BaseType;
            }
            return false;
        }

        // CE 对「没有 CE 兼容补丁」的 def 返回 "CE_UnpatchedWeaponShort".Translate()，
        // 那不是弹药数据，必须当「没有数据」处理，交回 WTM。
        private static bool IsUnpatchedSentinel(string text)
        {
            if (!sentinelSearched)
            {
                sentinelSearched = true;
                try
                {
                    unpatchedSentinel = "CE_UnpatchedWeaponShort".Translate();
                }
                catch
                {
                    unpatchedSentinel = null;
                }
            }
            return unpatchedSentinel != null && text == unpatchedSentinel;
        }
    }
}
