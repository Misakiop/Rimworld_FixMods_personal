using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RwFixes
{
    // Character Editor 的 BodyTool.ListAllBodyPartGroupDefs(bool) 用两个 lambda 做
    // 「核心模组在前、其它在后」的分组，两个 lambda 都直接调 td.modContentPack.IsCoreMod。
    // 只要 DefDatabase<BodyPartGroupDef> 里存在一个没有 ModContentPack 的 def（运行期新增、
    // 或由代码塞进 DefDatabase 而没有归属包），整个枚举就抛 NRE；CEditor.ModData.CreateType
    // 捕获后打一条 "Could not create default type." 并且不缓存结果 → 每帧重试 → 日志刷屏。
    // 这里用等价实现替换整个方法：没有 ModContentPack 的 def 归到非核心组，不再抛异常。
    // 不使用 LINQ：本工程同时引用 System.Private.CoreLib 与 dotnet 的 System.Linq.dll，
    // Enumerable.Where/OrderBy 会 CS0121 二义，手写循环最稳。
    public static class CeBodyToolGuard
    {
        private static bool logged;

        public static void Install()
        {
            try
            {
                Type bodyTool = AccessTools.TypeByName("CharacterEditor.BodyTool");
                MethodInfo target = bodyTool == null
                    ? null
                    : AccessTools.Method(bodyTool, "ListAllBodyPartGroupDefs", new Type[] { typeof(bool) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] Character Editor BodyTool.ListAllBodyPartGroupDefs not found, skip guard");
                    return;
                }

                Harmony harmony = new Harmony("atian.rwfixes.cebodytool");
                harmony.Patch(target, prefix: new HarmonyMethod(
                    typeof(CeBodyToolGuard).GetMethod("Prefix", BindingFlags.Public | BindingFlags.Static)));
                Log.Message("[RW_Fixes] Character Editor body part group guard installed (defs without ModContentPack no longer throw)");
            }
            catch (Exception e)
            {
                Log.Error("[RW_Fixes] ce body tool guard init failed: " + e);
            }
        }

        // false = 我们已经给出结果；原方法与它的 lambda 都不再执行。
        public static bool Prefix(bool insertNull, ref List<BodyPartGroupDef> __result)
        {
            List<BodyPartGroupDef> all = DefDatabase<BodyPartGroupDef>.AllDefsListForReading;
            List<BodyPartGroupDef> core = new List<BodyPartGroupDef>();
            List<BodyPartGroupDef> other = new List<BodyPartGroupDef>();
            int packless = 0;

            for (int i = 0; i < all.Count; i++)
            {
                BodyPartGroupDef def = all[i];
                if (def == null)
                {
                    packless++;
                    continue;
                }
                if (def.modContentPack != null && def.modContentPack.IsCoreMod)
                {
                    core.Add(def);
                }
                else
                {
                    if (def.modContentPack == null)
                    {
                        packless++;
                    }
                    other.Add(def);
                }
            }

            Comparison<BodyPartGroupDef> byLabel = delegate(BodyPartGroupDef a, BodyPartGroupDef b)
            {
                return string.Compare(a.label, b.label, StringComparison.OrdinalIgnoreCase);
            };
            core.Sort(byLabel);
            other.Sort(byLabel);

            List<BodyPartGroupDef> result = core;
            result.AddRange(other);
            if (insertNull)
            {
                result.Insert(0, null);
            }

            __result = result;

            if (!logged)
            {
                logged = true;
                if (packless > 0)
                {
                    Log.Warning("[RW_Fixes] Character Editor body part groups: " + packless
                        + " def(s) without ModContentPack moved to the non-core group");
                }
            }

            return false;
        }
    }
}
