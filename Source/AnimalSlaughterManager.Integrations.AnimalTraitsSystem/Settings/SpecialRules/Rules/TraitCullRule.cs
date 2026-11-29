using System;
using System.Collections;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A force-cull rule: animals of a kind carrying this trait are slaughtered regardless of the
/// limits, optionally scoped by age and sex.
/// </summary>
public class TraitCullRule : ITraitRule, IExposable
{
    public HediffDef? trait;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

    public bool HasNullDef => trait is null;

    public TraitCullRule() { }
    public TraitCullRule(HediffDef t) { trait = t; }

    public TraitCullRule(TraitCullRulePreset preset)
    {
        trait = preset.trait != null ? DefDatabase<HediffDef>.GetNamed(preset.trait, false) : null;
        Enum.TryParse(preset.ageScope, out ageScope);
        Enum.TryParse(preset.genderScope, out genderScope);
    }

    public BaseSpecialRulePreset ToPreset() => new TraitCullRulePreset
    {
        trait = trait?.defName,
        ageScope = ageScope.ToString(),
        genderScope = genderScope.ToString()
    };

    public ISpecialRule Copy() => new TraitCullRule
    {
        trait = trait,
        ageScope = ageScope,
        genderScope = genderScope
    };

    public void SetTrait(HediffDef newTrait)
    {
        trait = newTrait;
    }

    public void SetAgeScope(AgeScope value)
    {
        ageScope = value;
        SettingsChangeTracker.Raise();
    }

    public void SetGenderScope(GenderScope value)
    {
        genderScope = value;
        SettingsChangeTracker.Raise();
    }

    public bool Matches(Pawn? pawn) =>
        pawn != null
        && trait != null
        && AnimalTraitsAccess.HasTrait(pawn, trait)
        && ageScope.Matches(pawn)
        && genderScope.Matches(pawn);

    public string Label => trait is null ? RulesConstants.MissingLabel : trait.LabelCap;

    public virtual void ExposeData()
    {
        Scribe_Defs.Look(ref trait, "trait");
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }
}
