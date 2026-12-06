using Verse;

namespace MiliraImperiumCE;

public class MiliraImperiumCESettings : ModSettings
{
    public const float MultiplierMin = 0.25f;
    public const float ApparelMultiplierMax = 5f;
    public const float NeutroniumMultiplierMax = 10f;

    public float apparelSharpMultiplier = 1f;
    public float apparelBluntMultiplier = 1f;
    public float neutroniumSharpMultiplier = 1f;
    public float neutroniumBluntMultiplier = 1f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref apparelSharpMultiplier, "apparelSharpMultiplier", 1f);
        Scribe_Values.Look(ref apparelBluntMultiplier, "apparelBluntMultiplier", 1f);
        Scribe_Values.Look(ref neutroniumSharpMultiplier, "neutroniumSharpMultiplier", 1f);
        Scribe_Values.Look(ref neutroniumBluntMultiplier, "neutroniumBluntMultiplier", 1f);
    }

    public void ResetToDefaults()
    {
        apparelSharpMultiplier = 1f;
        apparelBluntMultiplier = 1f;
        neutroniumSharpMultiplier = 1f;
        neutroniumBluntMultiplier = 1f;
    }
}
