using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RwFixes
{
    public class CompProperties_CoaxCE : CompProperties
    {
        public ThingDef projectileDef;
        public ThingDef ammoDef;
        public int magazineSize = 30;
        public int reloadTicks = 240;
        public int cooldownTicks = 240;
        public int burstShotCount = 2;
        public int ticksBetweenBurstShots = 5;
        public float maxRange = 80f;

        public CompProperties_CoaxCE()
        {
            compClass = typeof(CompCoaxCE);
        }
    }

    /**
     * Coaxial secondary weapon for CE-style turrets.
     *
     * CombatExtended.Building_TurretGunCE derives from RimWorld.Building_Turret
     * (abstract), NOT from Building_TurretGun. The parent must therefore be
     * handled as Building_Turret, and the gun is fetched via the CE class's
     * "Gun" property by reflection (it does not exist on the base class).
     */
    public class CompCoaxCE : ThingComp
    {
        private int ammo;
        private int cooldown;
        private int burstLeft;
        private int ticksToNextShot;
        private int reloadLeft;

        private CompProperties_CoaxCE Props
        {
            get { return (CompProperties_CoaxCE)props; }
        }

        private Building_Turret Turret
        {
            get { return parent as Building_Turret; }
        }

        public int CoaxAmmo { get { return ammo; } }
        public int CoaxMagazine { get { return Mathf.Max(1, Props.magazineSize); } }
        public bool CoaxReloading { get { return reloadLeft > 0; } }
        public int CoaxReloadSeconds { get { return Mathf.CeilToInt(reloadLeft / 60f); } }
        public float CoaxRatio { get { return Mathf.Clamp01((float)ammo / (float)CoaxMagazine); } }
        public string CoaxAmmoLabel { get { return (Props.ammoDef != null) ? Props.ammoDef.label : "弹药"; } }

        public void TryReloadNow()
        {
            Building_Turret t = Turret;
            if (t != null)
            {
                StartReload(t);
            }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Log.Warning("[RW_Fixes] coax comp on " + (parent.def != null ? parent.def.defName : "?")
                + " ammoDef=" + (Props.ammoDef != null ? Props.ammoDef.defName : "NULL"));
        }

        private static Thing GetGun(Building_Turret t)
        {
            System.Reflection.PropertyInfo p = t.GetType().GetProperty("Gun",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (p == null)
            {
                return null;
            }
            return p.GetValue(t, null) as Thing;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref ammo, "coaxAmmo", 0);
            Scribe_Values.Look(ref cooldown, "coaxCooldown", 0);
            Scribe_Values.Look(ref reloadLeft, "coaxReloadLeft", 0);
        }

        public override void CompTick()
        {
            Building_Turret t = Turret;
            if (t == null || !t.Spawned || t.Map == null)
            {
                return;
            }

            if (reloadLeft > 0)
            {
                reloadLeft--;
                if (reloadLeft == 0)
                {
                    ammo = CoaxMagazine;
                    Messages.Message("同轴副炮装填完成。", t, MessageTypeDefOf.PositiveEvent, false);
                }
                return;
            }

            if (ammo < CoaxMagazine && parent.IsHashIntervalTick(180))
            {
                TryPullFromHub(t);
            }

            if (cooldown > 0)
            {
                cooldown--;
            }

            if (burstLeft > 0)
            {
                if (ticksToNextShot > 0)
                {
                    ticksToNextShot--;
                }
                if (ticksToNextShot <= 0)
                {
                    FireShot(t);
                    burstLeft--;
                    if (burstLeft > 0)
                    {
                        ticksToNextShot = Mathf.Max(1, Props.ticksBetweenBurstShots);
                    }
                    else
                    {
                        cooldown = Props.cooldownTicks;
                    }
                }
                return;
            }

            if (ammo > 0 && cooldown <= 0)
            {
                LocalTargetInfo target = t.CurrentTarget;
                if (target.IsValid && target.Cell.DistanceTo(t.Position) <= Props.maxRange)
                {
                    burstLeft = Mathf.Max(1, Props.burstShotCount);
                    ticksToNextShot = 0;
                }
            }
        }

        private void FireShot(Building_Turret t)
        {
            LocalTargetInfo target = t.CurrentTarget;
            if (!target.IsValid || t.Map == null || Props.projectileDef == null)
            {
                return;
            }

            Thing gun = GetGun(t);
            Thing projectile = GenSpawn.Spawn(Props.projectileDef, t.Position, t.Map, WipeMode.Vanish);
            if (projectile == null)
            {
                return;
            }

            System.Type pType = projectile.GetType();
            SetField(pType, projectile, "launcher", t);
            SetField(pType, projectile, "equipment", gun);
            SetField(pType, projectile, "equipmentDef", (gun != null) ? gun.def : null);
            SetField(pType, projectile, "intendedTarget", target);
            SetField(pType, projectile, "canTargetSelf", false);

            System.Reflection.MethodInfo launch = null;
            System.Reflection.ParameterInfo[] pars = null;
            System.Reflection.MethodInfo[] methods = pType.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name == "Launch" && methods[i].GetParameters().Length == 3)
                {
                    launch = methods[i];
                    pars = launch.GetParameters();
                    break;
                }
            }
            if (launch == null)
            {
                Log.Warning("[RW_Fixes] coax: no 3-arg Launch on " + pType.FullName);
                projectile.Destroy(DestroyMode.Vanish);
                return;
            }

            ammo--;
            Vector3 drawPos = t.DrawPos;
            object origin;
            try
            {
                origin = Activator.CreateInstance(pars[1].ParameterType, new object[] { drawPos.x, drawPos.z });
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] coax: cannot create origin vector: " + ex.Message);
                projectile.Destroy(DestroyMode.Vanish);
                return;
            }

            try
            {
                launch.Invoke(projectile, new object[] { t, origin, gun });
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] coax: Launch failed: " + ex.Message);
                projectile.Destroy(DestroyMode.Vanish);
            }
        }

        private static void SetField(System.Type type, object obj, string name, object value)
        {
            System.Reflection.FieldInfo f = type.GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (f != null)
            {
                f.SetValue(obj, value);
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (Turret == null)
            {
                yield break;
            }
            yield return new Gizmo_CoaxAmmo(this);
        }

        private static object GetPipeNet(ThingWithComps thing)
        {
            if (thing == null || thing.AllComps == null) return null;
            List<ThingComp> comps = thing.AllComps;
            for (int i = 0; i < comps.Count; i++)
            {
                ThingComp c = comps[i];
                if (c == null) continue;
                System.Type ct = c.GetType();
                if (ct.Name != "CompResource" && ct.Name != "CompTurretConnector") continue;
                System.Reflection.PropertyInfo pi = ct.GetProperty("PipeNet",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.FlattenHierarchy);
                if (pi == null) continue;
                try { return pi.GetValue(c, null); } catch (Exception) { }
            }
            return null;
        }

        private static int RoundsPerItem(ThingDef ammoDef)
        {
            if (ammoDef == null) return 1;
            System.Reflection.FieldInfo f = ammoDef.GetType().GetField("ammoCount",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (f == null || f.FieldType != typeof(int)) return 1;
            int n = (int)f.GetValue(ammoDef);
            return n > 0 ? n : 1;
        }

        private Building FindConnectedHub(Building_Turret t, object myNet)
        {
            ThingDef hubDef = DefDatabase<ThingDef>.GetNamedSilentFail("TPCE_AmmoHub");
            if (hubDef == null) return null;
            List<Building> list = t.Map.listerBuildings.AllBuildingsColonistOfDef(hubDef);
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (!ReferenceEquals(GetPipeNet(b), myNet)) continue;
                return b;
            }
            return null;
        }

        /** Trickle rounds from a connected Ammo Artery (Turret Pipeline) hub, mirroring its behaviour. */
        private void TryPullFromHub(Building_Turret t)
        {
            if (Props.ammoDef == null || t.Map == null) return;
            int need = CoaxMagazine - ammo;
            if (need <= 0) return;
            object myNet = GetPipeNet(t);
            if (myNet == null) return;
            Building hub = FindConnectedHub(t, myNet);
            if (hub == null) return;
            int per = RoundsPerItem(Props.ammoDef);
            int want = Mathf.Min(need, Mathf.Max(1, Mathf.CeilToInt(CoaxMagazine * 0.25f)));
            int itemsNeeded = Mathf.CeilToInt(want / (float)per);
            int taken = 0;
            foreach (IntVec3 cell in GenAdj.OccupiedRect(hub))
            {
                List<Thing> things = t.Map.thingGrid.ThingsListAt(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing th = things[i];
                    if (th == null || th.def != Props.ammoDef || th.stackCount <= 0) continue;
                    int n = Mathf.Min(itemsNeeded - taken, th.stackCount);
                    if (n <= 0) break;
                    Thing split = th.SplitOff(n);
                    if (split == null) continue;
                    split.Destroy(DestroyMode.Vanish);
                    taken += n;
                    if (taken >= itemsNeeded) break;
                }
                if (taken >= itemsNeeded) break;
            }
            if (taken <= 0) return;
            ammo += Mathf.Min(need, taken * per);
        }

        private void StartReload(Building_Turret t)
        {
            if (reloadLeft > 0)
            {
                Messages.Message("同轴副炮正在装填中。", t, MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (Props.ammoDef == null)
            {
                Messages.Message("同轴副炮没有配置弹药。", t, MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (ammo >= CoaxMagazine)
            {
                Messages.Message("同轴副炮弹药已满。", t, MessageTypeDefOf.RejectInput, false);
                return;
            }

            int need = CoaxMagazine - ammo;
            int got = 0;
            List<Thing> stacks = t.Map.listerThings.ThingsOfDef(Props.ammoDef);
            for (int i = 0; i < stacks.Count && got < need; i++)
            {
                Thing stack = stacks[i];
                if (stack == null || stack.Destroyed || stack.stackCount <= 0 || stack.IsForbidden(Faction.OfPlayer))
                {
                    continue;
                }
                int take = Mathf.Min(need - got, stack.stackCount);
                Thing split = stack.SplitOff(take);
                if (split != null)
                {
                    split.Destroy(DestroyMode.Vanish);
                    got += take;
                }
            }

            if (got <= 0)
            {
                TryPullFromHub(t);
                if (ammo > 0)
                {
                    Messages.Message("已从弹药枢纽补充" + ammo + "发同轴副炮弹。", t, MessageTypeDefOf.PositiveEvent, false);
                    return;
                }
                Messages.Message("没有可用的" + Props.ammoDef.label + "（需要先在装填台制作，或接入弹药枢纽）。", t, MessageTypeDefOf.RejectInput, false);
                return;
            }

            ammo += got;
            reloadLeft = Props.reloadTicks;
            Messages.Message("开始装填同轴副炮（" + got + " 发）。", t, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    /**
     * CE-style ammo bar for the coaxial secondary: shows "current / max",
     * fills the bar proportionally, and clicking starts the reload.
     */
    public class Gizmo_CoaxAmmo : Gizmo
    {
        private CompCoaxCE comp;

        public Gizmo_CoaxAmmo(CompCoaxCE comp)
        {
            this.comp = comp;
        }

        public override float GetWidth(float maxWidth)
        {
            return 132f;
        }

        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            Rect rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), 75f);
            bool over = Mouse.IsOver(rect);

            Widgets.DrawBoxSolid(rect, over ? new Color(0.28f, 0.28f, 0.28f, 0.95f) : new Color(0.17f, 0.17f, 0.17f, 0.95f));

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            Widgets.Label(new Rect(rect.x + 4f, rect.y + 2f, rect.width - 8f, 18f), "同轴副炮");

            Rect bar = new Rect(rect.x + 4f, rect.y + 22f, rect.width - 8f, 20f);
            Widgets.DrawBoxSolid(bar, new Color(0.08f, 0.08f, 0.08f, 0.95f));
            float ratio = comp.CoaxRatio;
            if (ratio > 0f)
            {
                Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * ratio, bar.height),
                    new Color(0.28f, 0.60f, 0.34f, 0.95f));
            }

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(bar, comp.CoaxAmmo + " / " + comp.CoaxMagazine);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.LowerCenter;
            string status;
            if (comp.CoaxReloading)
            {
                status = "装填中 " + comp.CoaxReloadSeconds + "s";
            }
            else if (comp.CoaxAmmo <= 0)
            {
                status = "空 · 点击装填";
            }
            else
            {
                status = "点击装填";
            }
            Widgets.Label(new Rect(rect.x, rect.y + 46f, rect.width, 26f), status);

            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            if (over)
            {
                TooltipHandler.TipRegion(rect, "同轴副炮：" + comp.CoaxAmmo + " / " + comp.CoaxMagazine
                    + "\n弹药：" + comp.CoaxAmmoLabel + "\n点击从附近库存装填（240 tick），装填完成后自动向炮塔目标射击。");
            }

            if (Widgets.ButtonInvisible(rect) && !comp.CoaxReloading)
            {
                comp.TryReloadNow();
                return new GizmoResult(GizmoState.Interacted);
            }
            return new GizmoResult(GizmoState.Mouseover);
        }
    }
}
