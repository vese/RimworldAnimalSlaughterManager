using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The Animal Genetics presence in the special-rules lists beyond its conditions (GeneticTraitCondition — the mod's source,
/// ConditionSpecialRulesSource, adds and draws their rules as it does every condition): the notice for when the mod is
/// not running.
/// </summary>
public sealed class GeneticTraitSpecialRulesSource : ISpecialRulesSource
{
    public bool Available => AgApi.IsActive;

    public TaggedString MissingModNotice => ASMKeys.AGNotDetected.Translate();

    public float DrawHeader(SpecialListKind list, ThingDef animalDef, float x, float y, float width) => 0f;

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add)
    {
    }

    public bool DrawRowContent(Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace) => false;
}
