using HarmonyLib;
using Verse;

namespace Meow
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        public static Harmony harmonyInstance;

        static HarmonyInit()
        {
            harmonyInstance = new Harmony("Atian.MechBattery");
            harmonyInstance.PatchAll();
        }
    }
}
