using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;
using Debug = UnityEngine.Debug;

namespace Meow
{
    static class MeowDebugActions
    {
        const string MeowCategory = "Meow";

        [DebugAction(MeowCategory, "Set Battery Energy (rect)",
            actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 100)]
        private static void SetFaction()
        {
            DebugToolsGeneral.GenericRectTool("Set Battery Energy (rect)", rect =>
            {
                List<FloatMenuOption> batteryOptions = new List<FloatMenuOption>();
                var energies = new List<float> { 0f, 0.1f, 0.25f, 0.5f, 0.75f, 1f };
                foreach (var energy in energies)
                {
                    FloatMenuOption item = new FloatMenuOption(energy.ToStringPercent(), () =>
                    {
                        List<Thing> atCells = new List<Thing>();
                        foreach (IntVec3 cell in rect)
                        {
                            atCells.AddRange(Find.CurrentMap.thingGrid.ThingsAt(cell));
                        }
                        foreach (Thing thing in atCells)
                        {
                            if (thing is Thing_MechBattery battery)
                            {
                                var comp = battery.Comp_MechBattery;
                                if (comp != null)
                                {
                                    comp.Energy = comp.Props.maxEnergy * energy;
                                }
                            }
                            if (thing is IThingHolder holder && holder.GetDirectlyHeldThings() != null)
                                foreach (var heldThing in holder.GetDirectlyHeldThings())
                                    if (heldThing is Thing_MechBattery heldBattery)
                                    {
                                        var comp = heldBattery.Comp_MechBattery;
                                        if (comp != null)
                                        {
                                            comp.Energy = comp.Props.maxEnergy * energy;
                                        }
                                    }
                        }
                    });
                    batteryOptions.Add(item);
                }

                Find.WindowStack.Add(new FloatMenu(batteryOptions));
            });
        }

    }
}
