using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// One row of the choice of a load source in the question of a Load (PresetLoadChoice): the caption at the left,
/// the button of the options at the right — a click opens the game's float menu —, and the option chosen. The row
/// is the choice's state; the window only draws it. A menu item and the harness take the same step (Select). One
/// option is no choice: the button shows it and does not press.
/// </summary>
public sealed class PresetLoadRow
{
    private readonly List<TaggedString> labels;

    // The menu of the button, built at the first asking and kept while the row lives: the window asks for it at every frame
    // (Dialog_ConfirmPresetLoad.DrawRow), and the options of a row do not change — a bucket row of another kind is built anew
    // (PresetLoadChoice.RebuildBucket), not changed.
    private List<FloatMenuOption>? menuOptions;

    public PresetLoadRow(TaggedString caption, IReadOnlyList<TaggedString> labels, int selected = 0)
    {
        Caption = caption;
        this.labels = [.. labels];
        Selected = selected;
    }

    /// <summary>The caption at the left of the row: what is chosen here.</summary>
    public TaggedString Caption { get; }

    /// <summary>The options of the row, in the order of the menu.</summary>
    public IReadOnlyList<TaggedString> Labels => labels;

    /// <summary>The chosen option's place among the labels.</summary>
    public int Selected { get; private set; }

    /// <summary>Called after the choice changed: the one who built the rows rebuilds what depends on it.</summary>
    public Action? Changed { get; set; }

    /// <summary>The option the button shows.</summary>
    public TaggedString CurrentLabel => labels[Selected];

    /// <summary>Whether the button can be pressed: one option is no choice — the button shows it, disabled.</summary>
    public bool IsPressable => Labels.Count > 1;

    /// <summary>Chooses the option — what a menu item does. An index off the labels, or the option already chosen,
    /// changes nothing.</summary>
    public void Select(int index)
    {
        if (index < 0 || index >= labels.Count || index == Selected)
        {
            return;
        }

        Selected = index;
        Changed?.Invoke();
    }

    /// <summary>The menu of the button: the labels in their order, each choosing itself. Built once, at the first asking.</summary>
    public List<FloatMenuOption> MenuOptions => menuOptions ??=
        Dropdown.Options(Enumerable.Range(0, labels.Count).Select(index => (Row: this, Index: index)), LabelOf, Chooser);

    // The menu's delegates are static fields, not a lambda or a method group of the row: those would nest a type of
    // the compiler's in the class (AGENTS.md, «Типичные правки»). The option is the row with the label's place.
    private static readonly Func<(PresetLoadRow Row, int Index), TaggedString> LabelOf = GetLabel;
    private static readonly Action<(PresetLoadRow Row, int Index)> Chooser = ChooseOption;

    private static TaggedString GetLabel((PresetLoadRow Row, int Index) option) => option.Row.labels[option.Index];

    private static void ChooseOption((PresetLoadRow Row, int Index) option) => option.Row.Select(option.Index);
}
