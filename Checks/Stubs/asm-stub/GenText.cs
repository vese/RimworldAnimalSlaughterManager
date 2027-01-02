// The game's text helpers the mod reaches outside the game: same meaning, through the base class library. Nothing
// here knows the game's language or fonts; the list of the characters a file name cannot hold is the game's own formula.
using System.Globalization;
using System.IO;

namespace Verse
{
    public enum ToStringNumberSense : byte
    {
        Undefined,
        Absolute,
        Factor,
        Offset
    }

    public static class GenText
    {
        public static bool NullOrEmpty(this string? text) => string.IsNullOrEmpty(text);

        // Vanilla's list of the characters a file name cannot hold (the preset browser's name field filters by it): the
        // platform's list and the game's constant tail — Verse.GenText.GetInvalidFilenameCharacters of the decompiled game
        // (checked against 1.7), the same formula here.
        public static string GetInvalidFilenameCharacters() => new string(Path.GetInvalidFileNameChars()) + "/\\{}<>:*|!@#$%^&*?";

        // Two of vanilla's GenText the trait's tip calls (ASM-0021).
        // Vanilla's percent with the sign of an offset: 0.1f → "+10%", -0.2f → "-20%"; a whole percent is written
        // without a fraction, a small one keeps up to two digits. Only the percent style is asked for.
        public static string ToStringByStyle(this float f, ToStringStyle style, ToStringNumberSense numberSense = ToStringNumberSense.Absolute)
        {
            var percent = f * 100f;
            var text = (Math.Abs(percent) < 1f ? percent.ToString("0.##", CultureInfo.InvariantCulture) : percent.ToString("0", CultureInfo.InvariantCulture)) + "%";

            if (numberSense == ToStringNumberSense.Offset && f >= 0f)
            {
                text = "+" + text;
            }

            return text;
        }

        // Vanilla's percent of a share: 1f → "100%", 3.7f → "370%", 0.05f → "5%" — Verse.GenText.ToStringPercent(float) of
        // the decompiled game (checked against 1.7) with its ToStringDecimalIfSmall: under one — two decimals, under ten —
        // one, above — a whole number. The percent style with the invariant culture, as the trait's tip above.
        public static string ToStringPercent(this float f)
        {
            float percent = f * 100f;

            return (Math.Abs(percent) < 1f ? Math.Round(percent, 2).ToString("0.##", CultureInfo.InvariantCulture)
                : Math.Abs(percent) < 10f ? Math.Round(percent, 1).ToString("0.#", CultureInfo.InvariantCulture)
                : ((int)Math.Round(percent)).ToString(CultureInfo.InvariantCulture)) + "%";
        }
    }
}
