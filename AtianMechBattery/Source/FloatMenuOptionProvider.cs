using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace Meow
{
    public class FloatMenuOptionProvider_MechBattery : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;

        protected override bool Undrafted => false;

        protected override bool Multiselect => false;

        protected override bool MechanoidCanDo => true;

        protected override bool CanSelfTarget => true;

        public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context)
        {
            var result = base.SelectedPawnValid(pawn, context);
            if (result)
            {
                var need = pawn.needs?.AllNeeds?.FirstOrDefault(n => n.def == MechBatteryDefs.MechEnergy) ?? null;
                if (need != null && pawn.health != null)
                {
                    if (pawn.health.hediffSet.HasHediff(MechBatteryDefs.Hediff_MechBattery))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn pawn, FloatMenuContext context)
        {
            if (pawn == context.FirstSelectedPawn)
            {
                yield return new FloatMenuOption("Meow.RemoveHediffBattery".Translate(), () =>
                {
                    foreach (var p in context.ValidSelectedPawns)
                    {
                        var hd = (Hediff_MechBattery)p.health.hediffSet.GetFirstHediffOfDef(MechBatteryDefs.Hediff_MechBattery);
                        p.health.RemoveHediff(hd);
                    }
                }, MenuOptionPriority.Low);
            }


        }
    }
}
