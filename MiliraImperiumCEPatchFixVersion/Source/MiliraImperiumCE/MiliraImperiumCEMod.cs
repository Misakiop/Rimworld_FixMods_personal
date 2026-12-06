using UnityEngine;
using Verse;

namespace MiliraImperiumCE;

public class MiliraImperiumCEMod : Mod
{
    internal static MiliraImperiumCESettings? Settings { get; private set; }

    public MiliraImperiumCEMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<MiliraImperiumCESettings>();
    }

    public override string SettingsCategory() => Content.Name;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var settings = Settings;
        if (settings == null)
        {
            return;
        }

        var listing = new Listing_Standard();
        listing.Begin(inRect);

        listing.Label("Imperium apparel armor multipliers (Sharp / Blunt). Changes apply immediately.");
        listing.GapLine();

        DrawMultiplierSlider(listing, "Apparel sharp armor", ref settings.apparelSharpMultiplier, MiliraImperiumCESettings.ApparelMultiplierMax);
        DrawMultiplierSlider(listing, "Apparel blunt armor", ref settings.apparelBluntMultiplier, MiliraImperiumCESettings.ApparelMultiplierMax);

        listing.Gap(12f);
        listing.Label("Neutronium (Milira_Neutronium) material armor multipliers. Affects stuff contribution when used as apparel material.");
        listing.GapLine();

        DrawMultiplierSlider(listing, "Neutronium sharp armor", ref settings.neutroniumSharpMultiplier, MiliraImperiumCESettings.NeutroniumMultiplierMax);
        DrawMultiplierSlider(listing, "Neutronium blunt armor", ref settings.neutroniumBluntMultiplier, MiliraImperiumCESettings.NeutroniumMultiplierMax);

        listing.Gap(12f);
        if (listing.ButtonText("Reset to defaults (100%)"))
        {
            settings.ResetToDefaults();
        }

        listing.End();
        settings.Write();
    }

    private static void DrawMultiplierSlider(Listing_Standard listing, string label, ref float value, float max)
    {
        var row = listing.GetRect(Text.LineHeight);
        var labelRect = new Rect(row.x, row.y, row.width * 0.55f, row.height);
        var valueRect = new Rect(row.x + row.width * 0.55f, row.y, row.width * 0.15f, row.height);
        var sliderRect = new Rect(row.x + row.width * 0.7f, row.y, row.width * 0.3f, row.height);

        Widgets.Label(labelRect, label);
        Widgets.Label(valueRect, $"{value * 100f:F0}%");
        value = Widgets.HorizontalSlider(sliderRect, value, MiliraImperiumCESettings.MultiplierMin, max, roundTo: 0.05f);
    }
}
