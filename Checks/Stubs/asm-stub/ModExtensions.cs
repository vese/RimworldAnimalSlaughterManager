// A stand-in for what the trait applicability check of the ATS integration and the check of a mod setting touch in
// the game: settings of a mod, the base of the mod's entry class, the running mods and the mod extensions of a def.
using System.Collections.Generic;
using UnityEngine;

namespace Verse
{
    public abstract class ModSettings : IExposable
    {
        public virtual void ExposeData() { }

        // Vanilla's Write: the game writes a mod's settings only where they are asked for (Mod.WriteSettings — from
        // Dialog_ModSettings.PreClose and from Dialog_Options). Outside the game there is no file: every writing is
        // counted, and the last one keeps what it wrote — labels to values, as Save reads them.
        public int Writes { get; private set; }

        public Dictionary<string, object?>? Written { get; private set; }

        public void Write()
        {
            Writes++;
            Written = Scribe_Values.Save(ExposeData);
        }
    }

    // The base of the mod's entry class: what the entry overrides and calls. Outside the game there is no file of a
    // mod's settings, so GetSettings makes them anew.
    public abstract class Mod
    {
        public Mod(ModContentPack content) { }

        public T GetSettings<T>() where T : ModSettings, new() => new T();

        public virtual void WriteSettings() { }

        public virtual void DoSettingsWindowContents(Rect inRect) { }

        public virtual string SettingsCategory() => "";
    }

    public abstract class DefModExtension { }

    public class ModContentPack
    {
        public string? PackageId { get; set; }

        public string Name { get; set; } = "";
    }

    public static class LoadedModManager
    {
        // The table adds the "running" mods here; the game fills the list itself.
        public static List<ModContentPack> Mods = new();

        public static IEnumerable<ModContentPack> RunningMods => Mods;

        public static List<ModContentPack> RunningModsListForReading => Mods;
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
