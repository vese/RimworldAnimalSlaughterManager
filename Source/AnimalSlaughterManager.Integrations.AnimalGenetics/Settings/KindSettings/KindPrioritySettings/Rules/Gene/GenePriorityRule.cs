using RimWorld;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The rule of an Animal Genetics genetic trait: the animal whose value of the genetic trait is below or above the threshold — a
/// share of the norm, 100 % being the genetic trait without a deviation. One genetic trait; the direction is switched by a click
/// on the label, the threshold is edited in the field of the row. A value exactly at the threshold is neither
/// below nor above it.
/// </summary>
public class GenePriorityRule : BasePriorityRule
{
    /// <summary>The threshold field takes whole percents, from this lowest …</summary>
    public const int MinThresholdPercent = 0;

    /// <summary>… to this highest one: twice the norm. Animal Genetics caps no genetic trait, and its values cluster
    /// around the norm.</summary>
    public const int MaxThresholdPercent = 200;

    /// <summary>The norm — the threshold of a new rule: the value of an animal the mod gave no genetic trait.</summary>
    public const float DefaultThreshold = 1f;

    /// <summary>The width of the threshold field in the row: three digits and the margins of the field.</summary>
    public const float RowFieldWidth = 64f;

    /// <summary>True — «above», false — «below».</summary>
    public bool above;

    /// <summary>The threshold as a share of the norm: 1.0 is 100 %.</summary>
    public float threshold = DefaultThreshold;

    public StatDef? gene;

    public override bool HasNullDef => gene == null;

    public override string Label =>
        (above ? ASMKeys.CondGeneAbove : ASMKeys.CondGeneBelow).Translate(GetGeneName(), GetThresholdPercent().ToString());

    public override BasePriorityRule Clone() => new GenePriorityRule { above = above, threshold = threshold, gene = gene };

    public override BasePriorityRulePreset ToPreset() => new PriorityGeneRulePreset { Above = above, Threshold = threshold, Gene = gene?.defName };

    public GenePriorityRule()
    {
    }

    public GenePriorityRule(PriorityGeneRulePreset preset)
    {
        above = preset.Above;
        threshold = NormalizeThreshold(preset.Threshold);
        gene = preset.Gene == null ? null : (StatDef?)GenDefDatabase.GetDef(typeof(StatDef), preset.Gene, false);
    }

    private static readonly Type[] geneSetTypes = [typeof(GeneRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => geneSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is GenePriorityRule rule &&
        gene?.defName == rule.gene?.defName &&
        above == rule.above &&
        threshold == rule.threshold;

    protected override void ChangeVariantInternal() => above = !above;

    private string GetGeneName() => gene == null ? RulesConstants.MissingLabel : AgApi.GetGeneLabel(gene);

    public override bool Matches(Pawn? p)
    {
        // Without a value to read — the mod is off or does not count the genetic trait — the rule matches no animal.
        if (p == null || !AgApi.TryGetGeneValue(p, gene, out var value))
        {
            return false;
        }

        return above ? value > threshold : value < threshold;
    }

    // A notice, not a validation problem: the rule stays in the list and keeps matching (nothing).
    public override string? GetKindWarning(ThingDef animalDef)
    {
        if (gene == null)
        {
            return null;
        }

        if (AgApi.IsYieldGene(gene) && animalDef != null && !AgApi.IsGatherable(animalDef))
        {
            return ASMKeys.GeneRuleNotGatherable.Translate();
        }

        if (AgApi.IsGeneTracked(gene))
        {
            return null;
        }

        return AgApi.IsActive ? ASMKeys.GeneRuleGeneOff.Translate() : ASMKeys.GeneRuleNeedsAg.Translate();
    }

    // The yield genetic trait is given to gatherable animals alone; such a rule is neither offered to the other kinds
    // nor brought to them by a preset.
    public override bool WorksForKind(ThingDef? animalDef) =>
        animalDef == null || !AgApi.IsYieldGene(gene) || AgApi.IsGatherable(animalDef);

    public override float GetRowFieldWidth() => RowFieldWidth;

    public override void DrawRowField(Rect rect)
    {
        TooltipHandler.TipRegion(rect, ASMKeys.GeneThresholdTip.Translate());
        ApplyThresholdText(Widgets.TextField(rect, GetThresholdPercent().ToString()));
    }

    /// <summary>
    /// Takes the text of the threshold field: a whole number of percents within the bounds sets the threshold
    /// and raises the change; anything else — not a number, out of the bounds, the current value — is left alone.
    /// </summary>
    public bool ApplyThresholdText(string text)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var percent) ||
            percent < MinThresholdPercent || percent > MaxThresholdPercent || percent == GetThresholdPercent())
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

    public override void ExposeData()
    {
        Scribe_Values.Look(ref above, "above", false);
        Scribe_Values.Look(ref threshold, "threshold", DefaultThreshold);
        Scribe_Defs.Look(ref gene, "gene");

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            threshold = NormalizeThreshold(threshold);
        }
    }
}
