using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The editor of a composite condition of a special rule: the tree of its groups, a row per node. A group's row
/// shows its mode and how many conditions it holds — a click switches the mode; the root's row is that button
/// alone, and the window's footer adds to the root, while any other group's row carries its own buttons for adding
/// a condition and a nested group. A condition's row is its label — a click switches the variant, as in the lists.
/// Every node but the root has a removal, off for the one that holds all the conditions there are. Edits apply at
/// once. The rule takes the composite through the action the dialog was opened with — once, as soon as there is a
/// condition to take — and is edited in place from then on; the rule that holds it is told of every edit, to fit
/// its age group and sex to what the composite takes now.
/// </summary>
public sealed class Dialog_CompositeCondition : Window
{
    private const float WindowWidth = 560f;
    private const float WindowHeight = 460f;

    // Each level of the tree steps in from its parent's.
    private const float Indent = 20f;

    private readonly CompositeCondition root;
    private readonly ThingDef animalDef;

    // Called once the composite holds a condition: a rule of the lists takes it. Null when the composite is a
    // rule's already.
    private readonly Action<CompositeCondition>? onBuilt;

    // Called after every edit, for the rule that holds the composite: the edit may change the age groups and the
    // sexes the composite takes. Null when the composite is not a rule's yet.
    private readonly Action? onEdited;
    private bool built;

    // The tree is drawn down from this cursor, inside the scroll view.
    private float cursorY;
    private Vector2 scroll;

    private static float RowHeight => UIConstants.ButtonHeight + UIConstants.GapY;

    private static float GroupButtonWidth => Text.CalcSize(ASMKeys.CompositeAddGroup.Translate()).x + UIConstants.ButtonPaddingX;

    public override Vector2 InitialSize => new(WindowWidth, WindowHeight);

    public Dialog_CompositeCondition(CompositeCondition condition, ThingDef animalDef, Action<CompositeCondition>? onBuilt = null, Action? onEdited = null)
    {
        root = condition;
        this.animalDef = animalDef;
        this.onBuilt = onBuilt;
        this.onEdited = onEdited;
        doCloseX = true;
        draggable = true;
    }

