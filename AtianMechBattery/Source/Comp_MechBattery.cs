using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using static HarmonyLib.Code;
using static UnityEngine.UI.Image;

namespace Meow
{

    public class CompProperties_MechBattery : CompProperties
    {
        public float maxEnergy = 100f;

        public float initEnergy = 0f;

        public float chargeSpeed = 0.0006f;

        public float outPutSpeed = 0.1f;

        public SoundDef soundOnUse;

        public Vector2 barSize = new Vector2(0.30f, 0.1f);
        public Vector3 barOffset = new Vector3(0, 0.15f, 0);
        public float barMargin = 0.02f;

        public CompProperties_MechBattery()
        {
            compClass = typeof(Comp_MechBattery);
        }
    }

    public class Comp_MechBattery : ThingComp
    {
        public CompProperties_MechBattery Props;
        float energyStoring;
        public bool IsFull => Energy >= Props.maxEnergy;
        public float Energy
        {
            get { return energyStoring; }
            set
            {
                energyStoring = Mathf.Clamp(value, 0, Props.maxEnergy);
            }
        }
        public float EnergyPercent => Energy / Props.maxEnergy;

        static bool NEEDADDTREENODE = true;

        public override void Initialize(CompProperties props)
        {
            this.props = props;
            Props = props as CompProperties_MechBattery;
            Energy = Props.initEnergy;
            //if (NEEDADDTREENODE)
            //{
            //    NEEDADDTREENODE = false;
            //    foreach (var def in DefDatabase<ThinkTreeDef>.AllDefs.Where(def => def.Named))
            //    {
            //        CommsShops.Add(new CommsShop(def.label, def));
            //    }
            //}
        }

        public override bool AllowStackWith(Thing other)
        {
            return false;
        }
        public override void PostExposeData()
        {
            base.PostExposeData();
           
            Scribe_Values.Look(ref energyStoring, "Energy", Props.initEnergy);
        }

        public override string CompInspectStringExtra()
        {
            string text = "PowerBatteryStored".Translate() + " " + (100f * EnergyPercent).ToString("F2") + "% :  (" + Energy.ToString("F2") + " / " + Props.maxEnergy.ToString("F2") + ")";
            return (text + "\n" + base.CompInspectStringExtra()).Trim();
        }


        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo item in base.CompGetGizmosExtra())
            {
                yield return item;
            }

            if (DebugSettings.ShowDevGizmos)
            {
                Command_Action command_Action = new Command_Action();
                command_Action.defaultLabel = "DEV: Fill";
                command_Action.action = delegate
                {
                    Energy = Props.maxEnergy;
                };
                yield return command_Action;
                Command_Action command_Action2 = new Command_Action();
                command_Action2.defaultLabel = "DEV: Empty";
                command_Action2.action = delegate
                {
                    Energy = 0;
                };
                yield return command_Action2;
            }
        }

        public void OnUse(Pawn mech)
        {
            var need = mech.needs?.AllNeeds?.FirstOrDefault(n => n.def == MechBatteryDefs.MechEnergy) ?? null;
            if (need == null)
            {
                Log.Error("This pawn " + mech.LabelShort + " has no energy needs");
                return;
            }

            if (Energy > 0)
            {
                var gainEnergy = Math.Min(need.MaxLevel - need.CurLevel ,Math.Min(Energy, Props.outPutSpeed));
                Energy -= gainEnergy;
                need.CurLevel += gainEnergy;
            }
        }
    }
}
