using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The ATS contribution to the special-rules lists: the add entry picking the traits to protect or to force-cull,
/// the column titles over the trait rules and the trait rules' rows.
/// </summary>
public sealed class TraitSpecialRulesSource : ISpecialRulesSource
{
    // The controls after the trait button in a row: keep count, age, gender — or age and gender alone.
    private const float ProtectControlsWidth = (UIConstants.ButtonMinWidth + UIConstants.GapX) * 3;
    private const float CullControlsWidth = (UIConstants.ButtonMinWidth + UIConstants.GapX) * 2;

    public bool Available => AtsApi.HasAvailableTraits;

    public TaggedString MissingModNotice => ASMKeys.ATSNotDetected.Translate();

    // The controls are a button high, with the list's padding above and below.
    public float RowHeight => UIConstants.ButtonHeight + UIConstants.TextPaddingY * 2f;

    public float DrawHeader(SpecialListKind list, float x, float y, float width) => list == SpecialListKind.Protect
        ? DrawProtectHeader(x, y, width)
        : DrawCullHeader(x, y, width);

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, Action<IEnumerable<ISpecialRule>> add) =>
        options.Add(new FloatMenuOption(ASMKeys.AddTrait.Translate(),
            () => Find.WindowStack.Add(new Dialog_TraitPicker(picked => add(picked.Select(trait => CreateRule(list, trait)))))));

    public bool DrawRowContent(Rect content, ISpecialRule rule, Action<IEnumerable<ISpecialRule>> replace) => rule switch
    {
        TraitProtectRule protect => DrawProtectRow(content, protect, replace),
        TraitCullRule cull => DrawCullRow(content, cull, replace),
        _ => false,
    };

    private static ISpecialRule CreateRule(SpecialListKind list, HediffDef trait) => list == SpecialListKind.Protect
        ? new TraitProtectRule(trait)
        : new TraitCullRule(trait);

    // The picked traits take the rule's place: one edits the rule, several split it into a copy per trait. A rule
    // that carries no trait is removed instead, and a new trait rule put in for each picked trait.
    private static void ReplaceWithTraits(SpecialListKind list, ISpecialRule rule, List<HediffDef> picked, Action<IEnumerable<ISpecialRule>> replace)
    {
        if (picked is null || picked.Count == 0)
        {
            return;
        }

        if (rule is not ITraitRule traitRule)
        {
            replace(picked.Select(trait => CreateRule(list, trait)));
            return;
        }

        if (picked.Count == 1)
        {
            traitRule.SetTrait(picked[0]);
            replace([rule]);
            return;
        }

        replace(picked.Select(trait =>
        {
            var copy = (ITraitRule)rule.Copy();
            copy.SetTrait(trait);
            return copy;
        }));
    }

    private static float DrawProtectHeader(float x, float y, float width)
    {
        var wrap = Text.WordWrap;
        var anchor = Text.Anchor;
        var font = Text.Font;
        var color = GUI.color;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.Font = GameFont.Small;
        GUI.color = Color.white;
        var labelHeight = Text.LineHeight;
        var gripOffset = UIConstants.IconSize;
        var rightSideWidth = UIConstants.ButtonMinWidth + UIConstants.GapX + // keep
            UIConstants.ButtonMinWidth + UIConstants.GapX + // age
            UIConstants.ButtonMinWidth + UIConstants.GapX + // gender
            UIConstants.IconSize + UIConstants.GapX + // copy
            UIConstants.IconSize; // remove
        var traitColumnWidth = width - gripOffset - rightSideWidth;
        var left = x + gripOffset;
        Widgets.Label(new Rect(left, y, traitColumnWidth, labelHeight), ASMKeys.Trait.Translate());
        left += traitColumnWidth;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.Keep.Translate());
        left += UIConstants.ButtonMinWidth + UIConstants.GapX;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.AgeScope.Translate());
        left += UIConstants.ButtonMinWidth + UIConstants.GapX;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.GenderScope.Translate());
        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        Text.Font = font;
        GUI.color = color;
        return labelHeight;
    }

    private static float DrawCullHeader(float x, float y, float width)
    {
        var wrap = Text.WordWrap;
        var anchor = Text.Anchor;
        var font = Text.Font;
        var color = GUI.color;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.Font = GameFont.Small;
        GUI.color = Color.white;
        var labelHeight = Text.LineHeight;
        var gripOffset = UIConstants.IconSize;
        var rightSideWidth = UIConstants.ButtonMinWidth + UIConstants.GapX + // age
            UIConstants.ButtonMinWidth + UIConstants.GapX + // gender
            UIConstants.IconSize + UIConstants.GapX + // copy
            UIConstants.IconSize; // remove
        var traitColumnWidth = width - gripOffset - rightSideWidth;
        var left = x + gripOffset;
        Widgets.Label(new Rect(left, y, traitColumnWidth, labelHeight), ASMKeys.Trait.Translate());
        left += traitColumnWidth;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.AgeScope.Translate());
        left += UIConstants.ButtonMinWidth + UIConstants.GapX;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.GenderScope.Translate());
        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        Text.Font = font;
        GUI.color = color;
        return labelHeight;
    }

    private static bool DrawProtectRow(Rect content, TraitProtectRule rule, Action<IEnumerable<ISpecialRule>> replace)
    {
        // TODO: filter nulls in settings
        if (rule.trait is null)
        {
            return true;
        }

        var anchor = Text.Anchor;
        var buttonHeight = UIConstants.ButtonHeight;
        var top = content.y + (content.height - buttonHeight) / 2f;
        var left = content.x;

        left += TraitRuleListButton.Draw(new Rect(left, top, content.xMax - ProtectControlsWidth - left, buttonHeight), rule.trait, rule.Label,
            () => Find.WindowStack.Add(new Dialog_TraitPicker(picked => ReplaceWithTraits(SpecialListKind.Protect, rule, picked, replace))));

        Text.Anchor = TextAnchor.MiddleCenter;
        var keepCountValue = Widgets.TextField(new Rect(left, top, UIConstants.ButtonMinWidth, buttonHeight), rule.keepCount.ToString());

        if (int.TryParse(keepCountValue, out int n) && n >= 0 && n != rule.keepCount)
        {
            rule.SetKeepCount(n);
        }

        Text.Anchor = TextAnchor.UpperLeft;
        left += UIConstants.ButtonMinWidth + UIConstants.GapX;
        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.ageScope, val => val.Translate(), val => rule.SetAgeScope(val)) + UIConstants.GapX;
        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.genderScope, val => val.Translate(), val => rule.SetGenderScope(val)) + UIConstants.GapX;
        Text.Anchor = anchor;
        return true;
    }

    private static bool DrawCullRow(Rect content, TraitCullRule rule, Action<IEnumerable<ISpecialRule>> replace)
    {
        // TODO: filter nulls in settings
        if (rule.trait is null)
        {
            return true;
        }

        var anchor = Text.Anchor;
        var buttonHeight = UIConstants.ButtonHeight;
        var top = content.y + (content.height - buttonHeight) / 2f;
        var left = content.x;

        left += TraitRuleListButton.Draw(new Rect(left, top, content.xMax - CullControlsWidth - left, buttonHeight), rule.trait, rule.Label,
            () => Find.WindowStack.Add(new Dialog_TraitPicker(picked => ReplaceWithTraits(SpecialListKind.ForceCull, rule, picked, replace))));

        Text.Anchor = TextAnchor.UpperLeft;
        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.ageScope, val => val.Translate(), val => rule.SetAgeScope(val)) + UIConstants.GapX;
        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.genderScope, val => val.Translate(), val => rule.SetGenderScope(val)) + UIConstants.GapX;
        Text.Anchor = anchor;
        return true;
    }
}
