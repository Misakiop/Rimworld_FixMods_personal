using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Verse;
using Verse.AI;
using static HarmonyLib.Code;

namespace Meow
{
    //[HarmonyPatch(typeof(JobGiver_GetEnergy))]
    //[HarmonyPatch("ShouldAutoRecharge")]
    //public static class Patch_MechNeedEnergy
    //{
    //    [HarmonyPostfix]
    //    public static void Postfix(Pawn pawn, ref bool __result)
    //    {
    //        var hd = (Hediff_MechBattery)pawn.health?.hediffSet?.GetFirstHediffOfDef(MechBatteryDefs.Hediff_MechBattery);
    //        if (hd != null && hd.innerContainer.Count > 0)
    //        {
    //            var ic = hd.innerContainer;
    //            for (int i = 0; i < ic.Count; i++)
    //            {
    //                if (ic[i] is Thing_MechBattery thingBattery)
    //                {
    //                    if (thingBattery.Comp_MechBattery.Energy > 0)
    //                    {
    //                        __result = false;
    //                        return;
    //                    }
    //                }
                    
    //            }
    //        }
    //    }
    //}

    [HarmonyPatch(typeof(JobGiver_GetEnergy_Charger))]
    [HarmonyPatch("TryGiveJob")]
    public static class Patch_TakeBatteryJobGiver
    {
        public static bool ShouldAutoRecharge(Pawn pawn)
        {
            Need_MechEnergy energy = pawn.needs.energy;
            if (energy == null)
            {
                return false;
            }

            // 原版判定：机械体自身能量还够，就不张罗换电
            if (energy.CurLevel > (float)JobGiver_GetEnergy.GetMinAutorechargeThreshold(pawn))
            {
                return false;
            }

            // 已经装着还有电的电池：不用换
            var hd = pawn.health?.hediffSet?.GetFirstHediffOfDef(MechBatteryDefs.Hediff_MechBattery) as Hediff_MechBattery;
            if (hd != null)
            {
                var ic = hd.GetDirectlyHeldThings();
                for (int i = 0; i < ic.Count; i++)
                {
                    var b = ic[i] as Thing_MechBattery;
                    if (b != null && b.Comp_MechBattery != null && b.Comp_MechBattery.EnergyPercent > 0.1f)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        [HarmonyPrefix]
        public static bool Prefix(Pawn pawn, ref Job __result)
        {
            if (!ShouldAutoRecharge(pawn))
            {
                __result = null;
                return false;
            }

            var battery = JobGiver_GetEnergy_TakeBattery.GetClosestBattery(pawn, forced: false);
            if (battery != null)
            {
                Job job = JobMaker.MakeJob(MechBatteryDefs.TakeMechBattery, battery);
                //job.overrideFacing = Rot4.South;

                __result = job;
                return false;
            }

            return true;
        }
    }
}
