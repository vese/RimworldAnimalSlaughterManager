using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Generic dropdown widget: a button showing the current label; a click opens the
/// ready-made options in a float menu. Owns the rendering (button, FloatMenu).</summary>
public static class Dropdown
{
    /// <summary>
    /// Draws the button; returns the horizontal space it occupies. A disabled button shows its label and does not
    /// press; disabledTip, when there is one, is shown over the disabled button.
    /// </summary>
    public static float Draw(float x, float y, float width, TaggedString label, List<FloatMenuOption> options, bool enabled = true, string? disabledTip = null)
    {
        var anchor = Text.Anchor;
        var wasEnabled = GUI.enabled;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.enabled = wasEnabled && enabled;
        var height = UIConstants.ButtonHeight;
        var rect = new Rect(x, y, width, height);
        // The button is drawn disabled, not skipped: a guard before the call leaves the row without it.
        if (Widgets.ButtonText(rect, label))
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
        if (disabledTip != null)
        {
            TooltipHandler.TipRegion(rect, disabledTip);
        }
        GUI.enabled = wasEnabled;
        Text.Anchor = anchor;
        return width;
    }

    /// <summary>Menu options for values: labelOf renders each value, setValue applies the choice.</summary>
    public static List<FloatMenuOption> Options<T>(IEnumerable<T> values, Func<T, TaggedString> labelOf, Action<T> setValue)
    {
        return [.. values.Select(value => new FloatMenuOption(labelOf(value), () => setValue(value)))];
    }

    /// <summary>Dropdown over all the values of an enum: labelOf renders each value, setValue applies it.</summary>
    public static float DrawEnum<T>(float x, float y, float width, T current, Func<T, TaggedString> labelOf, Action<T> setValue) where T : struct, Enum
    {
        return DrawEnum(x, y, width, current, Enum.GetValues(typeof(T)).Cast<T>().ToArray(), labelOf, setValue);
    }

    /// <summary>
    /// Dropdown over the given values of an enum: labelOf renders each value, setValue applies the choice. The button
    /// shows the current value, never another one: with a single value that is the current one there is no choice —
    /// the button shows it, disabled, with disabledTip over it; the current value off the list stays shown, and a
    /// click takes one of the list.
    /// </summary>
    public static float DrawEnum<T>(float x, float y, float width, T current, IReadOnlyList<T> values, Func<T, TaggedString> labelOf, Action<T> setValue, string? disabledTip = null) where T : struct, Enum
    {
        if (values.Count == 0 || (values.Count == 1 && EqualityComparer<T>.Default.Equals(current, values[0])))
        {
            return Draw(x, y, width, labelOf(current), [], enabled: false, disabledTip);
        }
        return Draw(x, y, width, labelOf(current), Options(values, labelOf, setValue));
    }
}
