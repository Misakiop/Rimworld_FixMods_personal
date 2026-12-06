using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Meow
{

    [DefOf]
    public static class MechBatteryDefs
    {
        public static NeedDef MechEnergy;
        public static ThingDef Meow_MechBatteryCharger;
        public static ThingDef Meow_MechBatteryChargerAdvanced;
        public static ThingDef Meow_MechBatteryEnhanced;
        public static JobDef TakeMechBattery;
        public static JobDef AddBatteryOn;
        public static HediffDef Hediff_MechBattery;

        static MechBatteryDefs()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MechBatteryDefs));
        }
    }
}
