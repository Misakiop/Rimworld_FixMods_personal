using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Verse;
using Verse.Noise;
using static HarmonyLib.Code;

namespace Meow
{

    public class CompProperties_MechBatteryCharger : CompProperties
    {
        public float chargeSpeedFactor = 1f;

        /// <summary>只充这一种电池；留空表示不限制。普通底座=普通电池，强化底座=强化电池。</summary>
        public ThingDef allowedBatteryDef;

        public CompProperties_MechBatteryCharger()
        {
            compClass = typeof(Comp_MechBatteryCharger);
        }
    }

    public class Comp_MechBatteryCharger : ThingComp
    {
        public CompProperties_MechBatteryCharger Props;
        public Building_Storage Self;
        public CompPowerTrader CompPower;

        /// <summary>充电结算间隔。原来是 30 tick 扫一次脚下格子，改成 250 tick，充电量按比例补齐。</summary>
        const int ChargeIntervalTicks = 250;
        int ticksSinceCharge;
        public override void Initialize(CompProperties props)
        {
            this.props = props;
            Props = props as CompProperties_MechBatteryCharger;
            Self = parent as Building_Storage;
            CompPower = Self.GetComp<CompPowerTrader>();

        }

        public override bool AllowStackWith(Thing other)
        {
            return false;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
           
        }

        public override void CompTick()
        {
            if (CompPower == null || CompPower.PowerNet == null)
            {
                return;
            }

            // 每 tick 只做一次自增，真正的结算每 250 tick 一次
            if (++ticksSinceCharge < ChargeIntervalTicks)
            {
                return;
            }
            ticksSinceCharge = 0;

            bool charging = false;

            if (CompPower.PowerOn && Self.Spawned)
            {
                List<Thing> list = Self.Position.GetThingList(Self.Map);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] is Thing_MechBattery tt && tt.Comp_MechBattery != null
                        && (Props.allowedBatteryDef == null || tt.def == Props.allowedBatteryDef)
                        && tt.Comp_MechBattery.Energy < tt.Comp_MechBattery.Props.maxEnergy)
                    {
                        charging = true;
                        // chargeSpeed 原本是"每 30 tick 的增量"，这里按间隔比例补足
                        tt.Comp_MechBattery.Energy += tt.Comp_MechBattery.Props.chargeSpeed * Props.chargeSpeedFactor * (ChargeIntervalTicks / 30f);
                    }
                }
            }

            CompPower.PowerOutput = charging ? -CompPower.Props.PowerConsumption : 0f;
        }
    }
}
