// The game's loader of a mod's content by its path. There is no content outside the game, and nothing is drawn: the
// gizmo patch of the individual protection asks for its two icons when its class loads, and gets nothing here.
namespace Verse
{
    public static class ContentFinder<T> where T : class
    {
        public static T Get(string itemPath, bool reportFailure = true) => default!;
    }
}
