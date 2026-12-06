using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RwFixes
{
    // Killfeed draws kill rows with Widgets.ThingIcon (7-arg Thing overload) and the weapon
    // with Widgets.ThingIcon (8-arg ThingDef overload). For defs whose graphicData.drawSize
    // is larger than their footprint (KT turrets: size 3x3, drawSize 6x6) the internal
    // GenUI.IconDrawScale multiplies the drawn icon by 2, so it spills out of the 32px row.
    // These wrappers cancel that factor by passing scale = scale / IconDrawScale.
    public static class KillFeedIconFix
    {
        private static bool installed;

        public static void Install()
        {
            if (installed)
            {
                return;
            }
            installed = true;
            try
            {
                Type announcement = AccessTools.TypeByName("KillFeed.KillAnnouncement");
                if (announcement == null)
                {
                    Log.Message("[RW_Fixes] Killfeed not loaded; icon scale fix skipped");
                    return;
                }
                MethodInfo onGui = AccessTools.Method(announcement, "OnGUI", new[] { typeof(Rect) });
                if (onGui == null)
                {
                    Log.Message("[RW_Fixes] Killfeed icon fix: OnGUI(Rect) not found");
                    return;
                }
                MethodInfo transpiler = typeof(KillFeedIconFix).GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic);
                new Harmony("atian.rwfixes.killfeedicon").Patch(onGui, null, null, new HarmonyMethod(transpiler));
                Log.Message("[RW_Fixes] Killfeed icon patch applied to OnGUI");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] Killfeed icon fix failed: " + e.Message);
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo thing = AccessTools.Method(typeof(KillFeedIconFit), "DrawThing");
            MethodInfo def = AccessTools.Method(typeof(KillFeedIconFit), "DrawDef");
            int rewritten = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                MethodInfo called = instruction.operand as MethodInfo;
                if (called != null && called.DeclaringType != null
                    && called.DeclaringType.FullName == "Verse.Widgets"
                    && called.Name == "ThingIcon")
                {
                    ParameterInfo[] pars = called.GetParameters();
                    if (pars.Length == 7 && pars[1].ParameterType == typeof(Thing))
                    {
                        instruction.operand = thing;
                        rewritten++;
                    }
                    else if (pars.Length == 8 && pars[1].ParameterType == typeof(ThingDef))
                    {
                        instruction.operand = def;
                        rewritten++;
                    }
                    else
                    {
                        Log.Warning("[RW_Fixes] Killfeed icon: unexpected ThingIcon/" + pars.Length + " second=" + pars[1].ParameterType.Name);
                    }
                }
                yield return instruction;
            }
            Log.Message("[RW_Fixes] Killfeed icon: rewrote " + rewritten + " call(s)");
        }
    }

    public static class KillFeedIconFit
    {
        private static float FitScale(float scale, ThingDef def)
        {
            if (def != null)
            {
                float iconScale = GenUI.IconDrawScale(def);
                if (iconScale > 1.0001f)
                {
                    scale /= iconScale;
                }
            }
            return scale;
        }

        public static void DrawThing(Rect rect, Thing thing, float alpha, Rot4? rot, bool stackOfOne, float scale, bool grayscale)
        {
            if (thing != null)
            {
                scale = FitScale(scale, thing.def);
            }
            Widgets.ThingIcon(rect, thing, alpha, rot, stackOfOne, scale, grayscale);
        }

        public static void DrawDef(Rect rect, ThingDef def, ThingDef stuffDef, ThingStyleDef styleDef, float scale, Color? color, int? graphicIndexOverride, float alpha)
        {
            scale = FitScale(scale, def);
            Widgets.ThingIcon(rect, def, stuffDef, styleDef, scale, color, graphicIndexOverride, alpha);
        }
    }
}
