using Verse;

namespace ASM;

/// <summary>
/// Whether the mod offers the player an item the kind can't use: a skill the game doesn't train the kind's animals
/// in, an implant the game doesn't let be given to them, a disease the game brings to none of them, or a trait
/// Animal Traits System doesn't give them. What is impossible is told by the game or by ATS — the same answer that
/// marks a rule's row (<see cref="TrainingApplicabilityHelper"/>, <see cref="HediffApplicabilityHelper"/>,
/// <c>AtsApi.IsTraitApplicableToKind</c>); whether the player wants such items offered is the mod's setting
/// (<c>ASMMod.Settings.showImpossibleItems</c>, on by default). The setting is about what is offered for choice
/// only — the skills, implants and diseases submenus of both families' menus and the trait table; a rule or a
/// condition already in a list keeps the notice in its row either way: it is the player's own, and the notice is what
/// says it does not work for the kind.
/// </summary>
public static class ImpossibleItemsHelper
{
    /// <summary>Whether a menu or a table offers the item: a possible one always; an impossible one only while the
    /// mod's setting shows them. Without the mod's settings — outside the game — they are shown.</summary>
    public static bool IsShown(bool applicable) => applicable || IsSettingOn();

    /// <summary>Whether the skills submenu of the kind is offered at all: always while the setting shows the
    /// impossible skills; otherwise only for a kind the game trains in at least one skill — the item «Training...»
    /// is left out where its submenu would be empty. True without a kind.</summary>
    public static bool IsSkillSubmenuOffered(ThingDef? kind) => IsSettingOn() || TrainingApplicabilityHelper.IsTrainableKind(kind);

    /// <summary>Whether the implants submenu of the kind is offered at all: always while the setting shows the
    /// impossible implants; otherwise only for a kind the game lets at least one implant be given to — the item
    /// «Implant...» is left out where its submenu would be empty. True without a kind.</summary>
    public static bool IsImplantSubmenuOffered(ThingDef? kind) => IsSettingOn() || HediffApplicabilityHelper.IsImplantableKind(kind);

    /// <summary>Whether the diseases submenu of the kind is offered at all: always while the setting shows the
    /// impossible diseases; otherwise only for a kind the game brings at least one disease to — the item «Disease...»
    /// is left out where its submenu would be empty. True without a kind.</summary>
    public static bool IsDiseaseSubmenuOffered(ThingDef? kind) => IsSettingOn() || HediffApplicabilityHelper.IsReachableByDiseaseKind(kind);

    private static bool IsSettingOn() => ASMMod.Settings?.showImpossibleItems ?? true;
}
