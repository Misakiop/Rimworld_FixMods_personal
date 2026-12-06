using HarmonyLib;
using MiliraImperium;
using Verse;

namespace MiliraImperiumCE;

[HarmonyPatch(typeof(MiliraImperium_Utility_Milian), nameof(MiliraImperium_Utility_Milian.ReplaceWeapon_Imperium))]
internal static class Patch_ReplaceWeapon_Imperium_Ammo
{
    public static bool Prepare() => ModsConfig.IsActive("Ariandel.MiliraImperium");

    [HarmonyPostfix]
    public static void Postfix(Pawn pawn)
    {
        if (pawn?.kindDef == null || !pawn.kindDef.defName.StartsWith("Milian_Mechanoid_"))
            return;
        MilianImperiumCEReloadUtility.TryAddSpareAmmoForEquippedWeapon(pawn);
    }
}

[HarmonyPatch(typeof(MiliraImperium_Utility_Milian), nameof(MiliraImperium_Utility_Milian.ReplaceWeapon_Pirate))]
internal static class Patch_ReplaceWeapon_Pirate_Ammo
{
    public static bool Prepare() => ModsConfig.IsActive("Ariandel.MiliraImperium");

    [HarmonyPostfix]
    public static void Postfix(Pawn pawn)
    {
        if (pawn?.kindDef == null || !pawn.kindDef.defName.StartsWith("Milian_Mechanoid_"))
            return;
        MilianImperiumCEReloadUtility.TryAddSpareAmmoForEquippedWeapon(pawn);
    }
}
