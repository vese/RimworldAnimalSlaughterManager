using RimWorld;
using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The age threshold condition in the special lists — protection and force-cull: the animal whose biological age is
/// not less than the threshold or is under it, whole years. The direction is switched by a click on the label, the
/// threshold is edited in the field of the row. An age exactly at the threshold is «not less than it». The age is compared
/// in ticks, at the game's own ticks per year.
/// A condition of the special lists' own: it shares no code with the age threshold rule of the priority lists — the
/// two keep their own labels, matching and direction switch.
/// </summary>
public sealed class AgeThresholdCondition : SpecialListCondition
{
    /// <summary>The threshold field takes whole years, from this lowest …</summary>
    public const int MinThresholdYears = 1;

    /// <summary>… to this highest one: a margin over the longest-lived animals — the «ancient» life stage of a dragon is
    /// 1400 years, the animals of Core live to hundreds.</summary>
    public const int MaxThresholdYears = 5000;

    /// <summary>The threshold of a new condition: one year.</summary>
    public const int DefaultThresholdYears = 1;

    /// <summary>The width of the threshold field in the row: four digits and the margins of the field.</summary>
    public const float RowFieldWidth = 72f;

    /// <summary>True — «not less than», false — «under».</summary>
    public bool atLeast = true;

    /// <summary>The threshold in whole years.</summary>
    public int years = DefaultThresholdYears;

    public AgeThresholdCondition()
    {
    }

    public AgeThresholdCondition(AgeThresholdConditionPreset preset)
    {
        atLeast = preset.AtLeast;
        years = NormalizeThreshold(preset.Years);
    }

    public override string Label => (atLeast ? ASMKeys.CondAgeAtLeast : ASMKeys.CondAgeUnder).Translate(years.ToString());

    public override bool Matches(Pawn? pawn)
    {
        if (pawn == null)
        {
            return false;
        }

        long limit = (long)years * GenDate.TicksPerYear;
        long age = pawn.ageTracker.AgeBiologicalTicks;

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

    protected override void ChangeVariantInternal() => atLeast = !atLeast;

    public override SpecialListCondition Clone() => new AgeThresholdCondition { atLeast = atLeast, years = years };

    public override SpecialListConditionPreset ToPreset() => new AgeThresholdConditionPreset { AtLeast = atLeast, Years = years };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref atLeast, "atLeast", true);
        Scribe_Values.Look(ref years, "years", DefaultThresholdYears);

        // The game gives an object it read through Scribe_Deep a post-load pass of its own and calls its ExposeData in
        // PostLoadInit — to this condition as to the conditions of the other kinds. A threshold from a save — of another
        // build, or edited by hand — beyond the field comes to the nearest bound here; the pass comes once per load, and
        // the list's own pass may come before or after it: the bringing is idempotent, it changes nothing once done.
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            years = NormalizeThreshold(years);
        }
    }
}
