using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RwFixes
{
    /// <summary>
    /// 加载耗时统计（排障用，默认关闭）。
    /// 打开方式两选一：设置页勾选「记录加载耗时」；或在模组根目录放一个空文件 profile-load.flag。
    ///
    /// 1.7 的 defs 加载是按模组惰性枚举的：ModContentPack.LoadDefs() 返回 IEnumerable，
    /// 外层一边拉一边解析。所以这里不能只计前缀/后缀，而是把返回的枚举器整个包起来计时，
    /// 这样“读取 XML + 解析成 Def”的时间都会记到该模组头上。
    /// </summary>
    public static class LoadProfile
    {
        private static readonly Dictionary<string, int> defMs = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> patchMs = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> parseMs = new Dictionary<string, int>();
        private static readonly Dictionary<string, long> starts = new Dictionary<string, long>();
        private static long parseStart;
        private static Stopwatch watch;
        private static bool installed;
        private static bool reported;

        public static bool Requested
        {
            get
            {
                try
                {
                    RwFixesSettings s = RwFixes_Mod.SettingsRef;
                    if (s != null && s.profileLoading) return true;
                    RwFixes_Mod m = RwFixes_Mod.Instance;
                    if (m != null && m.Content != null && !string.IsNullOrEmpty(m.Content.RootDir))
                    {
                        if (File.Exists(Path.Combine(m.Content.RootDir, "profile-load.flag"))) return true;
                    }
                    return File.Exists(@"C:\Misaki\Game\RimCrow\mods\AtianRimWorldFixes\profile-load.flag");
                }
                catch
                {
                    return false;
                }
            }
        }

        public static void Install()
        {
            if (installed) return;
            if (!Requested)
            {
                Log.Message("[RW_Fixes] 加载耗时统计：未开启");
                return;
            }
            installed = true;
            try
            {
                watch = Stopwatch.StartNew();
                HarmonyLib.Harmony h = new HarmonyLib.Harmony("atian.rwfixes.loadprofile");

                MethodInfo defs = AccessTools.Method(typeof(ModContentPack), "LoadDefs");
                if (defs != null)
                {
                    h.Patch(defs, postfix: new HarmonyMethod(typeof(LoadProfile), "WrapDefs"));
                }

                MethodInfo patches = AccessTools.Method(typeof(ModContentPack), "LoadPatches");
                if (patches != null)
                {
                    h.Patch(patches, prefix: new HarmonyMethod(typeof(LoadProfile), "Begin"),
                                     postfix: new HarmonyMethod(typeof(LoadProfile), "EndPatches"));
                }

                MethodInfo done = AccessTools.Method(typeof(PlayDataLoader), "DoPlayLoad");
                if (done != null)
                {
                    h.Patch(done, postfix: new HarmonyMethod(typeof(LoadProfile), "Report"));
                }
                else
                {
                    Log.Warning("[RW_Fixes] 耗时统计：找不到 PlayDataLoader.DoPlayLoad，汇总将不会输出");
                }

                // 1.7 实际是 LoadedModManager.LoadAllActiveMods 收尾；两个都挂，Report 自己有去重
                MethodInfo all = AccessTools.Method(typeof(LoadedModManager), "LoadAllActiveMods");
                if (all != null)
                {
                    h.Patch(all, postfix: new HarmonyMethod(typeof(LoadProfile), "Report"));
                }

                // 兜底：Waylith 版的加载流程可能绕开上面两个入口，用长事件回调在加载结束时再打一次
                LongEventHandler.ExecuteWhenFinished(new Action(Report));

                // 真正的解析耗时：每个 XML 资产被解析成 Def 时计时，按它所属模组累加
                MethodInfo parse = AccessTools.Method(typeof(DirectXmlToObjectNew), "DefFromNodeNew");
                if (parse != null)
                {
                    h.Patch(parse,
                        prefix: new HarmonyMethod(typeof(LoadProfile), "BeginParse"),
                        finalizer: new HarmonyMethod(typeof(LoadProfile), "EndParse"));
                }
                else
                {
                    Log.Warning("[RW_Fixes] 耗时统计：没找到 DirectXmlToObjectNew.DefFromNodeNew，解析耗时将缺失");
                }

                Log.Warning("[RW_Fixes] 加载耗时统计已开启（defs 按模组统计，结束输出前 15 名）");
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] 耗时统计安装失败: " + e);
            }
        }

        /// <summary>把 LoadDefs 的返回值包一层计时枚举器。</summary>
        public static void WrapDefs(ModContentPack __instance, ref IEnumerable<LoadableXmlAsset> __result)
        {
            if (__result == null || __instance == null) return;
            __result = Timed(__instance, __result);
        }

        private static IEnumerable<LoadableXmlAsset> Timed(ModContentPack mod, IEnumerable<LoadableXmlAsset> inner)
        {
            long start = watch.ElapsedMilliseconds;
            foreach (LoadableXmlAsset a in inner)
            {
                yield return a;
            }
            int ms = (int)(watch.ElapsedMilliseconds - start);
            int old;
            defMs.TryGetValue(mod.PackageId, out old);
            defMs[mod.PackageId] = old + ms;
        }

        public static void Begin(ModContentPack __instance)
        {
            if (__instance == null || watch == null) return;
            starts[__instance.PackageId] = watch.ElapsedMilliseconds;
        }

        public static void BeginParse()
        {
            if (watch == null) return;
            parseStart = watch.ElapsedMilliseconds;
        }

        public static Exception EndParse(LoadableXmlAsset __1, Exception __exception)
        {
            try
            {
                if (watch != null && __1 != null)
                {
                    int ms = (int)(watch.ElapsedMilliseconds - parseStart);
                    string id = ModOf(__1);
                    if (id != null)
                    {
                        int old;
                        parseMs.TryGetValue(id, out old);
                        parseMs[id] = old + ms;
                    }
                }
            }
            catch
            {
            }
            return __exception;
        }

        private static object modFieldOwner;
        private static FieldInfo modField;

        private static string ModOf(LoadableXmlAsset asset)
        {
            if (modField == null)
            {
                modField = AccessTools.Field(asset.GetType(), "mod");
                if (modField == null) modField = AccessTools.Field(typeof(LoadableXmlAsset), "mod");
            }
            if (modField == null) return null;
            ModContentPack pack = modField.GetValue(asset) as ModContentPack;
            return pack == null ? null : pack.PackageId;
        }

        public static void EndPatches(ModContentPack __instance)
        {
            if (__instance == null || watch == null) return;
            long start;
            if (!starts.TryGetValue(__instance.PackageId, out start)) return;
            int ms = (int)(watch.ElapsedMilliseconds - start);
            int old;
            patchMs.TryGetValue(__instance.PackageId, out old);
            patchMs[__instance.PackageId] = old + ms;
        }

        /// <summary>加载结束后：按总耗时排序，打前 15 名 + 合计。</summary>
        public static void Report()
        {
            if (reported) return;
            reported = true;
            try
            {
                List<string> ids = new List<string>();
                foreach (string id in defMs.Keys) if (!ids.Contains(id)) ids.Add(id);
                foreach (string id in parseMs.Keys) if (!ids.Contains(id)) ids.Add(id);
                foreach (string id in patchMs.Keys) if (!ids.Contains(id)) ids.Add(id);
                ids.Sort(delegate (string a, string b) { return Total(b).CompareTo(Total(a)); });

                int tDefs = 0, tParse = 0, tPatches = 0;
                foreach (int v in defMs.Values) tDefs += v;
                foreach (int v in parseMs.Values) tParse += v;
                foreach (int v in patchMs.Values) tPatches += v;

                Log.Warning("[RW_Fixes] 加载耗时合计: 读XML " + tDefs + " ms / 解析 " + tParse
                    + " ms / 打补丁 " + tPatches + " ms / 从模组构造到这里 " + watch.ElapsedMilliseconds
                    + " ms（" + ids.Count + " 个模组）");

                int n = Math.Min(20, ids.Count);
                for (int i = 0; i < n; i++)
                {
                    string id = ids[i];
                    int d, pa, pt;
                    defMs.TryGetValue(id, out d);
                    parseMs.TryGetValue(id, out pa);
                    patchMs.TryGetValue(id, out pt);
                    Log.Warning("[RW_Fixes] #" + (i + 1) + " " + id + "  解析 " + pa + " ms（读 " + d
                        + " / 补丁 " + pt + "），合计 " + (d + pa + pt) + " ms");
                }
            }
            catch (Exception e)
            {
                Log.Warning("[RW_Fixes] 耗时统计输出失败: " + e.Message);
            }
        }

        private static int Total(string id)
        {
            int d, pa, pt;
            defMs.TryGetValue(id, out d);
            parseMs.TryGetValue(id, out pa);
            patchMs.TryGetValue(id, out pt);
            return d + pa + pt;
        }
    }
}
