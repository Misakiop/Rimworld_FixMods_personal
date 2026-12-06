using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Meow
{
    /// <summary>
    /// 机械体自己去取电池（pawn 就是机械体）。
    /// 本地修正版：不再搬运、不再把旧电池塞背包——旧电池的落点统一交给 Hediff_MechBattery.TakeBattery。
    /// </summary>
    public class JobDriver_PickupBattery : JobDriver
    {
        private const TargetIndex HeldItemInd = TargetIndex.A;

        public static bool TryMakePreToilReservations(JobDriver driver, bool errorOnFailed)
        {
            driver.pawn.Map.pawnDestinationReservationManager.Reserve(driver.pawn, driver.job, driver.job.GetTarget(TargetIndex.A).Cell);
            return driver.pawn.Reserve(driver.job.GetTarget(TargetIndex.A), driver.job, 1, -1, null, errorOnFailed);
        }

        public static IEnumerable<Toil> Toils(JobDriver driver, TargetIndex HeldItem = TargetIndex.A, bool subtractNumTakenFromJobCount = true)
        {
            driver.FailOn(() => !driver.GetActor().health.capacities.CapableOf(PawnCapacityDefOf.Manipulation));
            driver.FailOnDestroyedOrNull(HeldItem);
            driver.FailOnForbidden(HeldItem);
            Toil end = Toils_General.Label();
            yield return Toils_Jump.JumpIf(end, () => driver.GetActor().IsCarryingThing(driver.GetActor().CurJob.GetTarget(HeldItem).Thing));
            yield return Toils_Goto.GotoThing(HeldItem, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(HeldItem);
            yield return TakeBattery(driver);
            yield return end;
        }

        public static Toil TakeBattery(JobDriver driver)
        {
            return new Toil()
            {
                defaultCompleteMode = ToilCompleteMode.Instant,
                finishActions = new List<Action>() { delegate
                {
                    Pawn pawn = driver.pawn;
                    Thing_MechBattery totake = driver.job.targetA.Thing as Thing_MechBattery;
                    if (totake == null)
                    {
                        Log.Error("[AtianMechBattery] TakeBattery 的目标不是电池：" + driver.job.targetA.Thing);
                        return;
                    }

                    Hediff_MechBattery hd = Hediff_MechBattery.GetOrAddBatteryHediff(pawn);
                    hd.TakeBattery(totake);

                    foreach (CompUseEffect effect in pawn.GetComps<CompUseEffect>())
                    {
                        effect.DoEffect(pawn);
                    }
                }}
            };
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return TryMakePreToilReservations(this, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            return Toils(this);
        }
    }
}
