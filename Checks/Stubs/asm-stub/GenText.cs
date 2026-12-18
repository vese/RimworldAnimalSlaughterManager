// The game's text helpers the mod reaches outside the game: same meaning, through the base class library. Nothing
// here knows the game's language, fonts or file names.
namespace Verse
{
    public static class GenText
    {
        public static bool NullOrEmpty(this string str) => string.IsNullOrEmpty(str);
    }
}
