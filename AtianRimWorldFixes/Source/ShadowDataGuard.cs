using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 原版不变式：graphicData 里出现 shadowData 时，staticSunShadowHeight 必须为 0
    /// （否则 Verse.ThingDef.ConfigErrors 报 "graphicData defines a shadowInfo but staticSunShadowHeight > 0"）。
    ///
    /// Battery Charge Display（Shamlan.BatteryChargeDisplay）用 PatchOperationReplace 整段换掉 Battery 的
    /// graphicData 并塞进 shadowData，却没清掉静态阴影高度；而这个高度到底是 XML 继承来的、还是别的模组
    /// 运行时写进去的，在加载顺序上不可控（往 XML 里补 0 会被后来者覆盖）。
    /// 所以在原版检查真正执行前就地归零：谁写的都不影响，检查一定看到合法值。
    /// </summary>
    public static class ShadowDataGuard
    {
        private static bool logged;

        public static void Install()
        {
            HarmonyLib.Harmony harmony = new HarmonyLib.Harmony("atian.rwfixes.shadowdata");
            harmony.Patch(AccessTools.Method(typeof(ThingDef), "ConfigErrors"),
                prefix: new HarmonyMethod(typeof(ShadowDataGuard), "Prefix"));
            Log.Message("[RW_Fixes] shadowData guard installed (staticSunShadowHeight -> 0 when shadowData is present)");
        }

        public static void Prefix(ThingDef __instance)
        {
            if (__instance == null || __instance.graphicData == null) return;
            if (__instance.graphicData.shadowData == null) return;
            if (__instance.staticSunShadowHeight <= 0f) return;

            __instance.staticSunShadowHeight = 0f;
            if (!logged)
            {
                logged = true;
                Log.Message("[RW_Fixes] shadowData guard: " + __instance.defName
                    + " had shadowData with staticSunShadowHeight > 0; forced to 0 (further defs silenced)");
            }
        }
    }
}
