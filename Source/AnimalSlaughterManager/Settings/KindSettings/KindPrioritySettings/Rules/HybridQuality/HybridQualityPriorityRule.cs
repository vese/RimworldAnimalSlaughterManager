using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The rule by the hybrid quality of Vanilla Genetics Expanded: the animal whose quality is not below the level, or
/// below it. The direction is switched by a click on the label, the level is chosen in the row from the six grades of
/// the game — Poor to Legendary; Awful is below every one of them, so «below Poor» takes it alone. The quality is
/// compared in the order of the game's enumeration: «not below X» and «below X» with one X divide all the animals
/// without a gap. An animal without the mod's comp — the mod is off, or it renamed the field — matches neither.
/// The condition of the special lists by the hybrid quality shares no code with this rule: it is a class of its own.
/// </summary>
public class HybridQualityPriorityRule : BasePriorityRule
{
    /// <summary>The levels the row offers, lowest first: the game's grades from Poor to Legendary.</summary>
    public static readonly QualityCategory[] Levels =
    [
        QualityCategory.Poor,
        QualityCategory.Normal,
        QualityCategory.Good,
        QualityCategory.Excellent,
        QualityCategory.Masterwork,
        QualityCategory.Legendary,
    ];

    /// <summary>The level of a new rule: the quality the mod gives a hybrid it made itself.</summary>
    public const QualityCategory DefaultLevel = QualityCategory.Normal;

    /// <summary>Where a level from a save or a file that is not on the list comes: the lowest grade of the list.</summary>
    public const QualityCategory LowestLevel = QualityCategory.Poor;

    /// <summary>The width of the level button in the row: the longest label of the game («masterwork») and the margins of the button.</summary>
    public const float RowFieldWidth = 84f;

    /// <summary>True — «not below», false — «below».</summary>
    public bool above = true;

    /// <summary>The level of the rule.</summary>
    public QualityCategory quality = DefaultLevel;

    public override string Label =>
        (above ? ASMKeys.CondHybridQualityAbove : ASMKeys.CondHybridQualityBelow).Translate(quality.GetLabel());

    public override BasePriorityRule Clone() => new HybridQualityPriorityRule { above = above, quality = quality };

    public override BasePriorityRulePreset ToPreset() => new HybridQualityRulePreset { Above = above, Quality = quality };

    public HybridQualityPriorityRule()
    {
    }

    public HybridQualityPriorityRule(HybridQualityRulePreset preset)
    {
        above = preset.Above;
        quality = NormalizeLevel(preset.Quality);
    }

    private static readonly Type[] hybridQualitySetTypes = [typeof(HybridQualityRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => hybridQualitySetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is HybridQualityPriorityRule rule && above == rule.above && quality == rule.quality;

    protected override void ChangeVariantInternal() => above = !above;

    public override bool Matches(Pawn? p) =>
        HybridQualityHelper.TryGetQuality(p, out var value) && (above ? value >= quality : value < quality);

    // A notice, not a validation problem: the rule stays in the list and keeps matching (nothing).
    public override string? GetKindWarning(ThingDef animalDef) =>
        animalDef != null && !HybridQualityHelper.IsHybridQualityKind(animalDef) ? ASMKeys.HybridQualityImpossibleTip.Translate().Resolve() : null;

    // The rule is for a kind with the hybrid quality alone: it is neither offered to the other kinds nor brought to them
    // by a preset; one already in a list, from a save, stays with its notice.
    public override bool WorksForKind(ThingDef? animalDef) => animalDef == null || HybridQualityHelper.IsHybridQualityKind(animalDef);

    public override float GetRowFieldWidth() => RowFieldWidth;

    public override void DrawRowField(Rect rect) =>
        Dropdown.DrawEnum(rect.x, rect.y, rect.width, quality, Levels, LevelLabel, SetLevel);

    private static readonly Func<QualityCategory, TaggedString> LevelLabel = level => level.GetLabel();

    private void SetLevel(QualityCategory level)
    {
        if (level == quality)
        {
            return;
        }

        quality = level;
        SettingsChangeTracker.Raise();
    }

    /// <summary>A level from a save or a file: the level itself when the row offers it, else the lowest one.</summary>
    public static QualityCategory NormalizeLevel(QualityCategory level) => Levels.Contains(level) ? level : LowestLevel;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref above, "above", true);
        Scribe_Values.Look(ref quality, "quality", DefaultLevel);

        // The game gives an object it read through Scribe_Deep a post-load pass of its own and calls its ExposeData in
        // PostLoadInit: a level of another build — or edited by hand — that the row does not offer comes to the lowest
        // one here. The pass comes once per load, and the bringing is idempotent.
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            quality = NormalizeLevel(quality);
        }
    }
}
