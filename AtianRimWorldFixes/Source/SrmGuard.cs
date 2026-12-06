using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RwFixes
{
    // SRM (src.core.markeazzyh, "Miho, Star Ring Corporation") is a 1.6 mod running on 1.7.
    // Its AssetBundle material "SilhouetteMat" cannot be loaded by this engine build:
    // shader '2D/SpriteOutlineFill_Stable' has no usable Vulkan variant, so LoadAsset
    // returns null, MaterialDatabase.silhouettMat stays null and
    // SRDialogTabWorker_Service.GetPortraits() throws NullReferenceException.
    // The SR comms dialog then fails PostOpen and DoWindowContents throws every frame,
    // flooding the log with thousands of errors.
    //
    // This guard only substitutes GetPortraits while the silhouette material is missing.
    // Portraits are rendered as normal portraits instead of outline silhouettes - purely
    // cosmetic - and the dialog opens and closes without errors.
    public static class SrmGuard
    {
        private const string WorkerTypeName = "SRM.SRDialogTabWorker_Service";
        private const string MaterialDbName = "SRM.MaterialDatabase";
        private const string UtilityTypeName = "SRM.SRUtility";

        private static readonly object Gate = new object();
        private static bool installed;

        public static void Install()
        {
            lock (Gate)
            {
                if (installed)
                {
                    return;
                }
                try
                {
                    Type worker = AccessTools.TypeByName(WorkerTypeName);
                    Type db = AccessTools.TypeByName(MaterialDbName);
                    if (worker == null || db == null)
                    {
                        Log.Warning("[RW_Fixes] SRM not loaded, skip GetPortraits guard.");
                        return;
                    }
                    MethodInfo target = AccessTools.Method(worker, "GetPortraits");
                    if (target == null)
                    {
                        Log.Message("[RW_Fixes] SRM GetPortraits not found, skip guard.");
                        return;
                    }
                    Harmony harmony = new Harmony("atian.rwfixes.srm");
                    MethodInfo prefix = typeof(SrmGuard).GetMethod("Prefix",
                        BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                    installed = true;

                    object mat = GetMember(null, db, "silhouettMat");
                    Log.Message("[RW_Fixes] SRM GetPortraits guarded; silhouettMat="
                        + (mat == null ? "NULL (fallback active)" : "ok"));
                }
                catch (Exception e)
                {
                    Log.Error("[RW_Fixes] SRM guard init failed: " + e);
                }
            }
        }

        // Return false to substitute the original GetPortraits when the material is unusable.
        public static bool Prefix(object __instance)
        {
            try
            {
                Type db = AccessTools.TypeByName(MaterialDbName);
                object mat = db == null ? null : GetMember(null, db, "silhouettMat");
                if (mat != null)
                {
                    return true; // engine can load the silhouette material - run original
                }

                object parent = GetMember(__instance, __instance.GetType(), "Parent");
                if (parent == null)
                {
                    return true;
                }
                object mercComp = GetMember(parent, parent.GetType(), "mercenaryFromSR");
                if (mercComp == null)
                {
                    return true;
                }
                object trade = GetMember(parent, parent.GetType(), "tradeWithSR");
                IList preSpawn = GetMember(mercComp, mercComp.GetType(), "preSpawnPawn") as IList;
                IList pawnExample = GetMember(__instance, __instance.GetType(), "pawnExample") as IList;
                IList limits = GetMember(__instance, __instance.GetType(), "grandTotalReachedLimit") as IList;
                if (preSpawn == null || pawnExample == null || limits == null)
                {
                    return true;
                }
                Type util = AccessTools.TypeByName(UtilityTypeName);
                IList mercData = util == null ? null : GetMember(null, util, "mercenaryData") as IList;
                if (mercData == null)
                {
                    return true;
                }

                int grandTotal = 0;
                if (trade != null)
                {
                    object gt = GetMember(trade, trade.GetType(), "grandTotal");
                    if (gt != null)
                    {
                        grandTotal = Convert.ToInt32(gt);
                    }
                }

                pawnExample.Clear();
                limits.Clear();

                Vector2 size = new Vector2(130f, 130f);
                for (int i = 0; i < preSpawn.Count; i++)
                {
                    Pawn pawn = preSpawn[i] as Pawn;
                    if (pawn == null)
                    {
                        Log.Error("Get Null from preSpawnPawn, resetting...");
                        GameComponent gc = mercComp as GameComponent;
                        if (gc != null)
                        {
                            gc.StartedNewGame();
                        }
                        break;
                    }
                    RenderTexture tex = PortraitsCache.Get(pawn, size, Rot4.South);
                    if (tex == null)
                    {
                        Log.Warning("Failed to get portrait texture for pawn" + pawn);
                    }
                    int limit = 0;
                    if (i < mercData.Count)
                    {
                        object def = mercData[i];
                        if (def != null)
                        {
                            object lim = GetMember(def, def.GetType(), "grandTotalLimit");
                            if (lim != null)
                            {
                                limit = Convert.ToInt32(lim);
                            }
                        }
                    }
                    pawnExample.Add(tex);
                    limits.Add(grandTotal >= limit);
                }
                return false;
            }
            catch (Exception e)
            {
                Log.Error("[RW_Fixes] SRM GetPortraits fallback failed: " + e);
                return true;
            }
        }

        // Finds a field (walking base types) or a property, so reflected names survive
        // whichever member kind the mod used (Parent is a protected field, the two
        // dialog accessors are properties, MercenaryDef.grandTotalLimit is a field).
        private static object GetMember(object obj, Type type, string name)
        {
            for (Type cur = type; cur != null; cur = cur.BaseType)
            {
                FieldInfo f = cur.GetField(name,
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    return f.GetValue(obj);
                }
                PropertyInfo p = cur.GetProperty(name,
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null && p.GetIndexParameters().Length == 0)
                {
                    return p.GetValue(obj, null);
                }
            }
            return null;
        }
    }
}
