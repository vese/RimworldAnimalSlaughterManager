using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// A breeding ("keep") target: keep a number of animals of a kind that carry an ATS trait,
/// optionally scoped by age and sex.
/// </summary>
public class TraitProtectRule : ITraitRule, IProtectRule, IExposable
{
    public HediffDef? trait;
    public int keepCount = 1;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

    public bool HasNullDef => trait is null;

    public TraitProtectRule() { }
    public TraitProtectRule(HediffDef t) { trait = t; }

    public TraitProtectRule(TraitProtectRulePreset preset)
    {
        trait = preset.trait != null ? DefDatabase<HediffDef>.GetNamed(preset.trait, false) : null;
        keepCount = preset.keepCount;
        Enum.TryParse(preset.ageScope, out ageScope);
        Enum.TryParse(preset.genderScope, out genderScope);
    }

    public BaseSpecialRulePreset ToPreset() => new TraitProtectRulePreset
    {
        trait = trait?.defName,
        keepCount = keepCount,
        ageScope = ageScope.ToString(),
        genderScope = genderScope.ToString()
    };

    public ISpecialRule Copy() => new TraitProtectRule
    {
        trait = trait,
        keepCount = keepCount,
        ageScope = ageScope,
        genderScope = genderScope
    };

    public void SetTrait(HediffDef newTrait)
    {
        trait = newTrait;
    }

    public void SetKeepCount(int value)
    {
        keepCount = value;
        SettingsChangeTracker.Raise();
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

    /// <summary>The first keepCount animals matching the rule, in the keep order the engine
    /// supplies (the kind's age preferences).</summary>
    public List<Pawn> SelectKeepReserved(List<Pawn> kindPawns)
    {
        if (trait == null || keepCount <= 0)
        {
            return [];
        }

        return kindPawns.Where(Matches).Take(keepCount).ToList();
    }

    public string Label => trait is null ? RulesConstants.MissingLabel : trait.LabelCap;

    public virtual void ExposeData()
    {
        Scribe_Defs.Look(ref trait, "trait");
        Scribe_Values.Look(ref keepCount, "keepCount", 1);
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }
}
