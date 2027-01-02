using System.Linq;
using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The condition by the hybrid quality of Vanilla Genetics Expanded in the special lists — protection and force-cull:
/// the animal whose quality is not below the level, or below it. The direction is switched by a click on the label, the
/// level is chosen in the row from the six grades of the game. The quality does not depend on the animal's age or sex:
/// the condition takes every age group and both sexes, and a kind without sexes gets the same answers as any condition.
/// A condition of the special lists' own: it shares no code with the rule by the hybrid quality of the priority lists —
/// the two keep their own labels, matching, direction switch and level menus — and reaches the mod through the
/// helper alone.
/// </summary>
public sealed class HybridQualityCondition : SpecialListCondition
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

    /// <summary>The level of a new condition: the quality the mod gives a hybrid it made itself.</summary>
    public const QualityCategory DefaultLevel = QualityCategory.Normal;

    /// <summary>Where a level from a save or a file that is not on the list comes: the lowest grade of the list.</summary>
    public const QualityCategory LowestLevel = QualityCategory.Poor;

    /// <summary>The width of the level button in the row: the longest label of the game («masterwork») and the margins of the button.</summary>
    public const float RowFieldWidth = 84f;

    /// <summary>True — «not below», false — «below».</summary>
    public bool above = true;

    /// <summary>The level of the condition.</summary>
    public QualityCategory quality = DefaultLevel;

    public HybridQualityCondition()
    {
    }

    public HybridQualityCondition(HybridQualityConditionPreset preset)
    {
        above = preset.Above;
        quality = NormalizeLevel(preset.Quality);
    }

    public override string Label =>
        (above ? ASMKeys.CondHybridQualityAbove : ASMKeys.CondHybridQualityBelow).Translate(quality.GetLabel());

    public override bool Matches(Pawn? pawn) =>
        HybridQualityHelper.TryGetQuality(pawn, out var value) && (above ? value >= quality : value < quality);

    // A notice, not a validation problem: the condition stays in the rule and keeps matching (nothing).
    public override string? GetKindWarning(ThingDef animalDef) =>
        animalDef != null && !HybridQualityHelper.IsHybridQualityKind(animalDef) ? ASMKeys.HybridQualityImpossibleTip.Translate().Resolve() : null;

    // The condition is for a kind with the hybrid quality alone: it is neither offered to the other kinds nor brought
    // to them by a preset; one already in a list, from a save, stays with its notice.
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

    protected override void ChangeVariantInternal() => above = !above;

    public override SpecialListCondition Clone() => new HybridQualityCondition { above = above, quality = quality };

    public override SpecialListConditionPreset ToPreset() => new HybridQualityConditionPreset { Above = above, Quality = quality };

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
