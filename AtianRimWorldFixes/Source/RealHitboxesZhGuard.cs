using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 修复 CE 真实受击箱（blackphoenix.cerealistichitboxes）在简体中文环境下的部位匹配失效：
    /// RealisticHitboxes.PartResolver.SideOf 只检查 customLabel 中是否包含英文 " left " / " right "，
    /// 简体中文的 "左臂 / 右臂 / 左腿 / 右腿 / 左锁骨 / 右股骨 / 左中指..." 全被判成 PartSide.None，
    /// 导致全部右侧部位（armR / footR / Clavicle|Right / Femur|Right / Tibia|Right）与手指脚趾大面积失配。
    /// 在 SideOf 后置补上中文 "左" / "右" 判定后，左右两侧与按索引匹配的指/趾全部恢复正常受击箱。
    /// </summary>
    public static class RealHitboxesZhGuard
    {
        private static object sideLeft;
        private static object sideRight;
        private static object sideNone;

        public static void Install()
        {
            Type resolverType = AccessTools.TypeByName("RealisticHitboxes.PartResolver");
            Type sideEnum = AccessTools.TypeByName("RealisticHitboxes.PartSide");
            if (resolverType == null || sideEnum == null) return;

            MethodInfo sideOf = AccessTools.Method(resolverType, "SideOf", new Type[] { typeof(BodyPartRecord) });
            if (sideOf == null) return;

            sideNone = Enum.Parse(sideEnum, "None");
            sideLeft = Enum.Parse(sideEnum, "Left");
            sideRight = Enum.Parse(sideEnum, "Right");

            // 用 MakeGenericMethod(sideEnum) 构造精确匹配 ref PartSide __result 的后置方法
            MethodInfo genericPostfix = typeof(RealHitboxesZhGuard).GetMethod(
                nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo closedPostfix = genericPostfix.MakeGenericMethod(sideEnum);

            new Harmony("atian.rwfixes.realhitboxeszh").Patch(sideOf,
                postfix: new HarmonyMethod(closedPostfix));
            Log.Message("[RW_Fixes] CE Real Hitboxes Chinese Left/Right PartResolver guard installed");
        }

        private static void Postfix<T>(BodyPartRecord rec, ref T __result)
        {
            if (__result != null && !__result.Equals(sideNone)) return;
            for (BodyPartRecord cur = rec; cur != null; cur = cur.parent)
            {
                string label = !string.IsNullOrEmpty(cur.customLabel) ? cur.customLabel : cur.def?.label;
                if (string.IsNullOrEmpty(label)) continue;
                if (label.IndexOf('左') >= 0)
                {
                    __result = (T)sideLeft;
                    return;
                }
                if (label.IndexOf('右') >= 0)
                {
                    __result = (T)sideRight;
                    return;
                }
            }
        }
    }
}
