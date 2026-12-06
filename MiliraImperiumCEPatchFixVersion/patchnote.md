# patchnote

## 1.0.0

First release.

## 1.0.2

1. Raiders ammo generation stack more reasonable.
   a. `AmmoGenPerMagOverride` set to magazine capacity * 3-5
   b. this makes ammo stack min 200 ~ 1000
   c. Unique weapons ammo stack is set to 1000 (when raider spawns)

2. Fix unpatched melee weapons.
   a. pirate spear
   b. pirate hammer
   c. pirate spear enhanced
   d. pirate hammer enhanced

3. Fix unique weapon
   a. sariel gun
   b. astesia auto cannon II
   c. katia rifle

4. Every apperal have enough weight and bulk capacity. Haedgear also give some bulk and weight capacity.
   a. weight -> 120kg
   b. bulk -> 100

5. Make melee waepons more powerful.
   a. reduced cooldown time of melee weapons.
   b. increased armor penetration of melee weapons.
   c. increased power of melee weapons.

6. minor balance changes.

> Note: This patch is not intended to give electricity shield to Milira Imperium.
> To prevent EMP damage. you will use CE and other mods apperal that give electricity defense.
> Imperium shield is extremely powerful, I think there need some weak point. this is electirc burn.
> Star-ring miho / DMS mech can be beat with Imperium.

* Milira attack can't occured Friendly Fire. (without explosion) When test, be aware of this.

## 1.0.3

1. unique weapon adjust
 a. sariel sickle
   * main target dmg increase and AOE dmg decrease
 b. astesia auto cannon II
   * dmg increase and shot range, mode change now disabled (CE has optional ammo select feature. use it)
 c. katia rifle
   * burst fire set to 4 and aimedBurstShotCount set to 2. range increase.
   * cannon mode now consume 10 ammo per shot.

2. apparel adjustments
 a. sariel armor
 b. sariel deco > two item is unique and end-game appreal. adjust like that.
 c. retro naval uniform
 d. feather deco > stronger than normal item. (give bonus to defeat lydia)

3. minor balance changes.

4. taran plasma gun is now mortar weapon. (not direct fire weapon)

## 1.0.4

1. Sariel sickle (`Milira_Sickle_Sariel`)
   CE cone AOE via `MiliraCE.Verb_MeleeAttackCE_AOE`; removed surprise/extraMeleeDamages; `Cut_Sariel` (MI_Cut + 4× structure).
   works well with AOE verb. But sariel melee attack is not able to `friendly fire` (be aware of this).

