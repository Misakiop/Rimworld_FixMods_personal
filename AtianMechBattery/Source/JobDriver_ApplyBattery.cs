using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse.AI;
using Verse.Sound;
using Verse;

namespace Meow
{
    public class JobDriver_ApplyBattery : JobDriver
    {
        private Pawn Mech => (Pawn)job.GetTarget(TargetIndex.A).Thing;

        private Thing Item => job.GetTarget(TargetIndex.B).Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (pawn.Reserve(Mech, job, 1, -1, null, errorOnFailed))
            {
                return pawn.Reserve(Item, job, 1, -1, null, errorOnFailed);
            }

            return false;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch).FailOnDespawnedOrNull(TargetIndex.B).FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch).FailOnDespawnedOrNull(TargetIndex.A);
            Toil toil = Toils_General.Wait(3);
            toil.WithProgressBarToilDelay(TargetIndex.A);
            toil.FailOnDespawnedOrNull(TargetIndex.A);
            toil.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            //toil.tickAction = delegate
            //{
            //    CompUsable compUsable = Item.TryGetComp<CompUsable>();
            //    if (compUsable != null && warmupMote == null && compUsable.Props.warmupMote != null)
            //    {
            //        warmupMote = MoteMaker.MakeAttachedOverlay(Mech, compUsable.Props.warmupMote, Vector3.zero);
            //    }

            //    warmupMote?.Maintain();
            //};
            yield return toil;
            yield return Toils_General.Do(AddBattery);
        }

        private void AddBattery()
        {
            var battery = Item as Thing_MechBattery;
            if (battery != null)
            {
                if (pawn.carryTracker != null && pawn.carryTracker.CarriedThing == battery)
                {
                    if (!pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out var dropped) || dropped != battery)
                    {
                        Log.Warning("[AtianMechBattery] " + pawn.LabelShort + " 无法放下 " + battery.LabelShort + "，本次安装取消");
                        return;
                    }
                }

                var hd = Hediff_MechBattery.GetOrAddBatteryHediff(Mech);
                hd.TakeBattery(battery);
            }
            else
            {
                Log.Error("Cant apply battery " + Item.Label + " which is not a Thing_MechBattery");
            }
        }
    }
}
