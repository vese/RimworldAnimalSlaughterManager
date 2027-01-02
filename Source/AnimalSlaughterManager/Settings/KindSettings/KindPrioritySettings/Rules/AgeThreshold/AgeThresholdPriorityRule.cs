using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The rule of an age threshold: the animal whose biological age is not less than the threshold or is under it — whole
/// years. The direction is switched by a click on the label, the threshold is edited in the field of the row. An age
/// exactly at the threshold is «not less than it». The age is compared in ticks, at the game's own ticks per year, as the
/// order «oldest first» of the slaughter list reads it.
/// </summary>
public class AgeThresholdPriorityRule : BasePriorityRule
{
    /// <summary>The threshold field takes whole years, from this lowest …</summary>
    public const int MinThresholdYears = 1;

    /// <summary>… to this highest one: a margin over the longest-lived animals — the «ancient» life stage of a dragon is
    /// 1400 years, the animals of Core live to hundreds.</summary>
    public const int MaxThresholdYears = 5000;

    /// <summary>The threshold of a new rule: one year.</summary>
    public const int DefaultThresholdYears = 1;

    /// <summary>The width of the threshold field in the row: four digits and the margins of the field.</summary>
    public const float RowFieldWidth = 72f;

    /// <summary>True — «not less than», false — «under».</summary>
    public bool atLeast = true;

    /// <summary>The threshold in whole years.</summary>
    public int years = DefaultThresholdYears;

    public override string Label => (atLeast ? ASMKeys.CondAgeAtLeast : ASMKeys.CondAgeUnder).Translate(years.ToString());

    public override BasePriorityRule Clone() => new AgeThresholdPriorityRule { atLeast = atLeast, years = years };

    public override BasePriorityRulePreset ToPreset() => new AgeThresholdRulePreset { AtLeast = atLeast, Years = years };

    public AgeThresholdPriorityRule()
    {
    }

    public AgeThresholdPriorityRule(AgeThresholdRulePreset preset)
    {
        atLeast = preset.AtLeast;
        years = NormalizeThreshold(preset.Years);
    }

    private static readonly Type[] ageThresholdSetTypes = [typeof(AgeThresholdRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => ageThresholdSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is AgeThresholdPriorityRule rule && atLeast == rule.atLeast && years == rule.years;

    protected override void ChangeVariantInternal() => atLeast = !atLeast;

    public override bool Matches(Pawn? p)
    {
        if (p == null)
        {
            return false;
        }

        long limit = (long)years * GenDate.TicksPerYear;
        long age = p.ageTracker.AgeBiologicalTicks;

        return atLeast ? age >= limit : age < limit;
    }

    public override float GetRowFieldWidth() => RowFieldWidth;

    public override void DrawRowField(Rect rect)
    {
        TooltipHandler.TipRegion(rect, ASMKeys.AgeThresholdTip.Translate());
        ApplyThresholdYears(NumericFieldHelper.Draw(rect, years, MinThresholdYears, MaxThresholdYears));
    }

    /// <summary>
    /// Takes the text of the threshold field as the field of the mod reads it (<see cref="NumericFieldHelper.TryTakeText"/>
    /// within the bounds of the field): an emptied field is the lowest bound, a number beyond the bounds is the nearest
    /// bound — at once; a text that is not a number of the field, and the current value, are left alone.
    /// </summary>
    public bool ApplyThresholdText(string text) =>
        NumericFieldHelper.TryTakeText(text, MinThresholdYears, MaxThresholdYears, out var taken) && ApplyThresholdYears(taken);

    private bool ApplyThresholdYears(int taken)
    {
        if (taken == years)
        {
            return false;
        }

        years = taken;
        SettingsChangeTracker.Raise();
        return true;
    }

    // A threshold from a file or a save: the nearest bound when beyond them.
    public static int NormalizeThreshold(int years) => Math.Max(MinThresholdYears, Math.Min(MaxThresholdYears, years));

    public override void ExposeData()
    {
        Scribe_Values.Look(ref atLeast, "atLeast", true);
        Scribe_Values.Look(ref years, "years", DefaultThresholdYears);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            years = NormalizeThreshold(years);
        }
    }
}
