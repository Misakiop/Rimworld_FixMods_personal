using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RwFixes
{
    // RJW-月经周期（RJW Menstruation Cycle）的子宫视图窗口会把整张子宫贴图染成红色。
    // 原因：Dialog_WombStatus.DrawWomb 先 GUI.color = (1, 0.47, 0.47, 1) 再画面板 GUI.Box，
    // 但之后画子宫贴图时忘了把 GUI.color 复位（源码里 //GUI.color = Color.white; 被注释掉了）。
    // GUI.color 是全局乘色，于是 DrawTexture(..., Color.white, ...) 出来的子宫图也被乘成粉红。
    // 这里在 IL 层把「GUI.Box 之后立刻 GUI.color = Color.white」插进去：
    // 面板底色保持原来的红色调，只有子宫贴图（和它上面按 cumcolor 画的液体层）恢复本来颜色。
    public static class WombColorGuard
    {
        private const string TypeName = "RJW_Menstruation.Dialog_WombStatus";
        private const string MethodName = "DrawWomb";

        public static void Install()
        {
            try
            {
                Type t = AccessTools.TypeByName(TypeName);
                if (t == null)
                {
                    Log.Message("[RW_Fixes] womb color guard: type " + TypeName + " not found, skipped");
                    return;
                }
                MethodInfo target = AccessTools.Method(t, MethodName, new Type[] { typeof(Rect) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] womb color guard: " + MethodName + " not found, skipped");
                    return;
                }
                Harmony harmony = new Harmony("atian.rwfixes.wombcolor");
                MethodInfo transpiler = AccessTools.Method(typeof(WombColorGuard), "Transpiler");
                harmony.Patch(target, null, null, new HarmonyMethod(transpiler));
                Log.Message("[RW_Fixes] womb color guard installed (red filter cleared before drawing the uterus image)");
            }
            catch (Exception ex)
            {
                Log.Warning("[RW_Fixes] womb color guard install failed: " + ex.Message);
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            CodeInstruction loadWhite = null;
            CodeInstruction callSetColor = null;
            try
            {
                loadWhite = CodeInstruction.Call(typeof(Color), "get_white");
                callSetColor = CodeInstruction.Call(typeof(GUI), "set_color", new Type[] { typeof(Color) });
            }
            catch (Exception ex)
            {
                Log.Message("[RW_Fixes] womb color guard: cannot build IL (" + ex.Message + "), left unchanged");
                return list;
            }
            if (loadWhite == null || callSetColor == null)
            {
                Log.Message("[RW_Fixes] womb color guard: Color.white / GUI.set_color unresolved, left unchanged");
                return list;
            }

            List<CodeInstruction> result = new List<CodeInstruction>(list.Count + 2);
            bool done = false;
            foreach (CodeInstruction ci in list)
            {
                result.Add(ci);
                if (done || ci.opcode.Name != "call")
                {
                    continue;
                }
                MethodInfo mi = ci.operand as MethodInfo;
                if (mi == null || mi.DeclaringType != typeof(GUI) || mi.Name != "Box")
                {
                    continue;
                }
                result.Add(new CodeInstruction(loadWhite));
                result.Add(new CodeInstruction(callSetColor));
                done = true;
            }

            if (done)
            {
                Log.Message("[RW_Fixes] womb color guard: reset inserted after GUI.Box (" + list.Count + " -> " + result.Count + " instructions)");
            }
            else
            {
                Log.Message("[RW_Fixes] womb color guard: GUI.Box call not found, left unchanged");
            }
            return result;
        }
    }
}
