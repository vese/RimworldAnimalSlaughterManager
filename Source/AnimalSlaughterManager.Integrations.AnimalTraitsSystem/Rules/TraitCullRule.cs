using System;
using System.Collections;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A "cull" target: animals of a kind carrying this trait are prioritized for slaughter,
/// optionally scoped by age, sex, and the trait's inheritability.
/// </summary>
public class TraitCullRule : ITraitRule, IExposable
{
    public HediffDef? trait;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;
    public TraitInheritability inheritMode = TraitInheritability.Both;

    public bool HasNullDef => trait is null;

    public TraitCullRule() { }
    public TraitCullRule(HediffDef t) { trait = t; }

    public TraitCullRule(TraitCullRulePreset preset)
    {
        trait = preset.trait != null ? DefDatabase<HediffDef>.GetNamed(preset.trait, false) : null;
        Enum.TryParse(preset.ageScope, out ageScope);
        Enum.TryParse(preset.genderScope, out genderScope);
        Enum.TryParse(preset.inheritMode, out inheritMode);
    }

    public BaseSpecialRulePreset ToPreset() => new TraitCullRulePreset
    {
        trait = trait?.defName,
        ageScope = ageScope.ToString(),
        genderScope = genderScope.ToString(),
        inheritMode = inheritMode.ToString()
    };

    public ISpecialRule Copy() => new TraitCullRule
    {
        trait = trait,
        ageScope = ageScope,
        genderScope = genderScope,
        inheritMode = inheritMode,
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

    public void SetInheritability(TraitInheritability value)
    {
        inheritMode = value;
        SettingsChangeTracker.Raise();
    }

    public bool Matches(Pawn? pawn) => pawn != null && TraitRuleMatch.Matches(pawn, this);

    public string Label => trait is null ? RulesConstants.MissingLabel : trait.LabelCap;

    public virtual void ExposeData()
    {
        Scribe_Defs.Look(ref trait, "trait");
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
        Scribe_Values.Look(ref inheritMode, "inheritMode", TraitInheritability.Both);
    }
}
