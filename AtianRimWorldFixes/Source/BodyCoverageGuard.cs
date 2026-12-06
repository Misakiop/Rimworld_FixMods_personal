using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 原版 BodyDef.ConfigErrors 校验每个 BodyPartRecord 的子部位 coverage 之和必须严格小于 1.0。
    /// 部分种族模组叠加 RJW / 卵巢等部位补丁后（如 Milira_Body 100.10%、Koelime_Body 100.10%、
    /// Seginus_Vanguard 100.30%）会出现 0.1%~0.3% 的轻微溢出，刷出黄字警告。
    /// 在 BodyDef.ResolveReferences 运行前（CacheDataRecursive 计算 coverageAbs 之前），
    /// 对 [1.0, 1.05] 范围内的轻微溢出做等比微缩到 0.999，既保持各部位相对命中权重与缓存完全一致，
    /// 又从源头消除警告。
    /// </summary>
    public static class BodyCoverageGuard
    {
        private static readonly HashSet<string> FixedBodies = new HashSet<string>();

        public static void Install()
        {
            Harmony harmony = new Harmony("atian.rwfixes.bodycoverage");
            harmony.Patch(AccessTools.Method(typeof(BodyDef), "ResolveReferences"),
                prefix: new HarmonyMethod(typeof(BodyCoverageGuard), nameof(Prefix)));
            Log.Message("[RW_Fixes] bodyCoverage guard installed (mild >=100% child coverage normalized to 99.9%)");
        }

        public static void Prefix(BodyDef __instance)
        {
            if (__instance == null || __instance.corePart == null) return;
            if (FixedBodies.Contains(__instance.defName)) return;

            int adjusted = NormalizeRecursive(__instance.corePart);
            if (adjusted > 0)
            {
                FixedBodies.Add(__instance.defName);
                Log.Message("[RW_Fixes] bodyCoverage guard: normalized " + adjusted
                    + " part(s) on BodyDef " + __instance.defName);
            }
        }

        private static int NormalizeRecursive(BodyPartRecord part)
        {
            if (part == null || part.parts == null || part.parts.Count == 0) return 0;

            int count = 0;
            float sum = 0f;
            for (int i = 0; i < part.parts.Count; i++)
            {
                BodyPartRecord child = part.parts[i];
                if (child != null) sum += child.coverage;
            }

            if (sum >= 1f && sum <= 1.05f)
            {
                float scale = 0.999f / sum;
                for (int i = 0; i < part.parts.Count; i++)
                {
                    BodyPartRecord child = part.parts[i];
                    if (child != null) child.coverage *= scale;
                }
                count++;
            }

            for (int i = 0; i < part.parts.Count; i++)
            {
                count += NormalizeRecursive(part.parts[i]);
            }
            return count;
        }
    }
}
