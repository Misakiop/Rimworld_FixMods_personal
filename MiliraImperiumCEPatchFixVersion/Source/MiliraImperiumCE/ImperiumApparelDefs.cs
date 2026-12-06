using System.Collections.Generic;

namespace MiliraImperiumCE;

internal static class ImperiumApparelDefs
{
    internal const string NeutroniumDefName = "Milira_Neutronium";

    private static readonly HashSet<string> DefNames = new()
    {
        "Kiiro_Kipfei_Attire",
        "Kiiro_Kipfei_Hat",
        "Kiiro_RetroKnightArmor",
        "Kiiro_RetroKnightHelmet",
        "Milira_Artemis_Katia",
        "Milira_CelestialDress",
        "Milira_CelestialDressHairDeco",
        "Milira_CombatantCoat",
        "Milira_CombatantMask",
        "Milira_CombatantSuit",
        "Milira_DarkWarriorAttire",
        "Milira_DarkWarriorFeatherDeco",
        "Milira_DellinAttire",
        "Milira_DellinBeret",
        "Milira_eartag",
        "Milira_ElitePirateArmor",
        "Milira_ElitePirateDeco",
        "Milira_FeatherDeco",
        "Milira_HeavyPowerArmor",
        "Milira_ImperiumChefHat",
        "Milira_ImperiumOrdinaryHatI",
        "Milira_ImperiumOrdinaryHatIII",
        "Milira_ImperiumOrdinaryI",
        "Milira_ImperiumOrdinaryIII",
        "Milira_ImperiumOrdinaryIV",
        "Milira_ImperiumOrdinaryV",
        "Milira_MarinePowerArmor",
        "Milira_MarinePowerHelmet",
        "Milira_NavalUniform",
        "Milira_NavigatorUniform",
        "Milira_PirateArmor",
        "Milira_PirateHeadSet",
        "Milira_PoseidonHeadset",
        "Milira_Priest_Uniform",
        "Milira_RetroHunterHelmet",
        "Milira_RetroHunterSuit",
        "Milira_RetroKnightArmor",
        "Milira_RetroKnightHelmet",
        "Milira_RetroNavalUniform",
        "Milira_SafetyHelmet",
        "Milira_SarielArmor",
        "Milira_SarielDeco",
        "Milira_ShadowCombatSuit",
        "Milira_ShadowTacticalGoggles",
        "Milira_SisterDress_Skuld",
        "Milira_TacticalHeadset",
        "Milira_ThermalJumpsuit",
    };

    internal static bool IsPatchedApparel(string? defName) =>
        defName != null && DefNames.Contains(defName);
}
