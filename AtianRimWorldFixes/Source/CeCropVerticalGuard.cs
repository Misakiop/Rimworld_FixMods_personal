using System;
using System.Reflection;
using HarmonyLib;
using Verse;
using UnityEngine;

namespace RwFixes
{
    // CE 的 Def_Extensions.CropVertical 在处理全透明贴图（所有像素 alpha < 0.25）时
    // 会抛 ArgumentException，导致 BoundsInjector 对植物（如 XFCSP_GrowingTree 的
    // leaflessGraphic 指向 air.png 空白占位图）注入失败并刷错误。
    // 本 guard 在 CropVertical 执行前检测全透明图，直接返回完整高度范围，跳过原方法。
    // 不改变非透明图的裁剪行为。
    public static class CeCropVerticalGuard
    {
        public static void Install()
        {
            try
            {
                MethodInfo m = AccessTools.Method("CombatExtended.Def_Extensions:CropVertical",
                    new Type[] { typeof(Color[]), typeof(int), typeof(int) });
                if (m == null) { Log.Message("[RW_Fixes] CE CropVertical guard: CE not loaded"); return; }
                Harmony h = new Harmony("atian.rwfixes.cecropvertical");
                h.Patch(m, prefix: new HarmonyMethod(typeof(CeCropVerticalGuard).GetMethod("Prefix")));
                Log.Message("[RW_Fixes] CE CropVertical guard installed (fully transparent textures skip cropping)");
            }
            catch (Exception e) { Log.Warning("[RW_Fixes] CeCropVerticalGuard failed: " + e.Message); }
        }

        // 全透明贴图（所有像素 alpha < 0.25）会导致原方法在 while 循环中
        // 找不到任何非透明像素，最终抛 ArgumentException。此处提前检测：
        // 若无任何 alpha >= 0.25 的像素，返回完整高度范围并跳过原方法。
        public static bool Prefix(Color[] array, int width, int height, ref IntRange __result)
        {
            if (array == null || array.Length == 0 || width <= 0 || height <= 0)
            {
                __result = new IntRange(0, Math.Max(0, height - 1));
                return false;
            }
            bool anyOpaque = false;
            for (int i = 0; i < array.Length; i++)
            {
                if (array[i].a >= 0.25f)
                {
                    anyOpaque = true;
                    break;
                }
            }
            if (!anyOpaque)
            {
                __result = new IntRange(0, height - 1);
                return false;
            }
            return true;
        }
    }
}
