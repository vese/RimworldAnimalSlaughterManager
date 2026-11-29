using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// What the tabs need from the settings host: per-kind settings access and the map-wide settings. Implemented by
/// SlaughterSettings.
/// </summary>
public interface ISettingsProvider
{
    KindSettings GetKindSettings(ThingDef def);

    GlobalSettings GlobalSettings { get; }

    /// <summary>Every configured kind with its settings.</summary>
    Dictionary<ThingDef, KindSettings> AllKindSettings { get; }
}
