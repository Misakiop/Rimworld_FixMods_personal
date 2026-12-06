using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// [LFS] UI Rethemed - Quests 的诊断 + 兼容守卫。
    ///
    /// 机制（反编译 1.7 的 UIRethemedQuests.dll 得到）：
    ///   QuestsTab.Draw(window, rect)
    ///     Watch()            -> watching++ , problem = null
    ///     DrawWindow(rect)   -> 真正绘制主题化任务页
    ///     Unwatch()          -> if (problem != null) Fail(problem)
    ///
    /// 而 problem 由 QuestsTab.Notify_Logged(string) 写入，后者被模组自带的
    /// Patch_Log_Error / Patch_Log_Warning 前缀喂消息 —— 也就是说：**主题任务页绘制期间，
    /// 任何第三方模组打出的 Log.Error / Log.Warning（哪怕是我们已经认定为无害噪音的那些）
    /// 都会被当成“主题页出问题”，于是 Fail() 把 failed 置 true，本局永久回退原版任务页。**
    ///
    /// 这与 ColonistCard（性能/检视面板）遇到的是同一类问题，解决办法也一样：
    /// 只拦"我们已知的无害噪音"，真实异常仍走 Caught(ex) 路径，主题页的保护不受影响。
    ///
    /// 同时加三条一次性诊断：On 的三个条件、Fail 的原文、被拦下的消息，方便下次直接定位根因。
    /// </summary>
    public static class QuestTabGuard
    {
        private static bool installed;
        private static int observedLogged;
        private static int ignoredLogged;
        private static int gateLines;

        private static FieldInfo failedField;
        private static FieldInfo readyField;
        private static FieldInfo watchingField;

        /// <summary>
        /// 重入保护：Notify_Logged 的前缀本身也会写日志，而写成日志又会再次进入 Notify_Logged，
        /// 若不加锁就会产生自指嵌套（日志里看到 "-> [RW_Fixes] quest tab observed log -> ..." 套娃）。
        /// </summary>
        [ThreadStatic]
        private static bool inHook;
        private static object settingsInstance;
        private static FieldInfo questsTabField;

        public static void Install()
        {
            if (installed)
            {
                return;
            }

            try
            {
                Type tab = AccessTools.TypeByName("UIRethemed.Quests.QuestsTab");
                if (tab == null)
                {
                    Log.Message("[RW_Fixes] quest tab guard: UIRethemed.Quests.QuestsTab not found, skipped");
                    return;
                }

                failedField = AccessTools.Field(tab, "failed");
                readyField = AccessTools.Field(tab, "Ready");
                watchingField = AccessTools.Field(tab, "watching");

                Type modType = AccessTools.TypeByName("UIRethemed.Quests.UIRethemedQuestsMod");
                if (modType != null)
                {
                    FieldInfo settings = AccessTools.Field(modType, "Settings");
                    if (settings != null)
                    {
                        settingsInstance = settings.GetValue(null);
                        if (settingsInstance != null)
                        {
                            questsTabField = AccessTools.Field(settingsInstance.GetType(), "questsTab");
                        }
                    }
                }

                Harmony h = new Harmony("atian.rwfixes.questtab");
                int patched = 0;

                MethodInfo notify = AccessTools.Method(tab, "Notify_Logged", new Type[] { typeof(string) });
                if (notify != null)
                {
                    try
                    {
                        h.Patch(notify, prefix: new HarmonyMethod(typeof(QuestTabGuard).GetMethod("NotifyLoggedPrefix", BindingFlags.Public | BindingFlags.Static)));
                        patched++;
                    }
                    catch (Exception e)
                    {
                        Log.Warning("[RW_Fixes] quest tab guard: Notify_Logged patch failed: " + e.Message);
                    }
                }

                MethodInfo fail = AccessTools.Method(tab, "Fail", new Type[] { typeof(string) });
                if (fail != null)
                {
                    try
                    {
                        h.Patch(fail, postfix: new HarmonyMethod(typeof(QuestTabGuard).GetMethod("FailPostfix", BindingFlags.Public | BindingFlags.Static)));
                        patched++;
                    }
                    catch (Exception e)
                    {
                        Log.Warning("[RW_Fixes] quest tab guard: Fail patch failed: " + e.Message);
                    }
                }

                MethodInfo on = AccessTools.PropertyGetter(tab, "On");
                if (on != null)
                {
                    try
                    {
                        h.Patch(on, postfix: new HarmonyMethod(typeof(QuestTabGuard).GetMethod("OnPostfix", BindingFlags.Public | BindingFlags.Static)));
                        patched++;
                    }
                    catch (Exception e)
                    {
                        Log.Warning("[RW_Fixes] quest tab guard: On patch failed: " + e.Message);
                    }
                }

                installed = true;
                Log.Message("[RW_Fixes] quest tab guard installed (benign log noise no longer disables the themed Quests tab; targets=" + patched + ")");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] quest tab guard install failed: " + e.Message);
            }
        }

        /// <summary>
        /// 消息投毒点：只挡已知无害噪音，其余原样放行（真实问题仍会触发 Fail 保护）。
        /// 诊断行只在"主题页真的正在绘制（watching>0）"且不在重入时才打，避免自指套娃。
        /// </summary>
        public static bool NotifyLoggedPrefix(string __0)
        {
            try
            {
                string message = __0;
                if (message == null || message.Trim().Length == 0)
                {
                    return false;
                }

                bool noise = LogFilter.MatchesNoise(message);

                if (noise)
                {
                    ignoredLogged++;
                    if (ShouldLog())
                    {
                        SafeLog("[RW_Fixes] quest tab guard: ignored benign log noise -> " + FirstLine(message));
                    }
                    return false;
                }

                observedLogged++;
                if (ShouldLog())
                {
                    SafeLog("[RW_Fixes] quest tab observed log (not filtered, may poison the tab) -> " + FirstLine(message));
                }

                return true;
            }
            catch
            {
                return true;
            }
        }

        /// <summary>只有主题页正在被观察（watching > 0）时才值得记录，且最多 8 条。</summary>
        private static bool ShouldLog()
        {
            if (inHook)
            {
                return false;
            }
            if (observedLogged > 8 && ignoredLogged > 8)
            {
                return false;
            }
            if (watchingField == null)
            {
                return false;
            }
            try
            {
                object v = watchingField.GetValue(null);
                return v is int && (int)v > 0;
            }
            catch
            {
                return false;
            }
        }

        private static void SafeLog(string text)
        {
            inHook = true;
            try
            {
                Log.Warning(text);
            }
            catch
            {
            }
            finally
            {
                inHook = false;
            }
        }

        public static void FailPostfix(string __0)
        {
            try
            {
                string problem = __0;
                Log.Warning("[RW_Fixes] quest tab FAIL: " + (problem == null ? "<null>" : (problem.Length > 400 ? problem.Substring(0, 400) + "..." : problem)));
            }
            catch
            {
            }
        }

        /// <summary>
        /// 打印 On 的三个条件，最多 3 行，便于判断到底是开关、Ready 还是 failed 挡住了主题页。
        /// </summary>
        public static void OnPostfix(bool __result)
        {
            try
            {
                if (gateLines >= 3)
                {
                    return;
                }
                gateLines++;

                bool enabledSetting = true;
                if (questsTabField != null && settingsInstance != null)
                {
                    object v = questsTabField.GetValue(settingsInstance);
                    enabledSetting = v is bool && (bool)v;
                }

                bool failed = false;
                if (failedField != null)
                {
                    object v = failedField.GetValue(null);
                    failed = v is bool && (bool)v;
                }

                bool ready = false;
                if (readyField != null)
                {
                    object v = readyField.GetValue(null);
                    ready = v is bool && (bool)v;
                }

                Log.Message("[RW_Fixes] quest tab gate: on=" + __result + " setting=" + enabledSetting + " failed=" + failed + " ready=" + ready);
            }
            catch
            {
            }
        }

        private static string FirstLine(string text)
        {
            if (text == null)
            {
                return "<null>";
            }
            int idx = text.IndexOf('\n');
            string first = idx < 0 ? text : text.Substring(0, idx);
            return first.Length > 160 ? first.Substring(0, 160) + "..." : first;
        }
    }
}
