// The game's holder of Unity's persistentDataPath — the root of the preset folders (PresetRepository of 1.7 reads it
// here). A field, as the mod's 1.7 assembly reads it; the same value as the stand-in's Application: empty until a table
// sets it, so no folder of the disk is taken for a preset one.
namespace Verse
{
    public static class UnityData
    {
        public static string persistentDataPath = string.Empty;
    }
}
