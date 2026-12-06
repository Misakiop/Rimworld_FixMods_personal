using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.Sound;

namespace Meow
{
    /// <summary>
    /// 机械族电池容器（本地修正版）。
    ///
    /// 规则：
    ///  1. 电池只待在容器里；耗尽(低于 10%)的电池永远不进机械族背包，也不再随 tick 蒸发。
    ///  2. 装新电池的瞬间，容器里所有低于 10% 的旧电池退回新电池原来的格子（通常就是充电桩），
    ///     放不下才落到机械体脚下。
    ///  3. 容器里没电池才移除 hediff —— 持有 hediff 就等于"这台机械体允许自动取电"的许可证。
    ///  4. 每 120 tick 结算一次放电（原为 30），用 TryGetNeed 取 need，倒序 for 循环，不走 LINQ。
    /// </summary>
    public class Hediff_MechBattery : HediffWithComps, IThingHolder
    {
        /// <summary>上次"找电池"的 tick，用于把"找不到电池"的搜索节流到 250 tick。</summary>
        public int lastSearchTick;

        const int EnergyTickInterval = 120;
        // 装新电池时，容器里低于这个比例的旧电池会被送回来源充电座继续充（0.55 > 换电阈值 0.5，保证旧电池一定被换下）
        const float SpentThreshold = 0.1f;
        const int SearchThrottleTicks = 250;

        public ThingOwner innerContainer;
        public float EnergyPercent { get; private set; }

        IThingHolder IThingHolder.ParentHolder => pawn;

        public static int StoredSearchThrottleTicks => SearchThrottleTicks;

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            EnsureContainer();
            return innerContainer;
        }

