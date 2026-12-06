using System.Reflection;
using HarmonyLib;
using Verse;

namespace MiliraImperiumCE;

[StaticConstructorOnStartup]
public static class PatchMain
{
    static PatchMain()
    {
        var harmony = new Harmony("choi4.MiliraImperiumCEPatchC4");
        harmony.PatchAll(Assembly.GetExecutingAssembly());
    }
}
