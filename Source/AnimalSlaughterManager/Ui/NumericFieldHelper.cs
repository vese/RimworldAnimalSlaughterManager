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
/// To the right of the text, in the same rectangle, two buttons of the game — «−» and «+» — step the number by the
/// step the owner gives: one step on the press, then again and again while the button is held and the cursor stays on
/// it — the release ends the hold, whichever field of the mod reads it; the keys «up» and «down» step the same way in
/// the field with the focus. What a step does to the number is <see cref="Step"/> alone, without drawing; the press,
/// the hold and the keys live in the frame, and no harness sees them — the specs name them a criterion to look at in
/// the game.
/// </summary>
public static class NumericFieldHelper
{
    /// <summary>The side of a step button of the field: the textures of the game — «−» and «+» — are 16 × 16.</summary>
    public const float ArrowSize = 16f;

    /// <summary>The gap between the text and «−», and between «−» and «+»: the owner counts both into the width of its
    /// field along with the buttons.</summary>
    public const float ArrowGap = 4f;

    /// <summary>The time from the press of a step button to its first repeat.</summary>
    private const float RepeatDelay = 0.4f;

    /// <summary>The time between the repeats of a held step button — about twenty steps a second.</summary>
    private const float RepeatInterval = 0.05f;

    /// <summary>The step button held down — «−» or «+» of one field; a zero rectangle when none is.</summary>
    private static Rect heldArrow;

    /// <summary>The moment the held button was pressed.</summary>
    private static float heldSince;

    /// <summary>The moment of the last step of the hold.</summary>
    private static float lastStep;

    /// <summary>
    /// Draws the field of <paramref name="value"/> within the bounds and returns the number after this frame's input:
    /// the typed text (<see cref="TryTakeText"/>), a press or a hold of «−» / «+», the key «up» / «down» in the field
    /// with the focus — by <paramref name="step"/> (<see cref="Step"/>); the former value when nothing is taken. The
    /// text takes the left of the rectangle and the two buttons its right; the height stays the rectangle's own — the
    /// buttons are centered in it. The tooltip of the whole rectangle is the owner's.
    /// </summary>
    public static int Draw(Rect rect, int value, int min, int max, int step)
    {
        Rect textRect = new Rect(rect.x, rect.y, rect.width - (ArrowGap + 2 * ArrowSize + ArrowGap), rect.height);

        // The field is named by its rectangle, as the game names its numeric field. The key «up» / «down» is taken in the
        // field with the focus before the field sees it — as the game takes Enter in its delayed field: the cursor does not move.
        string controlName = "TextField" + textRect.y.ToString("F0") + textRect.x.ToString("F0");
        int key = 0;

        if (GUI.enabled && GUI.GetNameOfFocusedControl() == controlName && Event.current.type == EventType.KeyDown
            && (Event.current.keyCode == KeyCode.UpArrow || Event.current.keyCode == KeyCode.DownArrow))
        {
            key = Event.current.keyCode == KeyCode.UpArrow ? step : -step;
            Event.current.Use();
        }

        int arrow = DrawArrows(rect, textRect.xMax);

        GUI.SetNextControlName(controlName);
        string typed = Widgets.TextField(textRect, value.ToString());

        int delta = key != 0 ? key : arrow * step;
        return delta != 0 ? Step(value, delta, min, max) : TryTakeText(typed, min, max, out int taken) ? taken : value;
    }

    // The two step buttons to the right of the text — «−» and «+» of the game, centered in the height of the field.
    // Returns the direction of a step this frame (+1 or −1) — a press, or a repeat of a hold — or 0.
    private static int DrawArrows(Rect rect, float textRight)
    {
        Rect minus = new Rect(textRight + ArrowGap, rect.y + (rect.height - ArrowSize) / 2f, ArrowSize, ArrowSize);
        Rect plus = new Rect(minus.xMax + ArrowGap, minus.y, ArrowSize, ArrowSize);

        // The game's button: the texture, the color of the hover and its sound. Its click is not taken — the step is on the press.
        Widgets.ButtonImage(minus, TexButton.Minus);
        Widgets.ButtonImage(plus, TexButton.Plus);

        // The release is read on the repaint pass alone too, and by any field of the mod — whichever it draws: the hold of a
        // field whose button has moved (the list scrolled, the warning sign came or went) or that is not drawn any more (the
        // window closed, the tab changed, the field disabled) is over the moment the button is released, and the cursor dragged
        // over the former rectangle later does not step without a press. So it is read before the field's own buttons and
        // before the return of a disabled field.
        if (Event.current.type == EventType.Repaint && !Input.GetMouseButton(0))
        {
            heldArrow = default;
        }

        // The press and the hold are read on the repaint pass alone: once a frame, not on the layout pass too.
        if (!GUI.enabled || Event.current.type != EventType.Repaint)
        {
            return 0;
        }

        int over = Mouse.IsOver(minus) ? -1 : Mouse.IsOver(plus) ? 1 : 0;

        // The press: the first step at once, and the hold starts here.
        if (over != 0 && Input.GetMouseButtonDown(0))
        {
            heldArrow = over < 0 ? minus : plus;
            heldSince = Time.realtimeSinceStartup;
            lastStep = heldSince;
            return over;
        }

        // The hold belongs to one button of one field; to the buttons of the other fields it is nothing.
        if (heldArrow != minus && heldArrow != plus)
        {
            return 0;
        }

        // The hold goes on while the button is pressed and the cursor is on it; released or left — it is over.
        int held = heldArrow == minus ? -1 : 1;

        if (!Input.GetMouseButton(0) || over != held)
        {
            heldArrow = default;
            return 0;
        }

        // The first repeat comes after the delay, the next ones by the interval.
        float now = Time.realtimeSinceStartup;

        if (now - heldSince < RepeatDelay || now - lastStep < RepeatInterval)
        {
            return 0;
        }

        lastStep = now;
        return held;
    }

    /// <summary>
    /// The number one step of the field gives: <paramref name="value"/> moved by <paramref name="delta"/> and kept
    /// within the bounds — a step beyond a bound is the bound, so at a bound a step out of it changes nothing. No
    /// drawing: the buttons, the keys and the owner's own checks call it alike.
    /// </summary>
    public static int Step(int value, int delta, int min, int max)
    {
        int stepped = value + delta;
        return stepped < min ? min : (stepped > max ? max : stepped);
    }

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
