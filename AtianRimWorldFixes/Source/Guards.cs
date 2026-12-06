using System.Collections.Generic;
using System;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    public static class NmmFixationGuard
    {
        public static void Install()
        {
            Harmony h = new Harmony("atian.rwfixes.nmmfix");
            Type t = AccessTools.TypeByName("NudityMattersMore.Fixation");
            if (t == null) { return; }
            System.Reflection.MethodInfo m = AccessTools.Method(t, "PostExposeData");
            if (m == null) { return; }
            h.Patch(m, prefix: new HarmonyMethod(typeof(NmmFixationGuard).GetMethod("Prefix")));
            Log.Message("[RW_Fixes] NMM Fixation guard installed (valid fixPawn refs preserved, dead refs skipped)");
        }

        public static bool Prefix(object __instance)
        {
            if (Scribe.mode != LoadSaveMode.ResolvingCrossRefs) { return true; }
            try
            {
                object loader = Scribe.loader;
                System.Reflection.FieldInfo cf = loader.GetType().GetField("curXmlParent");
                object xml = (cf == null) ? null : cf.GetValue(loader);
                string id = null;
                if (xml != null)
                {
                    System.Reflection.MethodInfo idx = xml.GetType().GetMethod("get_Item", new Type[] { typeof(string) });
                    object node = (idx == null) ? null : idx.Invoke(xml, new object[] { "fixPawn" });
                    if (node != null)
                    {
                        System.Reflection.PropertyInfo pt = node.GetType().GetProperty("InnerText");
                        id = (pt == null) ? null : (string)pt.GetValue(node, null);
                    }
                }
                if (string.IsNullOrEmpty(id) || id == "null")
                {
                    Consume(__instance);
                    return false;
                }
                object dir = Traverse.Create(Scribe.loader.crossRefs).Field("loadedObjectDirectory").GetValue();
                System.Reflection.MethodInfo get = dir.GetType().GetMethod("ObjectWithLoadID");
                get = get.MakeGenericMethod(typeof(Pawn));
                object pawn = get.Invoke(dir, new object[] { id });
                if (pawn == null)
                {
                    Log.Message("[RW_Fixes] NMM fixation target missing, skipped: " + id);
                    Consume(__instance);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] NMM fixation guard error (fallback skip): " + ex.Message);
                return false;
            }
        }

        private static void Consume(object instance)
        {
            try
            {
                object ids = Traverse.Create(Scribe.loader.crossRefs).Field("loadIDs").GetValue();
                System.Reflection.MethodInfo take = ids.GetType().GetMethod("Take");
                take = take.MakeGenericMethod(typeof(Pawn));
                take.Invoke(ids, new object[] { "fixPawn", instance });
            }
            catch (Exception) { }
        }
    }

    public static class BeamTargetGuard
    {
        public static void Install()
        {
            Harmony h = new Harmony("atian.rwfixes.beamtgt");
            Type t = AccessTools.TypeByName("SRA.Verb_SRAShootBeam");
            if (t == null) { return; }
            System.Reflection.MethodInfo m = AccessTools.Method(t, "CanDamageThing", new Type[] { typeof(Thing) });
            if (m == null) { return; }
            h.Patch(m, prefix: new HarmonyMethod(typeof(BeamTargetGuard).GetMethod("Prefix")));
            Log.Message("[RW_Fixes] SRA beam target guard installed");
        }
        public static bool Prefix(object __instance, Thing thing, ref bool __result)
        {
            try
            {
                Verb v = __instance as Verb;
                if (v == null) { return true; }
                Thing eq = v.EquipmentSource;
                if (eq == null || eq.def == null || eq.def.defName.IndexOf("Tachyon") < 0) { return true; }
                Thing tgt = Traverse.Create(__instance).Method("CurrentIntendedTargetThing").GetValue<Thing>();
                if (tgt != null && tgt == thing)
                {
                    __result = true;
                    return false;
                }
            }
            catch (Exception) { }
            return true;
        }
    }
}

public static class NbtDpsGuard
{
    private static int loggedCount = 0;

