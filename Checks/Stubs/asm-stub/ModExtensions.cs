// A stand-in for what the trait applicability check of the ATS integration touches in the game: settings of a mod,
// the running mods and the mod extensions of a def.
using System.Collections.Generic;

namespace Verse
{
    public abstract class ModSettings : IExposable
    {
        public virtual void ExposeData() { }
    }

    public abstract class DefModExtension { }

    public class ModContentPack
    {
        public string? PackageId { get; set; }
    }

    public static class LoadedModManager
    {
        // The table adds the "running" mods here; the game fills the list itself.
        public static List<ModContentPack> Mods = new();

        public static IEnumerable<ModContentPack> RunningMods => Mods;
    }

    public static class ModsConfig
    {
        // The package ids a table marks as running; the game fills the set itself.
        public static readonly HashSet<string> Active = new(System.StringComparer.OrdinalIgnoreCase);

        public static bool IsActive(string packageId) => Active.Contains(packageId);

        // The DLC switch the game's training rule reads; a table sets it.
        public static bool OdysseyActive { get; set; }
    }
}
