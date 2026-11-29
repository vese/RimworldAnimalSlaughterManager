using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Value-typed dropdown data: the rule fills it in, the widget draws it.</summary>
public sealed class DropdownController<T> : IDropdownController where T : notnull
{
    public float Width { get; set; } = UIConstants.ButtonMinWidth;
    public T Current { get; set; } = default!;
    public IEnumerable<T> Values { get; set; } = [];
    public Func<T, TaggedString> LabelOf { get; set; } = _ => string.Empty;
    public Action<T> SetValue { get; set; } = _ => { };

    public void Draw(float x, float y) =>
        Dropdown.Draw(x, y, Width, LabelOf(Current), Dropdown.Options(Values, LabelOf, SetValue));
}