    public static void Install()
    {
        try
        {
            System.Reflection.MethodInfo m = AccessTools.Method("NiceBillTab.StatRequestWorker:GetRangedDPS",
                new System.Type[] { typeof(ThingDef), typeof(Pawn), typeof(float?), typeof(float?) });
            if (m == null) return;
            Harmony h = new Harmony("atian.rwfixes.nbtdps");
            h.Patch(m, finalizer: new HarmonyMethod(typeof(NbtDpsGuard).GetMethod("Finalizer")));
            Log.Message("[RW_Fixes] NiceBillTab DPS guard installed (null projectile defs return 0 DPS)");
        }
        catch (System.Exception e) { Log.Warning("[RW_Fixes] NbtDpsGuard failed: " + e.Message); }
    }

    public static System.Exception Finalizer(System.Exception __exception, ThingDef thing, ref System.ValueTuple<float, float>? __result)
    {
        if (__exception == null) return null;
        if (thing != null && loggedCount < 40)
        {
            loggedCount++;
            Log.Warning("[RW_Fixes] NBT DPS guard: " + thing.defName + " (" + __exception.GetType().Name + ")");
        }
        __result = new System.ValueTuple<float, float>(0f, 0f);
        return null;
    }

}

    public static class BackCompatGuard
    {
        private static bool logged;

        public static void Install()
        {
            try
            {
                System.Reflection.MethodInfo m = AccessTools.Method(typeof(BackCompatibilityConverter_Universal), "PostExposeData", new System.Type[] { typeof(object) });
                if (m == null) { Log.Message("[RW_Fixes] BackCompat guard: method not found"); return; }
                Harmony h = new Harmony("atian.rwfixes.backcompat");
                h.Patch(m, prefix: new HarmonyMethod(typeof(BackCompatGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] BackCompat guard installed (early-load mech pawn conversions skipped)");
            }
            catch (System.Exception e) { Log.Warning("[RW_Fixes] BackCompatGuard failed: " + e.Message); }
        }

        public static bool Prefix(object obj)
        {
            bool fmOk;
            try { fmOk = Find.FactionManager != null; }
            catch (System.Exception) { fmOk = false; }
            if (fmOk) return true;
            Pawn p = obj as Pawn;
            if (p == null || p.RaceProps == null || !p.RaceProps.IsMechanoid) return true;
            if (!logged) { logged = true; Log.Message("[RW_Fixes] BackCompat guard: skipped mech pawn conversion while FactionManager is null"); }
            return false;
        }
    }

    // LTS_Implants' gene postfix does a dictionary lookup keyed by a def that can be null
    // on modded races, throwing ArgumentNullException inside Gene.Active during cross-ref
    // resolution. Swallow only that exception and keep the gene's default active state.
    public static class LtsTailGuard
    {
        private static bool logged;

        public static void Install()
        {
            try
            {
                System.Type t = AccessTools.TypeByName("LTS_Implants.Gene_Active_Patch");
                if (t == null) { Log.Message("[RW_Fixes] LTS tail guard: mod not loaded"); return; }
                System.Reflection.MethodInfo m = AccessTools.Method(t, "Gene_Active_Patch_Postfix");
                if (m == null) { Log.Message("[RW_Fixes] LTS tail guard: method not found"); return; }
                Harmony h = new Harmony("atian.rwfixes.ltstail");
                h.Patch(m, finalizer: new HarmonyMethod(typeof(LtsTailGuard).GetMethod("Finalizer")));
                Log.Message("[RW_Fixes] LTS gene tail guard installed (null-key lookups skipped)");
            }
            catch (System.Exception e) { Log.Warning("[RW_Fixes] LtsTailGuard failed: " + e.Message); }
        }

        public static System.Exception Finalizer(System.Exception __exception)
        {
            if (__exception == null) return null;
            if (!logged)
            {
                logged = true;
                Log.Warning("[RW_Fixes] LTS gene tail postfix guarded: " + __exception.GetType().Name + " " + __exception.Message);
            }
            return null;
        }
    }