    // A group added to and never filled leaves with the dialog.
    public override void PostClose()
    {
        base.PostClose();
        root.Simplify();
        Edited();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0f, 0f, inRect.width, Text.LineHeight), ASMKeys.CompositeTitle.Translate());
        var top = Text.LineHeight + UIConstants.GapY * 2f;
        Text.Font = GameFont.Small;

        // Below the tree: a gap, then the footer — its buttons and the line of the hint under them.
        var footerHeight = UIConstants.ButtonHeight + UIConstants.GapY + Text.LineHeight;
        var treeRect = new Rect(inRect.x, top, inRect.width, inRect.height - top - footerHeight - UIConstants.GapY);
        var treeWidth = treeRect.width - UIConstants.ScrollbarWidth;

        cursorY = 0f;
        Widgets.BeginScrollView(treeRect, ref scroll, new Rect(0f, 0f, treeWidth, RowsOf(root) * RowHeight));
        DrawNode(root, null, 0, treeWidth);
        Widgets.EndScrollView();

        DrawFooter(new Rect(inRect.x, treeRect.yMax + UIConstants.GapY, inRect.width, footerHeight));
    }

    // The rows of the tree: one per node.
    private static int RowsOf(SpecialListCondition node) => node is CompositeCondition group ? 1 + group.conditions.Sum(RowsOf) : 1;

    // The conditions a node stands for: one, or as many as a group holds.
    private static int LeavesOf(SpecialListCondition node) => node is CompositeCondition group ? group.LeafCount : 1;

    private void DrawNode(SpecialListCondition node, CompositeCondition? parent, int depth, float width)
    {
        var row = new Rect(depth * Indent, cursorY, width - depth * Indent, UIConstants.ButtonHeight);
        cursorY += RowHeight;

        if (node is not CompositeCondition group)
        {
            DrawCondition(node, parent!, row);
            return;
        }

        DrawGroup(group, parent, row);

        // A copy: the removal of a row below edits the list its rows are drawn from.
        foreach (var child in group.conditions.ToArray())
        {
            DrawNode(child, group, depth + 1, width);
        }
    }

    private void DrawGroup(CompositeCondition group, CompositeCondition? parent, Rect row)
    {
        var right = row.xMax;

        if (parent != null)
        {
            // What follows the mode button: the two buttons adding to the group, then the removal.
            right -= UIConstants.ButtonMinWidth + UIConstants.GapX + GroupButtonWidth + UIConstants.GapX + UIConstants.IconSize;
        }

        var modeRect = new Rect(row.x, row.y, right - row.x, row.height);
        TooltipHandler.TipRegion(modeRect, ASMKeys.CompositeModeTip.Translate());

        if (Widgets.ButtonText(modeRect, group.ShortLabel))
        {
            SwitchMode(group);
        }

        if (parent == null)
        {
            return;
        }

        var addCondition = new Rect(modeRect.xMax + UIConstants.GapX, row.y, UIConstants.ButtonMinWidth, row.height);
        var addGroup = new Rect(addCondition.xMax + UIConstants.GapX, row.y, GroupButtonWidth, row.height);
        var iconTop = row.y + (row.height - UIConstants.IconSize) / 2f;
        var removal = new Rect(row.xMax - UIConstants.IconSize, iconTop, UIConstants.IconSize, UIConstants.IconSize);

        if (Widgets.ButtonText(addCondition, ASMKeys.AddCondition.Translate()))
        {
            OpenConditionMenu(group);
        }

        if (Widgets.ButtonText(addGroup, ASMKeys.CompositeAddGroup.Translate()))
        {
            AddGroup(group);
        }

        var holdsAll = LeavesOf(group) == LeavesOf(root);
        TooltipHandler.TipRegion(removal, (holdsAll ? ASMKeys.CompositeLastTip : ASMKeys.CompositeRemoveTip).Translate());
        GUI.enabled = !holdsAll;
        var click = Widgets.ButtonImage(removal, TexButton.CloseXSmall);
        GUI.enabled = true;

        if (click)
        {
            parent.conditions.Remove(group);
            Removed();
        }
    }

    // A condition's row: its label — a click switches the variant — the notice when the kind never has it, and the
    // removal, off while the condition is all the composite holds.
    private void DrawCondition(SpecialListCondition condition, CompositeCondition parent, Rect row)
    {
        var iconTop = row.y + (row.height - UIConstants.IconSize) / 2f;
        var removal = new Rect(row.xMax - UIConstants.IconSize, iconTop, UIConstants.IconSize, UIConstants.IconSize);
        var right = removal.x - UIConstants.GapX;
        var notice = condition.GetKindWarning(animalDef);

        if (notice != null)
        {
            right -= UIConstants.IconSize + UIConstants.GapX;
        }

        var label = new Rect(row.x, row.y, right - row.x, row.height);
        TooltipHandler.TipRegion(label, ASMKeys.CondToggleTip.Translate());

        if (Widgets.ButtonText(label, condition.Label))
        {
            SwitchVariant(condition);
        }

        if (notice != null)
        {
            var noticeRect = new Rect(label.xMax + UIConstants.GapX, iconTop, UIConstants.IconSize, UIConstants.IconSize);
            GUI.DrawTexture(noticeRect, UIIcons.Warning);
            TooltipHandler.TipRegion(noticeRect, notice);
        }

        var holdsAll = LeavesOf(root) == 1;
        TooltipHandler.TipRegion(removal, (holdsAll ? ASMKeys.CompositeLastTip : ASMKeys.CompositeRemoveTip).Translate());
        GUI.enabled = !holdsAll;
        var click = Widgets.ButtonImage(removal, TexButton.CloseXSmall);
        GUI.enabled = true;

        if (click)
        {
            parent.conditions.Remove(condition);
            Removed();
        }
    }

    // The root's own buttons — what its row has no room for — and, while there is no condition yet, the word that
    // the rule joins the list with the first one.
    private void DrawFooter(Rect rect)
    {
        var addCondition = new Rect(rect.x, rect.y, UIConstants.ButtonMinWidth, UIConstants.ButtonHeight);
        var addGroup = new Rect(addCondition.xMax + UIConstants.GapX, rect.y, GroupButtonWidth, UIConstants.ButtonHeight);

        if (Widgets.ButtonText(addCondition, ASMKeys.AddCondition.Translate()))
        {
            OpenConditionMenu(root);
        }

        if (Widgets.ButtonText(addGroup, ASMKeys.CompositeAddGroup.Translate()))
        {
            AddGroup(root);
        }

        if (!root.HasConditions)
        {
            GUI.color = Color.red;
            Widgets.Label(new Rect(rect.x, addCondition.yMax + UIConstants.GapY, rect.width, Text.LineHeight), ASMKeys.CompositeEmpty.Translate());
            GUI.color = Color.white;
        }
    }

    // A group inside a group takes the other mode — the parent's mode there would mean the same as the parent alone —
    // and its conditions menu opens at once: a group is added to be filled.
    private void AddGroup(CompositeCondition parent)
    {
        var group = new CompositeCondition { mode = parent.mode == CompositeMode.All ? CompositeMode.Any : CompositeMode.All };
        parent.conditions.Add(group);
        Edited();
        OpenConditionMenu(group);
    }

    // The conditions' add entries; the chosen condition joins the group.
    private void OpenConditionMenu(CompositeCondition group)
    {
        var options = new List<FloatMenuOption>();
        ConditionSpecialRulesSource.AddConditionOptions(options, animalDef, condition => { group.conditions.Add(condition); ConditionAdded(); });

        if (options.Count > 0)
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }

    // Called once a condition joined any group of the tree.
    private void ConditionAdded()
    {
        Edited();

        if (!built)
        {
            built = true;
            onBuilt?.Invoke(root);
        }
    }

    // After a removal: what was left is tidied — a group emptied goes, one left with a single condition gives it.
    private void Removed()
    {
        root.Simplify();
        Edited();
    }

    // A click on a group's mode button and one on a condition's label: the edit may change the age groups and the
    // sexes the composite takes, so the rule that holds it is told of it.
    private void SwitchMode(CompositeCondition group)
    {
        group.SetMode(group.mode == CompositeMode.All ? CompositeMode.Any : CompositeMode.All);
        onEdited?.Invoke();
    }

    private void SwitchVariant(SpecialListCondition condition)
    {
        condition.ChangeVariant();
        onEdited?.Invoke();
    }

    // Every edit is a change of the settings, and the rule that holds the composite fits its scope to it.
    private void Edited()
    {
        SettingsChangeTracker.Raise();
        onEdited?.Invoke();
    }
}
