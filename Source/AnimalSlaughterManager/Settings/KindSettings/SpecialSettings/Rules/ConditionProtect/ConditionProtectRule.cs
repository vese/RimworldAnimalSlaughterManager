using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A protection rule: keeps up to keepCount animals of the kind that meet the condition, of the rule's age group
/// and sex.
/// </summary>
public class ConditionProtectRule : ConditionSpecialRule, IProtectRule
{
    public int keepCount = 1;

    public ConditionProtectRule()
    {
    }

    public ConditionProtectRule(ConditionProtectRulePreset preset)
    {
        condition = preset.Condition?.ToCondition();
        ageScope = preset.AgeScope;
        genderScope = preset.GenderScope;
        keepCount = preset.KeepCount;
    }

    public override ISpecialRule Copy() => new ConditionProtectRule { condition = condition?.Clone(), keepCount = keepCount, ageScope = ageScope, genderScope = genderScope };

    public override BaseSpecialRulePreset ToPreset() => new ConditionProtectRulePreset
    {
        Condition = condition?.ToPreset(),
        KeepCount = keepCount,
        AgeScope = ageScope,
        GenderScope = genderScope
    };

    /// <summary>
    /// The animals this rule keeps among the kind's pawns, which come most worth keeping first (by the age
    /// preferences).
    /// </summary>
    public List<Pawn> SelectProtected(List<Pawn> kindPawns)
    {
        if (condition is null || keepCount <= 0)
        {
            return [];
        }

        return [.. kindPawns.Where(Matches).Take(keepCount)];
    }

    public void SetKeepCount(int value)
    {
        keepCount = value;
        SettingsChangeTracker.Raise();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref keepCount, "keepCount", 1);
    }
}
