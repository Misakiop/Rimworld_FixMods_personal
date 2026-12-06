using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace Meow
{
    [StaticConstructorOnStartup]
    public class Thing_MechBattery : ThingWithComps
    {

        private static readonly Material MechBatteryBarFilledMat = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.5f, 1f, 0.92f));

        private static readonly Material MechBatteryBarUnfilledMat = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.3f, 0.3f, 0.3f, 0.8f));

        private Comp_MechBattery comp_MechBattery;
        public Comp_MechBattery Comp_MechBattery
        {
            get
            {
                if (comp_MechBattery == null)
                {
                    comp_MechBattery = GetComp<Comp_MechBattery>();
                }

                return comp_MechBattery;
            }
        }

        public Vector2 BarSize = new Vector2(0.30f, 0.15f);
        //public Vector3 BarOffset = new Vector3(0,0.15f, 0);
        public float BarOffset = 0f;
        public float BarMargin = 0.01f;

        // 电量耗尽时换成 *_Empty 贴图；两个 def 各缓存一份，避免每帧重建 Graphic
        private const float EmptyEnergyThreshold = 0.0003f;

        private static readonly Dictionary<ThingDef, Graphic> emptyGraphics = new Dictionary<ThingDef, Graphic>();

        public override Graphic Graphic
        {
            get
            {
                Comp_MechBattery comp = Comp_MechBattery;
                if (comp == null || comp.Energy > EmptyEnergyThreshold)
                {
                    return base.Graphic;
                }

                Graphic empty;
                if (!emptyGraphics.TryGetValue(def, out empty) || empty == null)
                {
                    GraphicData data = new GraphicData();
                    data.CopyFrom(def.graphicData);
                    data.texPath = def.graphicData.texPath + "Empty";
                    data.ExplicitlyInitCachedGraphic();
                    empty = data.Graphic;
                    emptyGraphics[def] = empty;
                }

                return empty ?? base.Graphic;
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            GenDraw.FillableBarRequest fillableBarRequest = default(GenDraw.FillableBarRequest);
            fillableBarRequest.center = drawLoc + Comp_MechBattery.Props.barOffset;
            fillableBarRequest.size = Comp_MechBattery.Props.barSize;
            fillableBarRequest.fillPercent = Comp_MechBattery.EnergyPercent;
            fillableBarRequest.filledMat = MechBatteryBarFilledMat;
            fillableBarRequest.unfilledMat = MechBatteryBarUnfilledMat;
            fillableBarRequest.margin = Comp_MechBattery.Props.barMargin;
            GenDraw.FillableBarRequest r = fillableBarRequest;
            Rot4 rotation = base.Rotation ;
            rotation.Rotate(RotationDirection.Clockwise);
            r.rotation = rotation;
            GenDraw.DrawFillableBar(r);
        }
    }


    [StaticConstructorOnStartup]
    public class Building_StorageMachBattery : Building_Storage { }
}
