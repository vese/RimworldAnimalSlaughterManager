using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The mod's own contribution to the special-rules lists: the rules that test a condition of the priority lists
/// (ConditionSpecialRule). Their add entries are the priority lists' own — every registered IRuleOptionsSource —
/// and their rows are one drawing for every condition: the condition's label, the button replacing it and the
/// rule's scope.
/// </summary>
public sealed class ConditionSpecialRulesSource : ISpecialRulesSource
{
    // The scope controls at the right end of a row, each a button wide with a gap after it: age and sex — and the
    // keep count before them in the protection list.
    private const float KeepWidth = UIConstants.ButtonMinWidth + UIConstants.GapX;
    private const float ScopeWidth = (UIConstants.ButtonMinWidth + UIConstants.GapX) * 2;

    // The replace button at the right end of the condition, with the notice icon to its left when there is one.
    private const float ReplaceWidth = UIConstants.IconSize;
    private const float NoticeWidth = UIConstants.IconSize + UIConstants.GapX;

    // The conditions chosen through the replace button wait here for the rule's next row.
    private readonly ConditionReplacements replacements = new();

    public bool Available => true;

    // Never asked for: a notice is shown for a source that is not available.
    public TaggedString MissingModNotice => default;

    // The column titles over the rows' controls, laid out as the rows lay them out.
    public float DrawHeader(SpecialListKind list, float x, float y, float width)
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
        var left = x + UIConstants.IconSize;
        var controlsWidth = ScopeControlsWidth(list == SpecialListKind.Protect);
        var conditionWidth = x + width - ReorderableList.RowButtonsWidth - controlsWidth - left;
        Widgets.Label(new Rect(left, y, conditionWidth, labelHeight), ASMKeys.Condition.Translate());
        left += conditionWidth;

