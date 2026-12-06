using System;
using System.Collections.Generic;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 移除 RJW-星怒工艺「性奴之锁链」(Hediff_ChainOfSexSlave) 前两个阶段对
    /// 意识 / 语言 / 操作 三项能力的负向偏移（capMods.offset）。
    /// 原始值在首次应用时缓存，关闭开关即可还原成模组原版数值。
    /// 只改内存里已加载的 Def，不触碰工坊文件。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class ChainTweak
    {
        private const string ChainDefName = "Hediff_ChainOfSexSlave";

        // 被我们接管的 capMods 条目与它们原本的 offset（一一对应）
        private static readonly List<PawnCapacityModifier> touched = new List<PawnCapacityModifier>();
        private static readonly List<float> originalOffsets = new List<float>();

        static ChainTweak()
        {
            try
            {
                Apply();
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] chain tweak install failed: " + ex);
            }
        }

        public static bool Removing
        {
            get
            {
                RwFixesSettings settings = RwFixes_Mod.SettingsRef;
                // 设置对象尚未就绪时按默认（开启移除）处理
                return settings == null || settings.removeChainDebuffs;
            }
        }

        public static void Apply()
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(ChainDefName);
            if (def == null || def.stages == null || def.stages.Count == 0)
            {
                return;
            }

            if (touched.Count == 0)
            {
                CacheNegatives(def);
            }

            bool remove = Removing;
            int changed = 0;
            for (int i = 0; i < touched.Count; i++)
            {
                PawnCapacityModifier mod = touched[i];
                float target = remove ? 0f : originalOffsets[i];
                if (Math.Abs(mod.offset - target) > 0.0001f)
                {
                    mod.offset = target;
                    changed++;
                }
            }

            DirtyPawns();

            Log.Message("[RW_Fixes] chain tweak: "
                + (remove ? "negative capacity modifiers zeroed" : "vanilla capacity modifiers restored")
                + " (" + changed + " changed / " + touched.Count + " tracked)");
        }

        private static void CacheNegatives(HediffDef def)
        {
            for (int i = 0; i < def.stages.Count; i++)
            {
                HediffStage stage = def.stages[i];
                if (stage == null || stage.capMods == null)
                {
                    continue;
                }
                for (int j = 0; j < stage.capMods.Count; j++)
                {
                    PawnCapacityModifier mod = stage.capMods[j];
                    if (mod == null || mod.offset >= 0f)
                    {
                        continue;
                    }
                    touched.Add(mod);
                    originalOffsets.Add(mod.offset);
                }
            }
        }

        // 让已经戴着锁链的小人立刻按新数值重算能力
        private static void DirtyPawns()
        {
            try
            {
                List<Map> maps = Find.Maps;
                if (maps == null)
                {
                    return;
                }
                for (int i = 0; i < maps.Count; i++)
                {
                    Map map = maps[i];
                    if (map == null || map.mapPawns == null)
                    {
                        continue;
                    }
                    System.Collections.Generic.IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                    for (int j = 0; j < pawns.Count; j++)
                    {
                        Pawn pawn = pawns[j];
                        if (pawn == null || pawn.health == null)
                        {
                            continue;
                        }
                        if (pawn.health.hediffSet != null)
                        {
                            pawn.health.hediffSet.DirtyCache();
                        }
                        if (pawn.health.capacities != null)
                        {
                            pawn.health.capacities.Notify_CapacityLevelsDirty();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Message("[RW_Fixes] chain tweak: cache refresh skipped: " + ex.GetType().Name);
            }
        }
    }
}
