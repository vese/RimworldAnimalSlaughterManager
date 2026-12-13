using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// What an integration brings to the special-rules lists of the kind (protection and force-cull): the entries creating
/// its rules in the lists' add menus, the column titles over its rows and the rows' content. The lists themselves —
/// the frame, the reorder/copy/remove buttons, the presets — and the rules by condition
/// (ConditionSpecialRulesSource) are the mod's. Registered unconditionally, so a missing mod still explains itself
/// through the notice.
/// </summary>
public interface ISpecialRulesSource
{
    /// <summary>False when there is nothing to add (the mod is missing or has no content): the tab shows
    /// <see cref="MissingModNotice"/> below the lists.</summary>
    bool Available { get; }

    /// <summary>The notice shown below the lists when <see cref="Available"/> is false.</summary>
    TaggedString MissingModNotice { get; }

    /// <summary>The column titles above the rows of the list, laid out over the rows' width — x and width as the rows
    /// get them, without the scrollbar's strip — for the kind whose settings are open, as the rows are laid out for
    /// it; returns the height consumed, 0 when the list is not this source's.</summary>
    float DrawHeader(SpecialListKind list, ThingDef animalDef, float x, float y, float width);

    /// <summary>The add-menu entries of the list: each creates its rules through add. animalDef is the kind whose
    /// settings are open.</summary>
    void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add);

    /// <summary>The rule's controls inside its row, between the grip and the copy/remove buttons, for the kind whose
    /// settings are open; false when the rule is not this source's. replace swaps the rule in its list for the given
    /// ones: the edited rule, or several split from it.</summary>
    bool DrawRowContent(Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace);
}
