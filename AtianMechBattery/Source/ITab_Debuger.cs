using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Meow
{

    public class ITab_MeowDebuger : ITab
    {
        public override bool IsVisible
        {
            get
            {
                return true;
            }
        }

        public ITab_MeowDebuger()
        {
            size = new Vector2(500f, 500f);
            labelKey = "Debug";
        }

        public string Text = "";
        
        protected override void FillTab()
        {
            const float ButtonHeight = 25f;
            const float ButtonWidth = 215f;
            const float ButtonMargin = 15f;
            float sizeWidth = size.x;
            var battery = base.SelThing as Thing_MechBattery;
            float curY = size.y - 100;

            Text = Widgets.TextArea(new Rect(default(Vector2), size - new Vector2(0,100)), Text);

            Rect rectbt = new Rect(ButtonMargin, curY, ButtonWidth, ButtonHeight);
            if (Widgets.ButtonText(rectbt, "Set"))
            {
                var split = Text.TrimEnd().Split(',');
                if (split.Length == 4)
                {
                    try
                    {
                        battery.BarSize = new Vector2(float.Parse(split[0]), float.Parse(split[1]));
                        battery.BarOffset = float.Parse(split[2]);
                        battery.BarMargin = float.Parse(split[3]);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex.ToString());
                    }
                }
                else
                {
                    Log.Warning("Error input");
                }
            }
            curY += ButtonHeight + ButtonMargin;

        }
    }
}
