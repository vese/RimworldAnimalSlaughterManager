#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml;

namespace ASM;

/// <summary>The version-1 kind-element plumbing: the integration sections' children go to the
/// special-rules legacy readers, the pref attributes parse with the v1 defaults.</summary>
public static class KindPresetFileSerialization
{
    /// <summary>The special rules of the integration sections: every legacy reader parses its
    /// own rules among the wrapped children; the read rules join the corresponding
    /// list.</summary>
    internal static void ReadSpecialRules(List<XmlElement> sections, KindPreset kind)
    {
        var wrapped = PresetSectionSerialization.Wrap(sections);

        foreach (var reader in ServiceRegistry.GetServices<ILegacySpecialRulesReader>())
        {
            var (protect, forceCull) = reader.ReadRules(wrapped);

            kind.ProtectRules.AddRange(protect);
            kind.ForceCullRules.AddRange(forceCull);
        }
    }
}


public static class KindPresetFileParsing
{
    /// <summary>A pref attribute of the v1 unified slice; the default when missing.</summary>
    public static SlaughterPreference ParsePref(string? value) =>
        Enum.TryParse(value, out SlaughterPreference parsed) ? parsed : SlaughterPreference.OldestFirst;
}
