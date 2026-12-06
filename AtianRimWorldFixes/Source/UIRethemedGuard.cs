using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    // UI Rethemed (LazyFridayStudio) turns a themed part off for the rest of the
    // session as soon as *any* log call happens while it is drawing. Its
    // UIRethemed.Core.Failsafe.Notify_Logged(string) is fed by a prefix on
    // Verse.Log.Error, so an unrelated mod's error (for example the EBF
    // "unmodified GetMaxHealth()" notice raised while the colonist card draws a
    // health bar) permanently disables the themed colonist card.
    //
    // Root cause of the observed failure: the message that poisoned the part was
    // "[V1024-EBF] Elite Bionics Framework has detected ... detected mod comes
    // from: BionicIrises" - a nuisance notice we already treat as benign noise
    // in LogFilter. Filtering it out of the log did not help, because
    // Failsafe.Notify_Logged sees the message before the log writer is patched.
    //
    // This guard keeps UI Rethemed's real protection (a genuine exception thrown
    // while drawing still fails the part) but stops log noise that carries no
    // meaning for the theme from permanently degrading the UI.
    public static class UIRethemedGuard
    {
        private static bool installed;
        private static readonly List<string> reported = new List<string>();

        public static void Install()
        {
            if (installed)
            {
                return;
            }
            installed = true;
            try
            {
                Type failsafe = AccessTools.TypeByName("UIRethemed.Core.Failsafe");
                if (failsafe == null)
                {
                    Log.Message("[RW_Fixes] UI Rethemed not loaded; guard skipped.");
                    return;
                }
                MethodInfo target = AccessTools.Method(failsafe, "Notify_Logged", new Type[] { typeof(string) });
                if (target == null)
                {
                    Log.Message("[RW_Fixes] UI Rethemed Failsafe.Notify_Logged(string) not found; guard skipped.");
                    return;
                }
                MethodInfo prefix = typeof(UIRethemedGuard).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public);
                Harmony harmony = new Harmony("atian.rwfixes.uirethemed");

                // Preferred target: the caller that feeds the message in. Skipping it
                // cannot be defeated by JIT inlining of Notify_Logged.
                // Each target is patched independently: one failing (for example a
                // renamed parameter) must not prevent the other from being installed.
                bool callerPatched = false;
                Type patcher = AccessTools.TypeByName("UIRethemed.Core.Patch_Log_Error");
                MethodInfo caller = patcher == null ? null : AccessTools.Method(patcher, "Prefix", new Type[] { typeof(string) });
                if (caller != null)
                {
                    try
                    {
                        harmony.Patch(caller, new HarmonyMethod(prefix) { priority = Priority.First }, null);
                        callerPatched = true;
                    }
                    catch (Exception e)
                    {
                        Log.Warning("[RW_Fixes] UI Rethemed caller patch failed (falling back to sink): " + e.Message);
                    }
                }

                // Fallback: the sink itself, in case the caller gets renamed.
                harmony.Patch(target, new HarmonyMethod(prefix) { priority = Priority.First }, null);

                Log.Message("[RW_Fixes] UI Rethemed guard installed (benign third-party log noise no longer disables themed parts; caller=" + callerPatched + ").");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] UI Rethemed guard install failed: " + e.Message);
            }
        }

        // Parameter is named __0 (positional) on purpose: Harmony matches prefix
        // arguments by name, and the two targets use different names ("text" on
        // Patch_Log_Error.Prefix, "message" on Failsafe.Notify_Logged).
        public static bool Prefix(string __0)
        {
            string message = __0;
            if (message == null)
            {
                return false;
            }
            if (message.Trim().Length == 0)
            {
                return false;
            }
            if (!LogFilter.MatchesNoise(message))
            {
                return true;
            }
            string signature = message.Length > 90 ? message.Substring(0, 90) : message;
            if (!reported.Contains(signature))
            {
                reported.Add(signature);
                Log.Message("[RW_Fixes] UI Rethemed guard: ignored benign log noise -> " + signature);
            }
            return false;
        }
    }
}
