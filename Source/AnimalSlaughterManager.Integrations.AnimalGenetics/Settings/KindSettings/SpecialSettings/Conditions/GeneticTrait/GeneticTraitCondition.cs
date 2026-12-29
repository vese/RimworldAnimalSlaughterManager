using RimWorld;
using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The condition of an Animal Genetics genetic trait in the special lists — protection and force-cull: the animal
/// whose value of the genetic trait is below or above the threshold, a share of the norm (100 % — the genetic trait
/// without a deviation). One genetic trait; the direction is switched by a click on the label, the threshold is edited
/// in the field of the row. A value exactly at the threshold is neither below nor above it.
/// A condition of the special lists' own: it shares no code with the genetic trait rule of the priority lists — the
/// two keep their own labels, matching, direction switch and submenus — and reaches the mod through AgApi alone.
/// </summary>
public sealed class GeneticTraitCondition : SpecialListCondition
{
    /// <summary>The threshold field takes whole percents, from this lowest …</summary>
    public const int MinThresholdPercent = 0;

    /// <summary>… to this highest one: twice the norm. Animal Genetics caps no genetic trait, and its values cluster
    /// around the norm.</summary>
    public const int MaxThresholdPercent = 200;

    /// <summary>One step of the field's buttons «−» / «+» and of the keys «up» / «down» in it: one percent whatever the
    /// modifier keys are — the adjusters of the game multiply their step by them, the threshold is a whole number of
    /// percents.</summary>
    public const int ThresholdStep = 1;

    /// <summary>The norm — the threshold of a new condition: the value of an animal the mod gave no genetic trait.</summary>
    public const float DefaultThreshold = 1f;

    /// <summary>The width of the threshold field in the row: the text under three digits and the two step buttons of the
    /// field with their gaps.</summary>
    public const float RowFieldWidth = 40f + NumericFieldHelper.ArrowGap + NumericFieldHelper.ArrowSize + NumericFieldHelper.ArrowGap + NumericFieldHelper.ArrowSize;

    /// <summary>True — «above», false — «below».</summary>
    public bool above;

    /// <summary>The threshold as a share of the norm: 1.0 is 100 %.</summary>
    public float threshold = DefaultThreshold;

    public StatDef? geneticTrait;

    public GeneticTraitCondition()
    {
    }

    public GeneticTraitCondition(GeneticTraitConditionPreset preset)
    {
        above = preset.Above;
        threshold = NormalizeThreshold(preset.Threshold);
        geneticTrait = preset.GeneticTrait == null ? null : (StatDef?)GenDefDatabase.GetDef(typeof(StatDef), preset.GeneticTrait, false);
    }

    public override bool HasNullDef => geneticTrait == null;

    public override string Label =>
        (above ? ASMKeys.CondGeneticTraitAbove : ASMKeys.CondGeneticTraitBelow).Translate(GetGeneticTraitName(), GetThresholdPercent().ToString());

    public override bool Matches(Pawn? pawn)
    {
        // Without a value to read — the mod is off or does not count the genetic trait — the condition matches no
        // animal, in neither direction.
        if (pawn == null || !AgApi.TryGetGeneticTraitValue(pawn, geneticTrait, out var value))
        {
            return false;
        }

        return above ? value > threshold : value < threshold;
    }

    // A notice, not a validation problem: the rule stays in the list and keeps matching (nothing).
    public override string? GetKindWarning(ThingDef animalDef)
    {
        if (geneticTrait == null)
        {
            return null;
        }

        if (AgApi.IsYieldGeneticTrait(geneticTrait) && animalDef != null && !AgApi.IsGatherable(animalDef))
        {
            return ASMKeys.GeneticTraitRuleNotGatherable.Translate();
        }

        if (AgApi.IsGeneticTraitTracked(geneticTrait))
        {
            return null;
        }

        return AgApi.IsActive ? ASMKeys.GeneticTraitRuleUntracked.Translate() : ASMKeys.GeneticTraitConditionNeedsAg.Translate();
    }

    // The yield genetic trait is given to gatherable animals alone: such a condition is neither offered to the other
    // kinds nor brought to them by a preset; a rule already in a list, from a save, stays with its notice.
    public override bool WorksForKind(ThingDef? animalDef) =>
        animalDef == null || !AgApi.IsYieldGeneticTrait(geneticTrait) || AgApi.IsGatherable(animalDef);

    public override float GetRowFieldWidth() => RowFieldWidth;

    public override void DrawRowField(Rect rect)
    {
        TooltipHandler.TipRegion(rect, ASMKeys.GeneticTraitThresholdTip.Translate());
        ApplyThresholdPercent(NumericFieldHelper.Draw(rect, GetThresholdPercent(), MinThresholdPercent, MaxThresholdPercent, ThresholdStep));
    }

    /// <summary>
    /// Takes the text of the threshold field as the field of the mod reads it (<see cref="NumericFieldHelper.TryTakeText"/>
    /// within the bounds of the field): an emptied field is 0, a number beyond the bounds is the nearest bound — at once;
    /// a text that is not a number of the field, and the current value, are left alone.
    /// </summary>
    public bool ApplyThresholdText(string text) =>
        NumericFieldHelper.TryTakeText(text, MinThresholdPercent, MaxThresholdPercent, out var percent) && ApplyThresholdPercent(percent);

    /// <summary>
    /// One step of the threshold by the buttons «−» / «+» of the field or by the keys «up» / «down» in it
    /// (<see cref="NumericFieldHelper.Step"/> within the bounds of the field, by <see cref="ThresholdStep"/> towards
    /// <paramref name="delta"/>): at a bound a step out of it changes nothing — false, as the current value does.
    /// </summary>
    public bool ApplyThresholdStep(int delta) =>
        ApplyThresholdPercent(NumericFieldHelper.Step(GetThresholdPercent(), delta * ThresholdStep, MinThresholdPercent, MaxThresholdPercent));

    private bool ApplyThresholdPercent(int percent)
    {
        if (percent == GetThresholdPercent())
        {
            return false;
        }

        threshold = percent / 100f;
        SettingsChangeTracker.Raise();
        return true;
    }

    public int GetThresholdPercent() => (int)Math.Round(threshold * 100f);

    // A threshold from a file or a save: the norm when it is not a number, the nearest bound when beyond them.
    public static float NormalizeThreshold(float share) =>
        float.IsNaN(share) ? DefaultThreshold : Math.Max(0f, Math.Min(MaxThresholdPercent / 100f, share));

    protected override void ChangeVariantInternal() => above = !above;

    public override SpecialListCondition Clone() => new GeneticTraitCondition { above = above, threshold = threshold, geneticTrait = geneticTrait };

    public override SpecialListConditionPreset ToPreset() => new GeneticTraitConditionPreset { Above = above, Threshold = threshold, GeneticTrait = geneticTrait?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref above, "above", false);
        Scribe_Values.Look(ref threshold, "threshold", DefaultThreshold);
        Scribe_Defs.Look(ref geneticTrait, "geneticTrait");

        // The game gives an object it read through Scribe_Deep a post-load pass of its own and calls its ExposeData in
        // PostLoadInit — to this condition as to the genetic trait rule of the priority lists. A threshold from a save — of
        // another build, or edited by hand — beyond the field comes to the nearest bound here; the pass may repeat, and the
        // list's own pass may come before or after it: the bringing changes nothing once it is done.
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            threshold = NormalizeThreshold(threshold);
        }
    }

    private string GetGeneticTraitName() => geneticTrait == null ? ConditionConstants.MissingLabel : AgApi.GetGeneticTraitLabel(geneticTrait);
}
