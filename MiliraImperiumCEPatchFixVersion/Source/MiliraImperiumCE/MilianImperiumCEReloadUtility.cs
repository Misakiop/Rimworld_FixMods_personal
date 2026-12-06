using System.Collections.Generic;
using System.Linq;
using CombatExtended;
using RimWorld;
using MiliraImperium;
using UnityEngine;
using Verse;

namespace MiliraImperiumCE;

/// <summary>
/// After Imperium runtime weapon swap, force the equipped weapon's CompAmmoUser
/// to point at the correct AmmoDef from its own ammoSet, then top up spare ammo.
/// Existing inventory items (particle cells etc.) are not removed.
/// </summary>
public static class MilianImperiumCEReloadUtility
{
    private const int DefaultSpareMagazineCount = 5;

    public static void TryAddSpareAmmoForEquippedWeapon(Pawn pawn)
    {
        if (pawn?.equipment == null || pawn.kindDef == null)
        {
            return;
        }

        CompInventory? inventory = pawn.TryGetComp<CompInventory>();
        if (inventory == null)
        {
            return;
        }

        ThingWithComps? primary = pawn.equipment.Primary;
        if (primary == null)
        {
            Log.Message($"[MiliraImperiumCE] {pawn.kindDef.defName}: no primary weapon, skip ammo sync");
            return;
        }

        Log.Message($"[MiliraImperiumCE] {pawn.kindDef.defName}: syncing ammo for {primary.def.defName}");
        SyncAmmoForGun(pawn, primary, inventory);
    }

    private static void SyncAmmoForGun(Pawn pawn, ThingWithComps gun, CompInventory inventory)
    {
        CompAmmoUser? compAmmo = gun.TryGetComp<CompAmmoUser>();
        if (compAmmo == null || !compAmmo.UseAmmo)
        {
            Log.Message($"[MiliraImperiumCE]   {gun.def.defName}: no CompAmmoUser or UseAmmo=false");
            return;
        }

        AmmoSetDef? ammoSet = compAmmo.Props.ammoSet;
        if (ammoSet?.ammoTypes == null || ammoSet.ammoTypes.Count == 0)
        {
            Log.Message($"[MiliraImperiumCE]   {gun.def.defName}: ammoSet null or empty");
            return;
        }

        AmmoDef targetAmmo = PickAmmoFromSet(ammoSet);
        if (targetAmmo == null)
        {
            Log.Message($"[MiliraImperiumCE]   {gun.def.defName}: PickAmmoFromSet returned null");
            return;
        }

        AmmoDef? prevAmmo = compAmmo.CurrentAmmo;
        compAmmo.ResetAmmoCount(targetAmmo);
        Log.Message($"[MiliraImperiumCE]   {gun.def.defName}: ResetAmmoCount {prevAmmo?.defName} -> {targetAmmo.defName}, mag={compAmmo.CurMagCount}/{compAmmo.MagSize}");

        int magSize = Mathf.Max(1, compAmmo.MagSize);
        int desiredRounds = DefaultSpareMagazineCount * magSize;
        const int maxSpareRounds = 500;
        if (desiredRounds > maxSpareRounds)
            desiredRounds = maxSpareRounds;

        int existing = inventory.AmmoCountOfDef(targetAmmo);
        int missing = desiredRounds - existing;
        Log.Message($"[MiliraImperiumCE]   {gun.def.defName}: magSize={magSize} desired={desiredRounds} existing={existing} missing={missing}");

        if (missing <= 0)
        {
            return;
        }

        Thing ammoThing = targetAmmo.MadeFromStuff
            ? ThingMaker.MakeThing(targetAmmo, gun.Stuff)
            : ThingMaker.MakeThing(targetAmmo);
        ammoThing.stackCount = missing;

        inventory.container.TryAdd(ammoThing);
        inventory.UpdateInventory();
        Log.Message($"[MiliraImperiumCE]   {gun.def.defName}: force-added {ammoThing.stackCount}x {targetAmmo.defName}");
    }

    private static AmmoDef PickAmmoFromSet(AmmoSetDef ammoSet)
    {
        var candidates = ammoSet.ammoTypes
            .Select(link => link.ammo)
            .Where(a => a != null && a.alwaysHaulable && !a.menuHidden)
            .ToList();

        if (candidates.Count == 0)
        {
            candidates = ammoSet.ammoTypes
                .Select(link => link.ammo)
                .Where(a => a != null)
                .ToList();
        }

        if (candidates.Count == 0)
        {
            return null!;
        }

        if (candidates.Count == 1)
        {
            return candidates[0];
        }

        AmmoDef? picked = candidates.RandomElementByWeight(a => Mathf.Max(a.generateAllowChance, 0.01f));
        return picked ?? candidates[0];
    }

}
