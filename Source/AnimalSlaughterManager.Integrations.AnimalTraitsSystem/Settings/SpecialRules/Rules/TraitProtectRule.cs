using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// A breeding ("keep") target: keep a number of animals of a kind that carry an ATS trait,
/// optionally scoped by age, sex, and the trait's inheritability. When inheritable, the
/// selection biases toward keeping a breeding pair.
/// </summary>
public class TraitProtectRule : ITraitRule, IProtectRule, IExposable
{
    public HediffDef? trait;
    public int keepCount = 1;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;
    public TraitInheritability inheritMode = TraitInheritability.Both;

    public bool HasNullDef => trait is null;

    public TraitProtectRule() { }
    public TraitProtectRule(HediffDef t) { trait = t; }

    public TraitProtectRule(TraitProtectRulePreset preset)
    {
        trait = preset.trait != null ? DefDatabase<HediffDef>.GetNamed(preset.trait, false) : null;
        keepCount = preset.keepCount;
        Enum.TryParse(preset.ageScope, out ageScope);
        Enum.TryParse(preset.genderScope, out genderScope);
        Enum.TryParse(preset.inheritMode, out inheritMode);
    }

    public BaseSpecialRulePreset ToPreset() => new TraitProtectRulePreset
    {
        trait = trait?.defName,
        keepCount = keepCount,
        ageScope = ageScope.ToString(),
        genderScope = genderScope.ToString(),
        inheritMode = inheritMode.ToString()
    };

    public ISpecialRule Copy() => new TraitProtectRule
    {
        trait = trait,
        keepCount = keepCount,
        ageScope = ageScope,
        genderScope = genderScope,
        inheritMode = inheritMode,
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

    public void SetInheritability(TraitInheritability value)
    {
        inheritMode = value;
        SettingsChangeTracker.Raise();
    }

    public bool Matches(Pawn? pawn) => pawn != null && TraitRuleMatch.Matches(pawn, this);

    public List<Pawn> SelectKeepReserved(List<Pawn> kindPawns)
    {
        var keep = new List<Pawn>();

        if (trait == null || keepCount <= 0)
        {
            return keep;
        }

        var bearers = kindPawns
            .Where(p => AnimalTraitsAccess.HasTrait(p, trait)
                && TraitRuleMatch.AgeMatches(p, ageScope)
                && TraitRuleMatch.GenderMatches(p, genderScope))
            .OrderBy(p => p.ageTracker.AgeBiologicalTicks)
            .ToList();

        // An inheritable trait biases the selection toward keeping a breeding pair.
        bool biasPair = inheritMode != TraitInheritability.NonInheritable && AnimalTraitsAccess.IsInheritable(trait);

        if (biasPair)
        {
            var male = bearers.FirstOrDefault(p => p.gender == Gender.Male && p.ageTracker.CurLifeStage.reproductive);
            var female = bearers.FirstOrDefault(p => p.gender == Gender.Female && p.ageTracker.CurLifeStage.reproductive);

            if (male != null)
            {
                keep.Add(male);
            }

            if (female != null)
            {
                keep.Add(female);
            }
        }

        foreach (var bearer in bearers)
        {
            if (keep.Count >= keepCount)
            {
                break;
            }

            if (!keep.Contains(bearer))
            {
                keep.Add(bearer);
            }
        }

        return keep;
    }

    public string Label => trait is null ? RulesConstants.MissingLabel : trait.LabelCap;

    public virtual void ExposeData()
    {
        Scribe_Defs.Look(ref trait, "trait");
        Scribe_Values.Look(ref keepCount, "keepCount", 1);
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
        Scribe_Values.Look(ref inheritMode, "inheritMode", TraitInheritability.Both);
    }
}
