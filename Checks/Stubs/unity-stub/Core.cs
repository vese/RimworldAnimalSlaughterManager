// A stand-in for UnityEngine.CoreModule: the value types and the arithmetic the mod's layout code touches, with the
// signatures Unity has (its members are properties). Nothing here draws or measures — a table that needs that is a
// table for the game.
namespace UnityEngine
{
    public struct Rect
    {
        public float x { get; set; }

        public float y { get; set; }

        public float width { get; set; }

        public float height { get; set; }

        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public float xMin => x;

        public float xMax
        {
            get => x + width;
            set => x = value - width;
        }

        public float yMin => y;

        public float yMax
        {
            get => y + height;
            set => y = value - height;
        }

        public Vector2 min => new(x, y);

        public Vector2 max => new(xMax, yMax);

        public Vector2 center => new(x + width / 2f, y + height / 2f);

        public bool Contains(Vector2 point) => point.x >= x && point.x < xMax && point.y >= y && point.y < yMax;

        public static bool operator ==(Rect a, Rect b) => a.Equals(b);

        public static bool operator !=(Rect a, Rect b) => !a.Equals(b);

        public override bool Equals(object? other) => other is Rect rect && x == rect.x && y == rect.y && width == rect.width && height == rect.height;

        public override int GetHashCode() => HashCode.Combine(x, y, width, height);

        public override string ToString() => $"(x:{x}, y:{y}, width:{width}, height:{height})";
    }

    public struct Vector2
    {
        public float x { get; set; }

        public float y { get; set; }

        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public static Vector2 zero => new(0f, 0f);

        public static Vector2 one => new(1f, 1f);

        public override string ToString() => $"(x:{x}, y:{y})";
    }

    public struct Color
    {
        public float r { get; set; }

        public float g { get; set; }

        public float b { get; set; }

        public float a { get; set; }

        public Color(float r, float g, float b)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = 1f;
        }

        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public static Color white => new(1f, 1f, 1f);

        public static Color black => new(0f, 0f, 0f);

        public static Color green => new(0f, 1f, 0f);

        public static Color gray => new(0.5f, 0.5f, 0.5f);

        public static Color red => new(1f, 0f, 0f);

        public static Color yellow => new(1f, 0.92f, 0.008f);

        public static Color cyan => new(0f, 1f, 1f);

        public override string ToString() => $"RGBA({r}, {g}, {b}, {a})";
    }

    // Only the types: the training submenu's options carry an icon, nothing is drawn outside the game, and a command's
    // icon is a Texture (the gizmos of the individual protection give Texture2D — ASM-0043).
    public class Texture
    {
    }

    public class Texture2D : Texture
    {
    }

    // Only what the mod's gray menu option and the dropdown of a row reach: the tint the first sets around a draw; the
    // enabled flag the second sets around its button and label. The text anchor is not here: it comes from the stand-in
    // of its own module (unity-stub-text).
    public static class GUI
    {
        public static Color color { get; set; }

        public static bool enabled { get; set; } = true;
    }

    // The same member CoreModule has; the value is set by a table (the real property is read-only): the root of the preset
    // folders the mod reads (PresetRepository) and the folder button's OpenURL, which does nothing here.
    public static class Application
    {
        public static string persistentDataPath { get; set; } = string.Empty;

        public static void OpenURL(string url)
        {
        }
    }

    public static class Mathf
    {
        public const float PI = 3.14159274f;

        public static float Max(float a, float b) => a <= b ? b : a;

        public static int Max(int a, int b) => a <= b ? b : a;

        public static float Min(float a, float b) => a >= b ? b : a;

        public static int Min(int a, int b) => a >= b ? b : a;

        public static float Abs(float value) => value < 0f ? -value : value;

        public static float Clamp(float value, float min, float max) => value < min ? min : (value > max ? max : value);

        public static int Clamp(int value, int min, int max) => value < min ? min : (value > max ? max : value);

        public static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);

        public static float Round(float value) => (float)Math.Round(value);

        public static float Sign(float value) => value >= 0f ? 1f : -1f;

        public static bool Approximately(float a, float b) => Abs(b - a) < Math.Max(1E-06f * Math.Max(Abs(a), Abs(b)), 1.121039E-44f);
    }
}
