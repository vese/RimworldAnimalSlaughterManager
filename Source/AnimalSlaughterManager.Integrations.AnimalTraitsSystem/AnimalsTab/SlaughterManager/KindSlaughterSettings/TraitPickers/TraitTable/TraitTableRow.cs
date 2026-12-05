using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A row of the trait table: the trait and its modifiers over all of its stages — a later stage's modifier replaces an
/// earlier one's — each as the value to sort by and the text to show.
/// </summary>
public sealed class TraitTableRow
{
    public HediffDef Def { get; }
    public bool IsBad { get; }

    /// <summary>Whether ATS passes the trait to offspring under its current inheritance settings.</summary>
    public bool Inheritable { get; }

    /// <summary>Whether ATS gives the trait to animals of the kind the table is opened for, under the settings ATS has
    /// as the table opens.</summary>
    public bool Applicable { get; }
    public IReadOnlyDictionary<StatDef, (float Value, string Text)> Stats => stats;
    public IReadOnlyDictionary<PawnCapacityDef, (float Value, string Text)> Caps => caps;

    private readonly Dictionary<StatDef, (float Value, string Text)> stats = [];
    private readonly Dictionary<PawnCapacityDef, (float Value, string Text)> caps = [];

    public TraitTableRow(HediffDef def, ThingDef animal)
    {
        Def = def;
        IsBad = def.isBad;
        Inheritable = AtsApi.IsInheritable(def);
        Applicable = AtsApi.IsTraitApplicableToKind(def, animal);

        // Every stage, not just the first: a multi-stage trait (ATS Extended, other AnimalTrait_* mods) shows all of
        // its modifiers.
        if (def.stages == null)
        {
            return;
        }

        foreach (var stage in def.stages)
        {
            if (stage == null)
            {
                continue;
            }

            if (stage.statOffsets != null)
            {
                foreach (var offset in stage.statOffsets)
                {
                    stats[offset.stat] = (offset.value, offset.ValueToStringAsOffset);
                }
            }

            if (stage.statFactors != null)
            {
                foreach (var factor in stage.statFactors)
                {
                    // The delta (factor − 1), so sorting by magnitude works across offset and factor traits; shown as a
                    // signed percent.
                    stats[factor.stat] = (factor.value - 1f, TraitDisplay.FormatStatFactor(factor.value));
                }
            }

            if (stage.capMods != null)
            {
                foreach (var mod in stage.capMods)
                {
                    caps[mod.capacity] = (mod.offset, mod.offset.ToStringByStyle(ToStringStyle.PercentZero, ToStringNumberSense.Offset));
                }
            }
        }
    }
}
