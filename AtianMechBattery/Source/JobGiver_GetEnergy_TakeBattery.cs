using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Meow
{
    /// <summary>
    /// 取电入口。注意：这个类本身不是 think node（原版就是 dead code），真正被调用的是
    /// Patch_MechNeedEnergy 里的 Harmony Prefix + 下面的 static 方法。
    ///
    /// 本地修正版：不再用 GenClosest 全图搜 HaulableEver，改成只遍历本图的充电桩（几十个量级），
    /// 并且：持 hediff 才有资格（许可证）；距上次搜索不足 250 tick 直接放弃；只取电量 >= 90% 的电池。
    /// </summary>
    public class JobGiver_GetEnergy_TakeBattery : JobGiver_GetEnergy
    {
        public const float MinTakeEnergyPercent = 0.9f;

        public static Thing_MechBattery GetClosestBattery(Pawn mech, bool forced)
        {
            if (mech == null || !mech.Spawned || mech.Map == null)
            {
                return null;
            }

            // 许可证：没有 hediff 的机械体不自动取电，玩家手动装一次电池才发
            Hediff_MechBattery hd = null;
            if (mech.health != null && mech.health.hediffSet != null)
            {
                hd = mech.health.hediffSet.GetFirstHediffOfDef(MechBatteryDefs.Hediff_MechBattery) as Hediff_MechBattery;
            }

            if (hd == null)
            {
                return null;
            }

            // 节流：找不到电池时不要每次 think 都重来
            int now = Find.TickManager.TicksGame;
            if (!forced && now - hd.lastSearchTick < Hediff_MechBattery.StoredSearchThrottleTicks)
            {
                return null;
            }
            hd.lastSearchTick = now;

            Map map = mech.Map;

            // 普通底座 + 强化底座都要算进来（强化电池只可能出现在强化底座上，底座自身有过滤）
            List<Building> chargers = new List<Building>();
            AddChargers(chargers, map, MechBatteryDefs.Meow_MechBatteryCharger);
            AddChargers(chargers, map, MechBatteryDefs.Meow_MechBatteryChargerAdvanced);

            if (chargers.Count == 0)
            {
                return null;
            }

            Danger danger = forced ? Danger.Deadly : Danger.Some;
            Thing_MechBattery best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < chargers.Count; i++)
            {
                Building charger = chargers[i];
                if (charger == null || !charger.Spawned || charger.Map != map)
                {
                    continue;
                }

                float dist = (charger.Position - mech.Position).LengthHorizontalSquared;
                if (dist >= bestDist)
                {
                    continue;
                }

                Thing_MechBattery battery = BestBatteryIn(charger, mech, danger, forced);
                if (battery == null)
                {
                    continue;
                }

                best = battery;
                bestDist = dist;
            }

            return best;
        }

        static void AddChargers(List<Building> into, Map map, ThingDef def)
        {
            if (def == null)
            {
                return;
            }

            List<Building> found = map.listerBuildings.AllBuildingsColonistOfDef(def);
            if (found != null && found.Count > 0)
            {
                into.AddRange(found);
            }
        }

        static Thing_MechBattery BestBatteryIn(Building charger, Pawn mech, Danger danger, bool forced)
        {
            Map map = charger.Map;
            List<Thing> things = charger.Position.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (!(things[i] is Thing_MechBattery battery) || battery.Comp_MechBattery == null)
                {
                    continue;
                }

                if (battery.Comp_MechBattery.EnergyPercent < MinTakeEnergyPercent)
                {
                    continue;
                }

                if (battery.IsForbidden(mech))
                {
                    continue;
                }

                if (!mech.CanReach(battery, PathEndMode.InteractionCell, danger))
                {
                    continue;
                }

                if (!mech.CanReserve(battery, 1, -1, null, forced))
                {
                    continue;
                }

                return battery;
            }

            return null;
        }

        public bool ShouldAutoRechargePublic(Pawn pawn)
        {
            return ShouldAutoRecharge(pawn);
        }

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!ShouldAutoRecharge(pawn))
            {
                return null;
            }

            Thing_MechBattery battery = GetClosestBattery(pawn, false);
            if (battery == null)
            {
                return null;
            }

            return JobMaker.MakeJob(MechBatteryDefs.TakeMechBattery, battery);
        }
    }
}
