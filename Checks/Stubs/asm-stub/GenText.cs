// The game's text helpers the mod reaches outside the game: same meaning, through the base class library. Nothing
// here knows the game's language, fonts or file names.
using System.Globalization;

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
    }
}
