using HarmonyLib;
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
    [HarmonyPatch(typeof(StorageSettings), nameof(StorageSettings.AllowedToAccept), new Type[] { typeof(Thing)})]
    public static class Patch_StorageAcceptBattery
    {
        [HarmonyPostfix]
        public static void Postfix(ref StorageSettings __instance, ref Thing t, ref bool __result)
        {
            if (__instance.owner is Building_StorageMachBattery && t is Thing_MechBattery battery && battery.Comp_MechBattery.IsFull)
            {
                __result = false;
            }
        }

    }
}