2. CE + Milira wing flight fix (`MiliraImperiumCE.dll`) — corrected targets.
   a. Zero `Pawn_DrawTracker.FlightYOffset` during Milira wing flight.
   b. Zero `Pawn_FlightTracker.PositionOffsetFactor` so CE `CollisionVertical` no longer raises airborne hitboxes.
   c. Fallback postfix on `CollisionVertical.CalculateHeightRange` strips any remaining flying height bonus.
   d. source is now upload in gitlab. ( <https://lab.i4624.info/public-space/miliraimperiumce> )

   > this patch is fully AI generated. I've been read of it but I'm not fully understanding C# pawndrawing harmony patch. `Patch_Pawn_DrawTracker_FlightYOffset` is core part of this patch.
   > Acutally. CE is hard to target airbone thing. because drawbox is their heatbox. Pawn is very hard to target these airbone(Y axis is over the ground) thing. Normally, these target using shotgun pellet and Thermobaric weapon is main works. But Milira have 100mm+ RHA and extremely fast. It is meaningless to fight with ranged weapon against lydia.

3. patch error fix
   a. somewhere `Patch OperationAdd` is typed. fix it.

4. now may be able to fight lydia. and flying Milira is able to hit without shooting angle.

## 1.0.5

1. Milira_TaranPlasmaGun mortar fixed
  a. add chargeSpeeds and projectile gravity setting 80 -> 120

2. Ranged Weapon adjust
  a. energy weapon more useful
  b. charge rifle and Havoc RPM increased
  c. peacekeepr focused use Laser CE projectile (now become hitscan

3. shield is more weaker

## 1.0.6

1. fix peacekeeper Underbarrel (mode change) works
 now this weapon treated as Chargeable

## 1.0.7

1. statbase multiplyer test

## 1.0.8

1. ranged weapon adjust (ticksBetweenBurstShots and burstShotCount
    a. Milira_MarksmanGaussrifle
    b. Milira_GaussAutorifle
    c. Milira_ChargeRifle
    d. Milira_Rifle_Katia_II
    e. Milira_LeverRailgun
    f. Milira_GaussRevolver

    > this can make early step weapon is not weird. And 1 shot can not consume all ammo.

2. make most weapon can did singleShot.

## 1.0.9

1. Fix `Milira_PrinterGun` equipment tab crash (Projectile / caliber UI)
   a. Strip leftover `CompProperties_RangeWeaponVerbSwitch_EnergyPassive` that still pointed at vanilla `MiliraBullet_RayPistol`
   b. Fix `Bullet_Milira_LaserPistol` (removed erroneous Bomb:180 secondary; retuned to pistol-tier)

2. Imperium Milian runtime weapon ammo (C# Harmony)
   After Imperium `ReplaceWeapon_Imperium` / `ReplaceWeapon_Pirate` swaps in an
   Imperium gun, add ~5 spare magazine loads for that weapon's CE ammoSet.
   Existing Milian particle cells in inventory are **not** removed.

   Do **not** override vanilla Milian `weaponTags` — Imperium/Pirate difficulty
   settings control whether Milians get Imperium weapons at spawn.

3. Remove leftover `Patches/Chelydridae_Shield.xml` (from Thebslg-era optional vehicle shield).
   It ran whenever DMS Chelydridae tank def existed, but required missing `ChelydridaeShield`
   C# types — broke Vehicle Framework / DMS Motorized startup. Unrelated to Imperium CE.

## 1.0.12

CE armor and penetration retuned toward vanilla Imperium ratios. Damage, RPM, and range of carry guns are unchanged except Peacekeeper scatter and the printer pistol's leftover bomb.

1. Armor is one layer, so a standard combat suit sits a little above Milira CE Valkyr (24 mm / 40 MPa).
   Vanilla Imperium sharp 0.90 (marine, heavy, retro knight, and their helmets) is 30 mm / 50 MPa.
   Other pieces keep the author's vanilla sharp ratios: cloth and dresses about 8–17 mm, shadow and naval 13 mm, elite pirate armor 45 mm, pirate armor 39 mm, dark warrior 63 mm / 105 MPa.
   Sariel armor follows vanilla 0.50, so it is a light suit (17 mm), not the old 95 mm plate.

2. Carry guns are a step above the vanilla CE analogue, and blunt MPa was cut with sharp so kinetics do not ignore the new armor.
   Volt and printer pistol 16 mm. Ci autorifle and lever rail 18 mm. Autorifle 22 mm. HAVOC and charge rifle 24 mm. Devotion 22 mm.
   Marksman 32 mm / 48 MPa. Wingman 28 mm. Gauss HMG 36 mm. Shotgun pellets 10 mm, Hellfire 16 mm.
   Against 30 mm marine that is partial to full penetration. Dark warrior (63 mm) takes partial damage from service rifles and solid damage from marksman and melee.
   Sariel semi 40 mm, sniper 70 mm. Katia rifle 28 mm (charged 34). Katia cannon direct hit 32–48 mm; explosive payload unchanged. Greatbow 42 mm.

3. Peacekeeper rapid/scatter is Volt-tier: 13 damage, 16 mm, ray 6, bomb 6 (charged 15 / 18 mm). Focused mode keeps its damage and drops to 36 mm (charged 42 mm).
   Printer pistol sharp pen is 16 mm, and the leftover Bomb 180 secondary is removed.

4. Melee penetration is about 50% above a CE monosword (edge 18 mm, point 25 mm).
   Quality legendary multiplies melee pen by 1.5, so a normal Imperium thrust (38 mm) matches a legendary persona monosword point, and a legendary Imperium thrust is about 57 mm.
   Standard cut 27 mm, thrust 38 mm. Unique and pirate blades about 32–46 mm. Pirate hammer blunt 192 MPa (enhanced 230), near a CE zeushammer (160) rather than the old 365 / 1035.

5. Anti-materiel railgun sharp pen is 105 mm (blunt unchanged) so it still partial-pens ~200 mm plates the way a 30 mm sabot does.
   Astesia, Astesia II, plasma cannon, taran, and turrets were not retuned.

## 1.0.13

Service guns moved to 46–60 mm sharp. Civilian guns sit at 35 mm. Direct damage came down with the penetration, because CE only keeps `(pen − armor) / pen` of the sharp damage once pen exceeds armor.

1. `StuffEffectMultiplierArmor` on Imperium apparel is 0. The listed mm is the worn rating. Solar-forged steel no longer adds on top of the 30 mm marine plate.

2. Service lasers, blunt stays ~2 MPa. HAVOC 22 damage / 58 mm. Charge rifle 22 / 60 mm. Devotion 16 / 52 mm. Volt and Peacekeeper scatter 11 / 46 mm (charged scatter 13 / 50 mm). Peacekeeper focused 42 / 60 mm (charged 48 / 60 mm).
   Military kinetics: autorifle 24 / 52 mm, marksman 36 / 58 mm, HMG 32 / 60 mm, Hellfire pellet 16 / 48 mm.

3. Civilian guns, 35 mm, so a shot just clears 30 mm marine and guard plate and keeps about 14% of its damage. Ci 24 damage, lever rail 36, wingman 28, printer pistol 18, DBS pellet 9. Legendary quality multiplies ranged pen by 1.15, so a legendary civilian gun is about 40 mm.

4. A +75% armor buff on 30 mm plate is 52.5 mm. A normal 60 mm service round keeps about 12% of its damage. The same gun at legendary quality (69 mm) keeps about 24%.

5. Unique rifles stay above the new service line. Sariel semi 66 mm (charged 72), sniper 84 mm (charged 92). Katia rifle 64 mm (charged 70). Greatbow 64 mm and damage 48. AMR 105 mm, Astesia, plasma, and turrets unchanged.

## 1.0.14

CE quality multiplies both sharp and blunt armor: awful 0.6, poor 0.8, normal 1, good 1.15, excellent 1.3, masterwork 1.5, legendary 1.75. It multiplies the sum of the base and the material. 1.0.13 ignored that, so a legendary marine plate was 52.5 mm and Volt, Devotion, and every 35 mm civilian gun dealt no sharp damage to it. A failed sharp pen on a laser also has no blunt backup (blunt stays ~2 MPa).

1. Combat suits keep a base floor and gain a small material bonus. Marine, heavy, retro knight, elite pirate, pirate, shadow, hunter, and naval use `StuffEffectMultiplierArmor` 2. Other clothes use 1.2. Cloth still wears the base (marine 30 mm / 50 MPa). Sunplate on marine is 32.5 mm / 51.5 MPa. Excellent, which is what space marines and guards spawn with, is 42 mm / 67 MPa. Legendary sunplate is 57 mm / 90 MPa. Plasteel legendary is about 60 mm. Dark warrior and Sariel stay fixed ratings, then quality still applies: excellent dark warrior 82 mm, legendary 110 mm.

2. Service sharp pen moved up so a normal gun still chips legendary sunplate marine. Volt and Peacekeeper scatter 72 mm, Devotion 74 mm, HAVOC 78 mm, autorifle 76 mm, Hellfire 72 mm. Charge rifle, Gauss HMG, and Peacekeeper focused 96 mm. Marksman 96 mm. A 96 mm round keeps about 41% of its damage on legendary sunplate marine (57 mm) and about 15% on excellent dark warrior (82 mm). Legendary dark warrior (110 mm) still stops service sharp. Carry-gun blunt stays under that plate, so sharp is the stat that matters.

3. Civilian guns are 50 mm. That clears normal sunplate marine (32.5 mm, about 35% of damage) and still chips excellent marine (42 mm, about 15%). It stops on legendary marine. The old 35 mm band stopped on good quality once material was added back.

4. Unique rifles stay a step above the service line. Sariel semi 96 mm (charged 104), sniper 100 mm (charged 108). Katia rifle 96 mm (charged 104). Greatbow 96 mm. AMR 105 mm, Astesia, plasma, and turrets unchanged. Melee was not retuned: a 38 mm thrust stops on excellent marine (42 mm). A legendary thrust is 57 mm, which ties legendary sunplate marine and therefore also stops.

5. The steep quality curve was checked against an in-game pair of about 28 mm / 60 MPa at normal and about 50 mm / 108 MPa at legendary (about ×1.80). The CE def factor is ×1.75, which is 49 mm / 105 MPa from that same pair. At ×1.80 a legendary sunplate marine is 58.5 mm / 93 MPa. Volt 72 mm still keeps about 19% of its damage, and a 96 mm service rifle keeps about 39%. Legendary dark warrior at ×1.80 is 113 mm and still stops service sharp.

## 1.0.15

Service sharp pen came down from 96 mm. Legendary plate is now a durability fight, and the ammo benchmarks are 20x102mm NATO including sabot, and 30x173mm NATO excluding sabot.

1. Marine, heavy, and retro knight (body and helmet) use a cataphract-level floor plus a material coefficient. Base 28 mm / 60 MPa, `StuffEffectMultiplierArmor` 8. Cloth stays on that floor. Sunplate is 38 mm / 66 MPa. Plasteel is 44 mm / 84 MPa. Steel is 36 mm. Legendary multiplies by 1.75, so sunplate legendary is 66.5 mm / 115 MPa and plasteel legendary is 77 mm.

2. Sunplate legendary stops 20x102mm NATO sabot (53 mm) and AP (30 mm). 30x173mm NATO AP (70 mm) keeps about 5% of its sharp damage. 30x173mm HE (35 mm) stops. 30x173mm sabot (123 mm) is outside this rule and keeps about 46%. Plasteel legendary stops the 70 mm AP as well, which is the reason to craft above sunplate. Blunt on these rounds is 1029–3849 MPa, and legendary blunt near 115 MPa does not stop it. A sharp stop still leaves a residual blunt hit.

3. Service guns sit under sunplate legendary and at or under 10% damage on sunplate masterwork (57 mm). Volt and Peacekeeper scatter 58 mm (about 2%). Devotion, autorifle, Hellfire, and charged scatter 60 mm (about 5%). HAVOC, charge rifle, Gauss HMG, marksman, and Peacekeeper focused 62 mm (about 8%). At full durability a 62 mm round does no sharp damage to sunplate legendary. Armor rating stays full down to 80% HP, then falls. The same round starts to penetrate around 76% HP and keeps about half its damage near 50% HP.

4. Civilian guns are 22 mm and hit softer than service guns. Ci 12 damage, lever rail 16, wingman 12, printer pistol 8, DBS pellet 4. A steel CE armor vest is 8 mm and a simple helmet is 4 mm, so these still fight rimworld pirates. They stay under the 58–62 mm service line.

5. Sariel semi 78 mm (charged 84), sniper 90 mm (charged 96). Katia rifle 78 mm (charged 84). Greatbow 76 mm. A 78 mm unique keeps about 15% of its damage on sunplate legendary. AMR 105 mm, Astesia, plasma, and turrets unchanged. Dark warrior stays a fixed suit at 80 mm / 139 MPa (legendary about 140 mm) and is above the service line.

## 1.0.16

Apparel inside one research now shares a band, so a coat and its mask are not a different armor class. Marine, heavy, and retro knight plate stay at base 28 mm / 60 MPa, multiplier 8 (sunplate 38 mm).

1. Imperium Attire. Fabric clothes, hats, the thermal suit, and the safety helmet share base 10 mm / 24 MPa, multiplier 4. Hyperweave wears 14 mm. Cloth stays on the 10 mm floor.

2. Doctrine: Space Combat. Naval uniform, tactical headset, combatant suit, and combatant mask are base 16.5 mm / 46.9 MPa, multiplier 6 (sunplate 24 mm). The combatant coat and navigator uniform are fabric, base 18 mm / 42.4 MPa, multiplier 6 (hyperweave 24 mm).

3. Doctrine: Retro Culture field clothes. Hunter suit and helmet, retro naval uniform, and feather deco are base 22 mm / 51 MPa, multiplier 6 (hyperweave 28 mm). The retro knight plate stays with the marine line.

4. Doctrine: Boarding Action. Poseidon headset is base 24 mm / 66.9 MPa, multiplier 8 (sunplate 34 mm), next to the 38 mm marine helmet.

5. Doctrine: Special Operations. The ghost suit's description says it rivals power armor. The suit is fabric, base 28 mm / 65 MPa, multiplier 8 (hyperweave 36 mm, cloth floor 28 mm). The tactical goggles are metallic, base 26 mm / 71 MPa, multiplier 8 (sunplate 36 mm).

6. Sariel's dress and hair deco are a fixed unique, 52 mm / 111 MPa, with no material term. Legendary is 91 mm / 194 MPa. That stops 20x102mm sabot and stops 30x173mm AP. The celestial dress and its hair deco are the Sariel-memory replica of the same look: base 34 mm / 76.7 MPa, multiplier 6, hyperweave 40 mm, legendary hyperweave 70 mm. The original gown stays above the replica.

## 1.0.17

Imperium Attire stays under CE marine armor (20 mm / 45 MPa). Cloth work clothes are now base 16 mm / 36 MPa, multiplier 3. Hyperweave wears 19 mm / 40.5 MPa. That stops a rimworld pirate's rifle AP: 5.56 mm AP is 12 mm, 7.62 mm NATO AP is 14 mm, and a revolver AP is 12 mm. 5.56 mm sabot (21 mm) still gets through. Putting these clothes above marine would land them on the space-combat uniform (24 mm).

## 1.0.18

Neutronium fabric is 2.5 mm sharp and 2.4 MPa blunt. Milira CE sets sunplate to 2.5 mm / 5.5 MPa, so a sunplate retro knight is 48 mm / 104 MPa. Fabric pieces on a lower multiplier could not reach that with the same sharp coefficient, and the blunt coefficient is less than half of sunplate, so the blunt floor had to rise with the multiplier. Imperium Attire is unchanged. Service gun penetration is unchanged.

1. Retro Culture fabric. Hunter suit, hunter helmet, retro naval uniform, and feather deco are base 23 mm / 80 MPa, multiplier 10. Neutronium fabric wears 48 mm / 104 MPa, tying sunplate knight plate. Hyperweave wears 33 mm / 95 MPa. Devilstrand wears 28 mm / 81 MPa. Cloth stays on 23 mm / 80 MPa.

2. Ghost suit sharp is unchanged: base 28 mm, multiplier 8, neutronium fabric 48 mm. Blunt base rises from 65 to 84.8, so neutronium fabric blunt is 104 MPa and ties sunplate marine plate. Hyperweave stays 36 mm / 96.8 MPa. The suit still rivals power armor only in neutronium fabric; sunplate tactical goggles remain 46 mm / 115 MPa.

3. Asteria navigator uniform sharp is unchanged. Neutronium fabric is 33 mm, beside the naval sunplate uniform at 31.5 mm. Blunt base rises from 42.4 to 65.5, so neutronium fabric blunt is 79.9 MPa and ties that uniform. The combat coat is leather only, so neutronium fabric cannot be applied, and its armor is unchanged.

4. Celestial dress and hair deco sharp stay at base 34 mm, multiplier 6. Neutronium fabric is 49 mm. Blunt base rises from 76.7 to 93.6, so neutronium fabric blunt is 108 MPa. Sariel's dress stays the fixed unique at 52 mm / 111 MPa, above the replica.

## 1.0.19

Lydia's coat and feather are fixed armor with no hit points, and her pawn kind forces legendary quality. The old 79.8 mm / 138.6 MPa therefore wore as 140 mm / 243 MPa and never fell, so a legendary service rifle (71 mm) stopped completely.

Both pieces are now 30 mm / 52 MPa. Legendary quality wears them as 52.5 mm / 91 MPa. A legendary HAVOC or charge rifle (71 mm) keeps about 26% of its sharp damage. A legendary Volt (67 mm) keeps about 21%. A normal 62 mm service rifle keeps about 15%. A legendary Sariel semi-auto (90 mm) keeps about 42%, and a legendary Sariel sniper (104 mm) keeps about 49%. Her shield is unchanged.

## 1.0.20

The corpse-aura damage reduction is not part of this balance. A cleared map leaves IncomingDamageFactor at 1, and the shield is the layer that makes Lydia last.

Her deflector shield caps the damage used for energy loss at 1, then multiplies by 0.05, so every ranged hit costs 0.05 energy whether it is a pistol or a 30x173mm shell. While energy remains, the hit is absorbed and does not reach armor. Energy max is 15, which is 300 hits. Recharge is 0.05 per second, one hit restored per second. A gun slower than that does not drain the bar. A burst faster than one round a second spends the bar in 300 hits plus the recharge earned during the burst. Breaking the shield still takes 20 seconds, and it comes back at 0.2 energy.

After the shield drops, 30x173mm AP meets 52.5 mm / 91 MPa for about 50 damage. Blunt armor is left at 91 MPa. Stopping that shell's 3849 MPa blunt would take blunt armor at or above 3849, which would also stop rifles and melee. The kill window is the broken shield, not a higher blunt rating.

## 1.0.21

The 15 energy shield absorbed 300 hits of any size, which was too much. Armor now carries more of the fight and the shield is smaller.

Lydia's coat and feather are base 48.57 mm / 137.14 MPa. Legendary quality, which she always has, wears them as 85 mm / 240 MPa. Civilian guns stay stopped. A legendary service rifle at 71 mm also stops on sharp. A legendary Sariel sniper at 104 mm keeps about 18% of its sharp damage. 30x173mm AP at 70 mm stops on sharp, and the residual blunt is about 32 after 240 MPa, down from about 34 with no blunt armor. Two of those still break a 60 HP torso. 30x173mm sabot keeps about 48 total.

Shield energy is 4 and recharge is 0.02 per second. A ranged hit still costs 0.05, so the bar is 80 hits before recharge. A one-round-per-second gun breaks it in about 130 hits. The 20 second reset is unchanged.

## 1.0.22

Lydia's shield stays a burst check. A full bar is still 4 energy, and a ranged hit still costs 0.05, so it absorbs 80 shots. Recharge is now 0.01 per second, one shot every 5 seconds, and that regen keeps running while the shield is taking fire. A gun slower than one round per 5 seconds does not drain the bar. A one-round-per-second gun breaks it in 100 seconds.

When the bar hits zero the shield stays down for 300 ticks (5 seconds) and does not regen during that time. It then comes back at 0.2 energy, which is 5 percent and 4 shots. Filling the remaining 3.8 energy takes 380 seconds. After 120 seconds (7200 ticks) it is at 1.4 energy, 28 shots, not full. The kill is the follow-up fire inside the 5 second window. Armor is unchanged.
