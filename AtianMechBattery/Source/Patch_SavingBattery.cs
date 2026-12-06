using HarmonyLib;
using RimWorld;
using Verse;

namespace Meow
{
    /// <summary>
    /// 节电：机械体身上装着强化电池时，能量消耗减半。
    /// 只挂 Need_MechEnergy.FallPerDay 的 getter，纯读，不影响存档。
    /// </summary>
    [HarmonyPatch(typeof(Need_MechEnergy), "get_FallPerDay")]
    public static class Patch_SavingBattery
    {
        public const float SavingMultiplier = 0.5f;

        // Need.pawn 在 1.7 是 protected，用反射拿一次缓存住
        static readonly System.Reflection.FieldInfo PawnField =
            AccessTools.Field(typeof(Need), "pawn");

        public static void Postfix(Need_MechEnergy __instance, ref float __result)
        {
            if (__result <= 0f || PawnField == null)
            {
                return;
            }

            Pawn pawn = PawnField.GetValue(__instance) as Pawn;
            if (pawn == null || pawn.health == null || pawn.Dead)
            {
                return;
            }

            Hediff_MechBattery hd = pawn.health.hediffSet.GetFirstHediffOfDef(MechBatteryDefs.Hediff_MechBattery) as Hediff_MechBattery;
            if (hd == null)
            {
                return;
            }

            ThingOwner holder = hd.GetDirectlyHeldThings();
            if (holder == null)
            {
                return;
            }

            for (int i = 0; i < holder.Count; i++)
            {
                if (holder[i].def == MechBatteryDefs.Meow_MechBatteryEnhanced)
                {
                    __result *= SavingMultiplier;
                    return;
                }
            }
        }
    }
}
