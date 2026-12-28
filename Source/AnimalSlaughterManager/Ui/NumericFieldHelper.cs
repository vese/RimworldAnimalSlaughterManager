using System;
using System.Globalization;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The whole-number field of the mod. Its clients today are the genetic trait rule and condition — the threshold of
/// both. A client to come is the limit column <c>Max</c> of the slaughter manager: today it goes through
/// <c>DigitsOnlyTextHelper</c> directly, and the keep count of a protection rule keeps its former field. The field of
/// the game shown by its value, without a buffer of its own: the typed text goes to the owner through
/// <see cref="Draw"/>, the owner applies it, and the next frame the field shows the value again. So an emptied field
/// is at once the lowest bound, a number beyond the bounds is the nearest bound, a text that is not taken brings the
/// former value back — all while typing, not at leaving the field. Where the cursor stands is the game's own field,
/// not this helper: the specs name it a criterion to look at in the game. The game's own numeric field
/// (<c>Widgets.TextFieldNumeric</c>) keeps an emptied field empty; here it is the lowest bound.
/// </summary>
public static class NumericFieldHelper
{
    /// <summary>
    /// Draws the field of <paramref name="value"/> within the bounds and returns the number it names after this frame's
    /// typing — the former value when the text is not taken (<see cref="TryTakeText"/>).
    /// </summary>
    public static int Draw(Rect rect, int value, int min, int max) =>
        TryTakeText(Widgets.TextField(rect, value.ToString()), min, max, out int taken) ? taken : value;

    /// <summary>
    /// The whole number the text of the field names within the bounds — what the field takes: an empty text is
    /// <paramref name="min"/>; a text of the ten ASCII digits only names a number, beyond the bounds the nearest bound
    /// of them, and a number that does not fit the type is <paramref name="max"/> whatever it is; the zeros in front
    /// count for nothing («05» is 5, «00» is 0). Null and a text with any other character — a sign, a space, a letter —
    /// are not a number of the field: false.
    /// </summary>
    public static bool TryTakeText(string? text, int min, int max, out int value)
    {
        // An emptied field is the lowest bound.
        if (text == string.Empty)
        {
            value = min;
            return true;
        }

        // Not a number of the field: nothing, or a character other than a digit — a sign, a space, a letter.
        if (text == null || DigitsOnlyTextHelper.GetDigitsOnly(text) != text)
        {
            value = 0;
            return false;
        }

        // The zeros in front count for nothing, as the game's numeric field shows them.
        string digits = DigitsOnlyTextHelper.GetWithoutLeadingZeros(text);

        // A number that does not fit the type is beyond the top bound whatever it is.
        if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            value = max;
            return true;
        }

        value = Math.Max(min, Math.Min(max, number));
        return true;
    }
}
