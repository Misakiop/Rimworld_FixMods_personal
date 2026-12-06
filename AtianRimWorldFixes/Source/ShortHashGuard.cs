using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    // 精准修复 "Hash collision between A and B: both have short hash N"。
    //
    // 根因（1.7.5011 IL 实证，Verse.MapFileCompressor::ThingsToSpawnAfterLoad）：
    //   foreach (ThingDef d in DefDatabase<ThingDef>.AllDefs) {
    //       if (dict.TryGetValue(d.shortHash, out existing))
    //           Log.Error("Hash collision between " + d + " and " + existing + ": both have short hash " + d.shortHash);
    //       else
    //           dict.Add(d.shortHash, d);        // 重复的那一个被直接跳过，不进表
    //   }
    // 于是"后出现"的那个 def 永远无法从地图压缩数据里还原（该哈希的实例全部变回先出现者）。
    //
    // 修法：在它建表之前，把"后出现"的那个 def 的 shortHash 重分配成当前未占用的值。
    // 先出现者的 shortHash 保持原样 → 旧存档里该哈希的既有含义（解析到先出现者）完全不变。
    public static class ShortHashGuard
    {
        private static readonly List<string> reported = new List<string>();
        private static bool reportedTotal;

        private static object takenSet;
        private static MethodInfo takenContains;
        private static MethodInfo takenAdd;
        private static bool takenTried;

        public static void Install()
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(MapFileCompressor), "ThingsToSpawnAfterLoad", null, null);
                if (target == null)
                {
                    Log.Message("[RW_Fixes] shortHash guard: MapFileCompressor.ThingsToSpawnAfterLoad not found");
                    return;
                }
                Harmony h = new Harmony("atian.rwfixes.shorthash");
                h.Patch(target, prefix: new HarmonyMethod(
                    typeof(ShortHashGuard).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public)));
                Log.Message("[RW_Fixes] shortHash collision guard installed (duplicate ThingDef short hashes reassigned before map load)");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] shortHash guard install failed: " + e);
            }
        }

        // Harmony prefix：原方法是迭代器，prefix 在枚举开始前执行，正好在建表之前。
        public static void Prefix()
        {
            try
            {
                List<ThingDef> defs = new List<ThingDef>();
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefs)
                {
                    defs.Add(d);
                }
                int fixedCount = Resolve(defs);
                if (fixedCount > 0 && !reportedTotal)
                {
                    reportedTotal = true;
                    Log.Message("[RW_Fixes] shortHash guard: reassigned " + fixedCount
                        + " duplicate short hash(es) so every ThingDef stays reachable from compressed maps");
                }
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] shortHash guard failed: " + e);
            }
        }

        public static int Resolve(List<ThingDef> defs)
        {
            Dictionary<ushort, ThingDef> firstByHash = new Dictionary<ushort, ThingDef>();
            EnsureTakenSet();
            int count = 0;
            for (int i = 0; i < defs.Count; i++)
            {
                ThingDef d = defs[i];
                if (d == null || d.shortHash == 0)
                {
                    continue;
                }
                ThingDef kept;
                if (!firstByHash.TryGetValue(d.shortHash, out kept))
                {
                    firstByHash.Add(d.shortHash, d);
                    continue;
                }

                ushort oldHash = d.shortHash;
                ushort newHash = FindFreeHash(d, firstByHash);
                if (newHash == oldHash)
                {
                    continue;
                }
                d.shortHash = newHash;
                firstByHash.Add(newHash, d);
                MarkTaken(newHash);
                count++;

                string key = oldHash.ToString() + "|" + d.defName;
                if (!reported.Contains(key))
                {
                    reported.Add(key);
                    Log.Message("[RW_Fixes] shortHash collision resolved: " + oldHash + " on "
                        + d.defName + " (" + PackName(d) + ") -> " + newHash
                        + " ; kept " + kept.defName + " (" + PackName(kept) + ")");
                }
            }
            return count;
        }

        // 与 ShortHashGiver.GiveShortHash 同策略：从 defName 的稳定哈希起步线性探测，跳过已占用值与 0。
        private static ushort FindFreeHash(ThingDef d, Dictionary<ushort, ThingDef> live)
        {
            int baseHash;
            try
            {
                baseHash = GenText.StableStringHash(d.defName) % 65535;
            }
            catch (Exception)
            {
                baseHash = d.shortHash;
            }
            if (baseHash <= 0)
            {
                baseHash = 1;
            }
            for (int i = 0; i < 65535; i++)
            {
                ushort candidate = (ushort)(((baseHash - 1 + i) % 65535) + 1);
                if (live.ContainsKey(candidate))
                {
                    continue;
                }
                if (IsTaken(candidate))
                {
                    continue;
                }
                return candidate;
            }
            return d.shortHash;
        }

        // 最佳努力：拿到 Verse.ShortHashGiver.takenHashesPerDeftype[typeof(ThingDef)] 那个 HashSet，
        // 用反射调用它的 Contains/Add（不直接引用 HashSet<T>，避免 System.Core 与 System.Private.CoreLib 的
        // HashSet 重复定义冲突 CS0433），这样后续运行时再生成的 def 不会又拿走同一个值。
        private static void EnsureTakenSet()
        {
            if (takenTried)
            {
                return;
            }
            takenTried = true;
            try
            {
                FieldInfo f = AccessTools.Field(typeof(ShortHashGiver), "takenHashesPerDeftype");
                if (f == null)
                {
                    return;
                }
                object dict = f.GetValue(null);
                if (dict == null)
                {
                    return;
                }
                PropertyInfo item = dict.GetType().GetProperty("Item");
                if (item == null)
                {
                    return;
                }
                takenSet = item.GetValue(dict, new object[] { typeof(ThingDef) });
                if (takenSet == null)
                {
                    return;
                }
                Type setType = takenSet.GetType();
                takenContains = setType.GetMethod("Contains", new Type[] { typeof(ushort) });
                takenAdd = setType.GetMethod("Add", new Type[] { typeof(ushort) });
            }
            catch (Exception)
            {
                takenSet = null;
                takenContains = null;
                takenAdd = null;
            }
        }

        private static bool IsTaken(ushort hash)
        {
            if (takenContains == null)
            {
                return false;
            }
            try
            {
                return (bool)takenContains.Invoke(takenSet, new object[] { hash });
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void MarkTaken(ushort hash)
        {
            if (takenAdd == null)
            {
                return;
            }
            try
            {
                takenAdd.Invoke(takenSet, new object[] { hash });
            }
            catch (Exception)
            {
            }
        }

        private static string PackName(Def d)
        {
            try
            {
                if (d != null && d.modContentPack != null)
                {
                    return d.modContentPack.PackageIdPlayerFacing;
                }
            }
            catch (Exception)
            {
            }
            return "?";
        }
    }
}