        /// <summary>容器是懒创建的：老存档里 PostAdd 没跑过、或 Scribe 读空时也不会 NRE。</summary>
        void EnsureContainer()
        {
            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Thing>(this, oneStackOnly: false);
            }
        }

        public override void PostAdd(DamageInfo? dinfo)
        {
            base.PostAdd(dinfo);
            EnsureContainer();
            EnergyPercent = 0;
        }

        public override string LabelInBrackets
        {
            get
            {
                EnsureContainer();
                return EnergyPercent.ToStringPercent() + " (" + innerContainer.Count + ")";
            }
        }

        public static Hediff_MechBattery GetOrAddBatteryHediff(Pawn mech)
        {
            HediffDef def = MechBatteryDefs.Hediff_MechBattery;
            Hediff_MechBattery hd;
            if (mech.health.hediffSet.HasHediff(def))
            {
                hd = (Hediff_MechBattery)mech.health.hediffSet.GetFirstHediffOfDef(def);
                hd.Severity = 1f;
            }
            else
            {
                hd = (Hediff_MechBattery)mech.health.AddHediff(def, mech.RaceProps.body.corePart);
            }
            hd.EnsureContainer();
            return hd;
        }

        /// <summary>把一颗电池装进容器。装不下必定放回原处，不会静默吞件。</summary>
        public bool TakeBattery(Thing_MechBattery thing)
        {
            if (thing == null)
            {
                return false;
            }

            if (!thing.Spawned)
            {
                return false;
            }

            EnsureContainer();

            IntVec3 srcPos = thing.PositionHeld;
            Map srcMap = thing.MapHeld;

            thing.DeSpawnOrDeselect();

            if (!innerContainer.TryAdd(thing))
            {
                if (!TryPlaceBack(thing, srcPos, srcMap))
                {
                    Log.Warning("[AtianMechBattery] 无法把 " + thing.LabelShort + " 放入 " + pawn.LabelShort + " 的电池容器，也放不回原处");
                }
                return false;
            }

            // 换电：旧电池退回新电池原来的格子（充电桩），不落地、不进背包
            ReturnSpentBatteries(thing, srcPos, srcMap);

            UpdateEnergy(false);

            if (thing.Comp_MechBattery != null && thing.Comp_MechBattery.Props.soundOnUse != null && pawn.Spawned && pawn.Map == Find.CurrentMap)
            {
                SoundInfo sinfo = SoundInfo.InMap(pawn, MaintenanceType.PerTick);
                thing.Comp_MechBattery.Props.soundOnUse.PlayOneShot(sinfo);
            }

            if (pawn.Spawned)
            {
                Messages.Message("Meow.BatteryInstalled".Translate(thing.LabelShort, innerContainer.Count, EnergyPercent.ToStringPercent()),
                    pawn, MessageTypeDefOf.NeutralEvent, historical: false);
            }

            return true;
        }

        /// <summary>把低于 10% 的旧电池从容器里换出来，优先塞回新电池原来的格子。</summary>
        void ReturnSpentBatteries(Thing_MechBattery incoming, IntVec3 srcPos, Map srcMap)
        {
            List<Thing> spent = null;
            for (int i = innerContainer.Count - 1; i >= 0; i--)
            {
                if (innerContainer[i] is Thing_MechBattery battery && battery != incoming
                    && battery.Comp_MechBattery != null && battery.Comp_MechBattery.EnergyPercent < SpentThreshold)
                {
                    if (spent == null)
                    {
                        spent = new List<Thing>();
                    }
                    spent.Add(battery);
                }
            }

            if (spent == null)
            {
                return;
            }

            for (int i = 0; i < spent.Count; i++)
            {
                Thing t = spent[i];
                innerContainer.Remove(t);
                if (!TryPlaceBack(t, srcPos, srcMap))
                {
                    if (!innerContainer.TryAdd(t))
                    {
                        Log.Error("[AtianMechBattery] 旧电池 " + t.LabelShort + " 既放不回原处，也塞不回容器");
                    }
                }
            }
        }

        bool TryPlaceBack(Thing t, IntVec3 pos, Map map)
        {
            if (map != null && pawn != null && map == pawn.MapHeld)
            {
                if (GenPlace.TryPlaceThing(t, pos, map, ThingPlaceMode.Direct))
                {
                    return true;
                }
                if (GenPlace.TryPlaceThing(t, pos, map, ThingPlaceMode.Near))
                {
                    return true;
                }
            }
            if (pawn != null && pawn.Spawned && pawn.MapHeld != null)
            {
                return GenPlace.TryPlaceThing(t, pawn.PositionHeld, pawn.MapHeld, ThingPlaceMode.Near);
            }
            return false;
        }

        public override string GetTooltip(Pawn pawn, bool showHediffsDebugInfo)
        {
            EnsureContainer();
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(base.GetTooltip(pawn, showHediffsDebugInfo));
            stringBuilder.AppendLine();
            stringBuilder.AppendLine();
            stringBuilder.AppendLine("Meow.BatteryContains".Translate() + "  (" + innerContainer.Count + ")");

            float total = 0f;
            for (int i = 0; i < innerContainer.Count; i++)
            {
                if (innerContainer[i] is Thing_MechBattery battery && battery.Comp_MechBattery != null)
                {
                    Comp_MechBattery comp = battery.Comp_MechBattery;
                    stringBuilder.AppendLine(battery.LabelCap + "  ( " + (comp.EnergyPercent * 100f).ToString("F2") + "%  : " + comp.Energy.ToString("F2") + " / " + comp.Props.maxEnergy.ToString("F2") + " )");
                    total += comp.Energy;
                }
                else if (innerContainer[i] != null)
                {
                    stringBuilder.AppendLine(innerContainer[i].LabelCap + "  ---");
                }
            }

            stringBuilder.AppendLine("Meow.BatteryTotal".Translate(total.ToString("F2"), EnergyPercent.ToStringPercent()));
            return stringBuilder.ToString().TrimEndNewlines();
        }

        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
        {
            pawn.health.RemoveHediff(this);
            base.Notify_PawnDied(dinfo, culprit);
        }

        public override void PostRemoved()
        {
            EnsureContainer();

            var things = new List<Thing>();
            for (int i = innerContainer.Count - 1; i >= 0; i--)
            {
                if (innerContainer[i] != null)
                {
                    things.Add(innerContainer[i]);
                }
            }

            for (int i = 0; i < things.Count; i++)
            {
                innerContainer.Remove(things[i]);
            }

            // 兼容旧版本遗留在背包里的电池（旧逻辑把耗尽的电池塞进 inventory，界面上看不见）
            if (pawn.inventory != null)
            {
                var inv = pawn.inventory.innerContainer;
                for (int i = inv.Count - 1; i >= 0; i--)
                {
                    if (inv[i] is Thing_MechBattery stranded)
                    {
                        inv.Remove(stranded);
                        things.Add(stranded);
                    }
                }
            }

            Map map = pawn.MapHeld;
            IntVec3 pos = pawn.PositionHeld;
            bool canDrop = pawn.Spawned && map != null;
            if (!canDrop && pawn.Dead && pawn.Corpse != null && pawn.Corpse.MapHeld != null)
            {
                map = pawn.Corpse.MapHeld;
                pos = pawn.Corpse.PositionHeld;
                canDrop = true;
            }

            if (canDrop)
            {
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    if (!GenPlace.TryPlaceThing(things[i], pos, map, ThingPlaceMode.Near))
                    {
                        Log.Error("[AtianMechBattery] 无法放下 " + things[i].LabelShort + "（" + pawn.LabelShort + " 的电池）");
                    }
                }
            }
            else if (things.Count > 0)
            {
                Log.Error("[AtianMechBattery] " + pawn.LabelShort + " 不在地图上，无法放下 " + things.Count + " 颗电池");
            }

            base.PostRemoved();
        }

        public override void Tick()
        {
            base.Tick();
            if (Find.TickManager.TicksGame % EnergyTickInterval != 0)
            {
                return;
            }

            EnsureContainer();
            if (innerContainer.Count == 0)
            {
                // 空容器 = 这台机械体不再持有"自动取电"许可证
                pawn.health.RemoveHediff(this);
                return;
            }

            MigrateStrandedBatteries();
            UpdateEnergy(true);
        }

        /// <summary>老存档里被塞进背包的电池，搬回容器（只跑一次，之后背包里没有电池）。</summary>
        void MigrateStrandedBatteries()
        {
            if (pawn.inventory == null)
            {
                return;
            }

            ThingOwner inv = pawn.inventory.innerContainer;
            for (int i = inv.Count - 1; i >= 0; i--)
            {
                if (inv[i] is Thing_MechBattery stranded)
                {
                    inv.Remove(stranded);
                    if (!innerContainer.TryAdd(stranded))
                    {
                        TryPlaceBack(stranded, pawn.PositionHeld, pawn.MapHeld);
                    }
                }
            }
        }

        /// <summary>结算电量。只读改动容器内容：耗尽电池的换出统一在 TakeBattery 里做，tick 里不动世界。</summary>
        void UpdateEnergy(bool gain)
        {
            EnsureContainer();

            if (pawn.Dead || pawn.needs == null || !pawn.needs.TryGetNeed(MechBatteryDefs.MechEnergy, out Need need) || need == null)
            {
                EnergyPercent = 0f;
                pawn.health.RemoveHediff(this);
                return;
            }

            float maxEnergy = 0f;
            float sumEnergy = 0f;

            for (int i = innerContainer.Count - 1; i >= 0; i--)
            {
                if (!(innerContainer[i] is Thing_MechBattery battery) || battery.Comp_MechBattery == null)
                {
                    continue;
                }

                Comp_MechBattery comp = battery.Comp_MechBattery;

                // 容量按颗数累计，空电池同样占容量 —— 否则装第二颗时百分比会异常跳水
                maxEnergy += comp.Props.maxEnergy;

                if (gain && comp.Energy > 0f)
                {
                    float gainEnergy = Math.Min(need.MaxLevel - need.CurLevel, Math.Min(comp.Energy, comp.Props.outPutSpeed));
                    if (gainEnergy > 0f)
                    {
                        comp.Energy -= gainEnergy;
                        need.CurLevel += gainEnergy;
                    }
                }

                sumEnergy += comp.Energy;
            }

            EnergyPercent = maxEnergy <= 0f ? 0f : sumEnergy / maxEnergy;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastSearchTick, "lastSearchTick", 0);
            Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
            EnsureContainer();
        }
    }
}
