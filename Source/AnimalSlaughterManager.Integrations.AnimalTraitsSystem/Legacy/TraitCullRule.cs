using System;
using Verse;

namespace ASM;

/// <summary>
/// The force-cull rule by an ATS trait as it was before the condition rules: kept to read what was saved under this
/// class name — main's lists name no class, the branch's name this one — and replaced by its current form as soon as
/// it is loaded (ILegacySpecialRule). Everything else it is asked for it does as that rule. Delete together with the
/// rest of the Legacy folder.
/// </summary>
[Obsolete]
public class TraitCullRule : ILegacySpecialRule, ISpecialRule, IExposable
{
    public HediffDef? trait;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

    public bool HasNullDef => trait is null;

    public ISpecialRule ToCurrentRule() => Current();

    public bool Matches(Pawn? pawn) => Current().Matches(pawn);

    public bool WorksForKind(ThingDef? animalDef) => Current().WorksForKind(animalDef);

    public ISpecialRule Copy() => Current();

    public BaseSpecialRulePreset ToPreset() => Current().ToPreset();

    public void ExposeData()
    {
        Scribe_Defs.Look(ref trait, "trait");
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }

    private ConditionCullRule Current() => new()
    {
        condition = new TraitCondition { has = true, trait = trait },
        ageScope = ageScope,
        genderScope = genderScope
    };
}