        if (list == SpecialListKind.Protect)
        {
            Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.Keep.Translate());
            left += KeepWidth;
        }

        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.AgeScope.Translate());
        left += UIConstants.ButtonMinWidth + UIConstants.GapX;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.GenderScope.Translate());

        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        Text.Font = font;
        GUI.color = color;

        return labelHeight;
    }

    // The conditions of the priority lists' add menu, then the composite one: it is made in its editor, and the rule
    // joins the list with the composite's first condition.
    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add)
    {
        AddConditionOptions(options, animalDef, condition => add([CreateRule(list, condition)]));
        options.Add(new FloatMenuOption(ASMKeys.CompositeAdd.Translate(), () => OpenCompositeEditor(animalDef, composite => add([CreateRule(list, composite)]))));
    }

    public bool DrawRowContent(Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        if (rule is not ConditionSpecialRule conditionRule)
        {
            return false;
        }

        // Applied as late as the row's next drawing: the choice arrives one condition at a time, and how many there
        // are is known only when they stop coming.
        if (replacements.Take(conditionRule) is { } replaced)
        {
            replace(replaced);
        }

        DrawRow(content, conditionRule, animalDef);

        return true;
    }

    private static float ScopeControlsWidth(bool protect) => (protect ? KeepWidth : 0f) + ScopeWidth;

    private static ConditionSpecialRule CreateRule(SpecialListKind list, BasePriorityRule condition) => list == SpecialListKind.Protect
        ? new ConditionProtectRule { condition = condition }
        : new ConditionCullRule { condition = condition };

    // A new composite in its editor; onBuilt receives it once it holds a condition.
    private static void OpenCompositeEditor(ThingDef animalDef, Action<CompositePriorityRule> onBuilt) =>
        Find.WindowStack.Add(new Dialog_CompositeCondition(new CompositePriorityRule(), animalDef, onBuilt));

    // The priority lists' add entries; each brings one condition, through addCondition.
    internal static void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<BasePriorityRule> addCondition)
    {
        // The bucket flags open a source's widest menu: a special rule's scope is its own, not a bucket's.
        foreach (var source in ServiceRegistry.GetServices<IRuleOptionsSource>())
        {
            source.AddRuleOptions(options, male: false, adult: true, animalDef, addCondition);
        }
    }

    private void DrawRow(Rect content, ConditionSpecialRule rule, ThingDef animalDef)
    {
        var anchor = Text.Anchor;
        var top = content.y + (content.height - UIConstants.ButtonHeight) / 2f;
        var left = content.x;
        var controlsWidth = ScopeControlsWidth(rule is ConditionProtectRule);

        left += DrawCondition(new Rect(left, top, content.xMax - controlsWidth - left, UIConstants.ButtonHeight), rule, animalDef);

        Text.Anchor = TextAnchor.UpperLeft;

        if (rule is ConditionProtectRule protect)
        {
            DrawKeepCount(new Rect(left, top, UIConstants.ButtonMinWidth, UIConstants.ButtonHeight), protect);
            left += KeepWidth;
        }

        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.ageScope, val => val.Translate(), rule.SetAgeScope) + UIConstants.GapX;
        Dropdown.Draw(left, top, UIConstants.ButtonMinWidth, rule.genderScope.Translate(), GenderScopeOptions(animalDef, rule.SetGenderScope));

        Text.Anchor = anchor;
    }

    // The sex options of a rule's scope: for a kind without sexes the two sexed ones are gray — such a rule matches
    // none of its animals — yet stay selectable, as a preset brings them too.
    private static List<FloatMenuOption> GenderScopeOptions(ThingDef animalDef, Action<GenderScope> set)
    {
        bool sexless = KindSex.IsSexless(animalDef);
        var options = new List<FloatMenuOption>();

        foreach (var scope in Enum.GetValues(typeof(GenderScope)).Cast<GenderScope>())
        {
            var label = scope.Translate();
            bool gray = sexless && scope != GenderScope.Any;
            options.Add(gray
                ? new GrayFloatMenuOption(label, () => set(scope), null, Color.white, Color.gray)
                : new FloatMenuOption(label, () => set(scope)));
        }

        return options;
    }

    // The condition as a label button — a click switches a condition's variant and opens a composite's editor —
    // the notice icon when the rule cannot work for the kind, and the button replacing the condition. Returns
    // the width drawn.
    private float DrawCondition(Rect rect, ConditionSpecialRule rule, ThingDef animalDef)
    {
        var notice = rule.GetKindWarning(animalDef);
        var right = rect.xMax - ReplaceWidth;

        if (notice != null)
        {
            right -= NoticeWidth;
        }

        var iconTop = rect.y + (rect.height - UIConstants.IconSize) / 2f;
        var button = new Rect(rect.x, rect.y, right - rect.x, rect.height);
        var condition = rule.condition;
        var composite = condition as CompositePriorityRule;

        Widgets.DrawHighlightIfMouseover(button);

        if (Widgets.ButtonInvisible(button) && condition is { HasNullDef: false })
        {
            // A composite is too long for a row to show whole: its row shows the mode and the count, and opens the editor.
            if (composite != null)
            {
                Find.WindowStack.Add(new Dialog_CompositeCondition(composite, animalDef));
            }
            else
            {
                condition.ChangeVariant();
            }
        }

        var color = GUI.color;
        var wrap = Text.WordWrap;
        GUI.color = Color.white;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(button.x + ReorderableList.RowPaddingX, button.y, button.width - ReorderableList.RowPaddingX, button.height), composite?.ShortLabel ?? rule.Label);
        Text.WordWrap = wrap;
        Text.Anchor = TextAnchor.UpperLeft;

        TooltipHandler.TipRegion(button, composite != null ? ASMKeys.CompositeEditTip.Translate(composite.Label) : ASMKeys.CondToggleTip.Translate());

        if (notice != null)
        {
            var noticeRect = new Rect(button.xMax + UIConstants.GapX, iconTop, UIConstants.IconSize, UIConstants.IconSize);
            GUI.DrawTexture(noticeRect, UIIcons.Warning);
            TooltipHandler.TipRegion(noticeRect, notice);
        }

        var replaceRect = new Rect(rect.xMax - ReplaceWidth, iconTop, UIConstants.IconSize, UIConstants.IconSize);
        TooltipHandler.TipRegion(replaceRect, ASMKeys.ReplaceCondition.Translate());

        if (Widgets.ButtonImage(replaceRect, TexButton.Rename))
        {
            OpenReplaceMenu(rule, animalDef);
        }

        GUI.color = color;

        return rect.width;
    }

    // The keep count field: a non-negative whole number.
    private static void DrawKeepCount(Rect rect, ConditionProtectRule rule)
    {
        TooltipHandler.TipRegion(rect, ASMKeys.KeepCountTip.Translate());

        var text = Widgets.TextField(rect, rule.keepCount.ToString());

        if (int.TryParse(text, out int count) && count >= 0 && count != rule.keepCount)
        {
            rule.SetKeepCount(count);
        }
    }

    // The same entries as the add menu; the chosen conditions take the rule's place on its next row — a composite
    // once its editor has given it a condition.
    private void OpenReplaceMenu(ConditionSpecialRule rule, ThingDef animalDef)
    {
        var options = new List<FloatMenuOption>();
        AddConditionOptions(options, animalDef, condition => replacements.Queue(rule, condition));
        options.Add(new FloatMenuOption(ASMKeys.CompositeAdd.Translate(), () => OpenCompositeEditor(animalDef, composite => replacements.Queue(rule, composite))));

        if (options.Count > 0)
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
