using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The ATS presence in the special-rules lists beyond its conditions (TraitCondition, TraitGeneralCondition — the
/// mod's source, ConditionSpecialRulesSource, adds and draws their rules as it does every condition): the notice for
/// when ATS gives no traits.
/// </summary>
public sealed class TraitSpecialRulesSource : ISpecialRulesSource
{
    public bool Available => AtsApi.HasAvailableTraits;

    public TaggedString MissingModNotice => ASMKeys.ATSNotDetected.Translate();

    public float DrawHeader(SpecialListKind list, ThingDef animalDef, float x, float y, float width) => 0f;

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add)
    {
    }

    public bool DrawRowContent(Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace) => false;
}
