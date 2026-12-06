using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse.AI;
using Verse;

namespace Meow
{
    public class CompProperties_UsableOnMech : CompProperties_Usable
    {
        public bool canUseWhenLowPower = false;
        public bool mustBeMech = true;

        public CompProperties_UsableOnMech()
        {
            compClass = typeof(Comp_UsableOnMech);
        }
    }

    public class Comp_UsableOnMech : CompUsable, ITargetingSource
    {

        public override AcceptanceReport CanBeUsedBy(Pawn p, bool forced = false, bool ignoreReserveAndReachable = false)
        {
            var propsSelf = (props as CompProperties_UsableOnMech);
            if (propsSelf.mustBeMech && !p.RaceProps.IsMechanoid)
            {
                return "Meow.NotMech".Translate();
            }
            else if (!p.RaceProps.Humanlike && !p.RaceProps.IsMechanoid)
            {
                return false;
            }

            if (!propsSelf.canUseWhenLowPower)
            {
                var need = p.needs?.AllNeeds?.FirstOrDefault(n => n.def == MechBatteryDefs.MechEnergy) ?? null;
                if (need != null && need.CurLevelPercentage < 0.05f)
                {
                    return "Meow.MechLowPower".Translate();
                }
            }

            if (parent.TryGetComp<CompPowerTrader>(out var comp) && !comp.PowerOn)
            {
                return "NoPower".Translate();
            }

            if (!ignoreReserveAndReachable && !p.CanReach(parent, PathEndMode.Touch, Danger.Deadly))
            {
                return "NoPath".Translate();
            }

            if (!ignoreReserveAndReachable && !p.CanReserve(parent, 1, -1, null, forced))
            {
                Pawn pawn = p.Map.reservationManager.FirstRespectedReserver(parent, p) ?? p.Map.physicalInteractionReservationManager.FirstReserverOf(parent);
                if (pawn != null)
                {
                    return "ReservedBy".Translate(pawn.LabelShort, pawn);
                }

                return "Reserved".Translate();
            }

            if (Props.userMustHaveHediff != null && !p.health.hediffSet.HasHediff(Props.userMustHaveHediff))
            {
                return "MustHaveHediff".Translate(Props.userMustHaveHediff);
            }

            List<ThingComp> allComps = parent.AllComps;
            for (int i = 0; i < allComps.Count; i++)
            {
                if (allComps[i] is CompUseEffect compUseEffect)
                {
                    AcceptanceReport result = compUseEffect.CanBeUsedBy(p);
                    if (!result.Accepted)
                    {
                        return result;
                    }
                }
            }

            return true;
        }

    }
}
