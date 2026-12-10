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
    /// press.
    /// </summary>
    public static float Draw(float x, float y, float width, TaggedString label, List<FloatMenuOption> options, bool enabled = true)
    {
        var anchor = Text.Anchor;
        var wasEnabled = GUI.enabled;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.enabled = wasEnabled && enabled;

        var height = UIConstants.ButtonHeight;
        // The button is drawn disabled, not skipped: a guard before the call leaves the row without it.
        if (Widgets.ButtonText(new Rect(x, y, width, height), label))
        {
            Find.WindowStack.Add(new FloatMenu(options));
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
    /// Dropdown over the given values of an enum: labelOf renders each value, setValue applies the choice. One value
    /// is no choice: the button shows it, disabled.
    /// </summary>
    public static float DrawEnum<T>(float x, float y, float width, T current, IReadOnlyList<T> values, Func<T, TaggedString> labelOf, Action<T> setValue) where T : struct, Enum
    {
        if (values.Count <= 1)
        {
            return Draw(x, y, width, labelOf(values.Count == 1 ? values[0] : current), [], enabled: false);
        }

        return Draw(x, y, width, labelOf(current), Options(values, labelOf, setValue));
    }
}
