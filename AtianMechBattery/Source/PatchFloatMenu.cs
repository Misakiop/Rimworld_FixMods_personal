using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI;
using static RimWorld.MechClusterSketch;

namespace Meow
{
    //[HarmonyPatch(typeof(FloatMenuMakerMap), "AddUndraftedOrders", new Type[] { typeof(Vector3), typeof(Pawn), typeof(List<FloatMenuOption>) })]
    //public static class Patch_AddUndraftedOrders
    //{
    //    [HarmonyPostfix]
    //    public static void Postfix(Vector3 clickPos, Pawn pawn, List<FloatMenuOption> opts)
    //    {
    //        AddRemoveBatteryOrder(clickPos, pawn, opts);
    //    }

    //    public static void AddRemoveBatteryOrder(Vector3 clickPos, Pawn pawn, List<FloatMenuOption> opts)
    //    {
    //        if (!pawn.IsPlayerControlled && !pawn.Faction.IsPlayerSafe())
    //            return;

    //        foreach (LocalTargetInfo current in GenUI.TargetsAt(clickPos, TargetingParameters.ForPawns(), true))
    //        {
    //            if (current.Pawn == pawn)
    //            {
    //                var need = pawn.needs?.AllNeeds?.FirstOrDefault(n => n.def == MechBatteryDefs.MechEnergy) ?? null;
    //                if (need != null && pawn.health != null)
    //                {
    //                    if (pawn.health.hediffSet.HasHediff(MechBatteryDefs.Hediff_MechBattery))
    //                    {
    //                        opts.Add(new FloatMenuOption("Meow.RemoveHediffBattery".Translate(), () => {
    //                            var hd = (Hediff_MechBattery)pawn.health.hediffSet.GetFirstHediffOfDef(MechBatteryDefs.Hediff_MechBattery);
    //                            pawn.health.RemoveHediff(hd);
    //                        }, MenuOptionPriority.Low));
    //                    }
    //                }
    //            }
    //        }
    //    }

    //}

    //[HarmonyPatch(typeof(FloatMenuMakerMap), "AddDraftedOrders", new Type[] { typeof(Vector3), typeof(Pawn), typeof(List<FloatMenuOption>) , typeof(bool)})]
    //public static class Patch_AddDraftedOrders
    //{
    //    [HarmonyPostfix]
    //    public static void Postfix(Vector3 clickPos, Pawn pawn, List<FloatMenuOption> opts)
    //    {
    //        Patch_AddUndraftedOrders.AddRemoveBatteryOrder(clickPos, pawn, opts);
    //    }
    //}
}
