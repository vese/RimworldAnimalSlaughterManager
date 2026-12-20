using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// A special rule whose test is a condition (SpecialListCondition — a rule of the special lists' own), narrowed to an
/// age group and a sex. The conditions come from the registered condition sources (IConditionOptionsSource).
/// </summary>
public abstract class ConditionSpecialRule : ISpecialRule, IExposable
{
    public SpecialListCondition? condition;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

    /// <summary>
    /// A new rule of the list for the condition — protection or force-cull — with the widest age group and sex the
    /// condition takes (FitScope). The kind is not needed: a new rule starts with Any, the widest scope of all.
    /// </summary>
    public static ConditionSpecialRule For(SpecialListKind list, SpecialListCondition condition)
    {
        ConditionSpecialRule rule = list == SpecialListKind.Protect
            ? new ConditionProtectRule { condition = condition }
            : new ConditionCullRule { condition = condition };
        rule.FitScope();
        return rule;
    }

    /// <summary>
    /// True when the condition did not read — a save of another build names a class this one does not know — or a def
    /// it names failed to resolve; the rule is dropped then.
    /// </summary>
    public bool HasNullDef => condition is null || condition.HasNullDef;

    /// <summary>The condition's label.</summary>
    public string Label => condition?.Label ?? ConditionConstants.MissingLabel;

    /// <summary>The color the row draws the label in — the condition's own (SpecialListCondition.LabelColor); white
    /// without a condition.</summary>
    public Color LabelColor => condition?.LabelColor ?? Color.white;

    /// <summary>The width of the condition's own field in the rule's row — the condition's answer
    /// (SpecialListCondition.GetRowFieldWidth); zero without a condition.</summary>
    public float GetRowFieldWidth() => condition?.GetRowFieldWidth() ?? 0f;

    /// <summary>Draws the condition's own field in the rectangle the row gives it
    /// (SpecialListCondition.DrawRowField).</summary>
    public void DrawRowField(Rect rect) => condition?.DrawRowField(rect);

    public bool Matches(Pawn? pawn) =>
        pawn != null
        && condition is { HasNullDef: false }
        && ageScope.Matches(pawn)
        && genderScope.Matches(pawn)
        && condition.Matches(pawn);

    /// <summary>
    /// The notice for the rule's row about the kind; null when there is nothing to notice — the condition's own notice
    /// (SpecialListCondition.GetKindWarning): the condition cannot work for the kind's animals as they can be in this
    /// game, or every animal of the kind meets it; the texts differ.
    /// A scope the kind's animals cannot be in is no notice: the rule takes one they can (FitScope).
    /// </summary>
    public string? GetKindWarning(ThingDef animalDef) => condition?.GetKindWarning(animalDef);

    /// <summary>Whether the rule can work for the kind at all — the condition's own answer (SpecialListCondition.WorksForKind).</summary>
    public bool WorksForKind(ThingDef? animalDef) => condition?.WorksForKind(animalDef) ?? true;

    /// <summary>
    /// The tooltip of the rule's age and sex buttons when the condition leaves them a single variant; null when the
    /// condition says nothing about it (SpecialListCondition.ScopeTip).
    /// </summary>
    public string? ScopeTip => condition?.ScopeTip;

    /// <summary>
    /// The age groups the rule can take — those its condition allows (SpecialListCondition.AgeScopes); the row's age
    /// menu offers these alone. A condition that takes none is as one that takes every: all the groups there are,
    /// the widest first.
    /// </summary>
    public IReadOnlyList<AgeScope> AgeScopes => condition?.AgeScopes is { Count: > 0 } ages ? ages : ConditionConstants.AnyAgeScope;

    /// <summary>The sexes the rule can take — see AgeScopes.</summary>
    public IReadOnlyList<GenderScope> GenderScopes => condition?.GenderScopes is { Count: > 0 } sexes ? sexes : ConditionConstants.AnyGenderScope;

    /// <summary>
    /// The sexes the rule can take for animals of the kind: GenderScopes and, for a kind without sexes — its animals
    /// are Gender.None — Any alone when the condition takes it. A condition that takes no Any (the pregnancy) keeps
    /// its own list: it cannot work for the kind at all, and its notice says so. The kind's rows have no sex button
    /// (ConditionSpecialRulesSource.HasSexControl); the list is what FitScope fits a rule to.
    /// </summary>
    public IReadOnlyList<GenderScope> GenderScopesFor(ThingDef? kind) =>
        KindSexHelper.IsSexless(kind) && GenderScopes.Contains(GenderScope.Any) ? [GenderScope.Any] : GenderScopes;

    /// <summary>
    /// Replaces the age group and the sex the condition does not take — for animals of the kind, when the kind is
    /// known — with the widest it does: the first of its lists. A new rule gets its scope so, as does a rule that
    /// got one from elsewhere: a replaced condition, a save, a preset. Returns whether anything changed.
    /// </summary>
    public bool FitScope(ThingDef? kind = null)
    {
        var changed = false;
        if (!AgeScopes.Contains(ageScope))
        {
            ageScope = AgeScopes[0];
            changed = true;
        }
        var sexes = GenderScopesFor(kind);
        if (!sexes.Contains(genderScope))
        {
            genderScope = sexes[0];
            changed = true;
        }
        return changed;
    }

    /// <summary>
    /// The rules that take this one's place with the given conditions: a copy of this rule for each condition, with
    /// the age group and the sex this rule has where the condition takes them for animals of the kind (FitScope).
    /// This rule itself stays as it is.
    /// </summary>
    public IEnumerable<ConditionSpecialRule> WithConditions(IReadOnlyList<SpecialListCondition> conditions, ThingDef? kind = null)
    {
        foreach (var condition in conditions)
        {
            var copy = (ConditionSpecialRule)Copy();
            copy.condition = condition;
            copy.FitScope(kind);
            yield return copy;
        }
    }

    public abstract ISpecialRule Copy();
    public abstract BaseSpecialRulePreset ToPreset();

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

    public virtual void ExposeData()
    {
        // A condition of a class this build does not know — a save of another build — does not read: the rule is left
        // without its condition and is dropped with the rest of the unread (SpecialRulesSet).
        Scribe_Deep.Look(ref condition, "condition");
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }
}
