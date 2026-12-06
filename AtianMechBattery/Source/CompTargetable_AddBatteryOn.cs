using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using Verse.AI;
using Verse.Noise;
using static RimWorld.MechClusterSketch;

namespace Meow
{
    public class CompTargetable_AddBatteryOn : CompTargetable
    {
        protected override bool PlayerChoosesTarget => true;

        protected override TargetingParameters GetTargetingParameters()
        {
            return new TargetingParameters
            {
                canTargetPawns = true,
                canTargetBuildings = false,
                canTargetItems = false,
                canTargetCorpses = false,
                mapObjectTargetsMustBeAutoAttackable = false
            };
        }

        public override IEnumerable<Thing> GetTargets(Thing targetChosenByPlayer = null)
        {
            yield return targetChosenByPlayer;
        }

        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            if (target.Thing is Pawn mech)
            {
                var need = mech.needs?.AllNeeds?.FirstOrDefault(n => n.def == MechBatteryDefs.MechEnergy) ?? null;


                return base.ValidateTarget(target.Thing, showMessages) && need != null;
            }

            return false;
        }
    }


    public class CompProperties_TargetEffectAddBattery : CompProperties
    {

        public CompProperties_TargetEffectAddBattery()
        {
            compClass = typeof(CompTargetEffect_AddBattery);
        }
    }


    public class CompTargetEffect_AddBattery : CompTargetEffect
    {
        //public override void DoEffectOn(Pawn user, Thing target)
        //{
        //    var hd = Hediff_MechBattery.GetOrAddBatteryHediff(target as Pawn);
        //    hd.TakeBattery(parent as Thing_MechBattery);
        //}
        public override void DoEffectOn(Pawn user, Thing target)
        {
            if (user == target)
            {
                var hd = Hediff_MechBattery.GetOrAddBatteryHediff(target as Pawn);
                hd.TakeBattery(parent as Thing_MechBattery);
                return;
            }

            if (user.IsColonistPlayerControlled)
            {
                Job job = JobMaker.MakeJob(MechBatteryDefs.AddBatteryOn, target, parent);
                job.count = 1;
                job.playerForced = true;
                user.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }
        }
    }

}
