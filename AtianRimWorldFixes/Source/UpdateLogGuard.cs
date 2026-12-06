using System;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// Vehicle Framework 的更新日志弹窗（UpdateLogTool.Listing_Rich.RichText）用
    /// Regex.Replace 处理整段更新说明，正则模式
    /// "(&lt;u&gt;.*?&lt;/u&gt;)|(&lt;link&gt;.*?&lt;/link&gt;)|(&lt;b&gt;.*?&lt;/b&gt;)|(&lt;color&gt;.*?&lt;/color&gt;)"
    /// 在超长输入上会灾难性回溯，触发 RegexMatchTimeoutException；
    /// 异常从 GUI 绘制中途抛出，连带造成
    /// "Mouse position stack is not empty" / "Alignment was MiddleLeft at end of frame"。
    /// 这里用 finalizer 吞掉该异常：只损失那一段更新说明的文本，弹窗其余部分正常绘制。
    /// </summary>
    public static class UpdateLogGuard
    {
        private static bool warned;

        public static void Install()
        {
            Type t = AccessTools.TypeByName("UpdateLogTool.Listing_Rich");
            if (t == null) { return; }
            System.Reflection.MethodInfo m = null;
            foreach (System.Reflection.MethodInfo cand in t.GetMethods(AccessTools.all))
            {
                if (cand.Name == "RichText" && cand.GetParameters().Length == 1) { m = cand; break; }
            }
            if (m == null) { return; }
            Harmony h = new Harmony("atian.rwfixes.updatelog");
            h.Patch(m, finalizer: new HarmonyMethod(typeof(UpdateLogGuard).GetMethod("Finalizer")));
            Log.Message("[RW_Fixes] UpdateLog regex guard installed (Vehicle Framework changelog render protected)");
        }

        public static Exception Finalizer(Exception __exception)
        {
            if (__exception == null) { return null; }
            if (!warned)
            {
                warned = true;
                Log.Warning("[RW_Fixes] UpdateLog rich text failed and was skipped: " + __exception.GetType().Name);
            }
            return null;
        }
    }
}
