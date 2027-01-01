// The game's screen as far as the mod reaches it outside the game: a window that sizes itself by the room it has
// asks how high the screen is (UI.screenHeight — vanilla's field: the height of the game's window in the UI's
// pixels). A harness sets it; by default the height of a full HD screen.
namespace Verse
{
    public static class UI
    {
        public static int screenHeight = 1080;
    }
}
