#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml;

namespace ASM;

/// <summary>The version-1 reading of the ATS special rules: the atsTraits section of a kind
/// element, or the flat keep/force-cull lists of the formats before sections. Delete together
/// with the rest of the Legacy folder.</summary>
[Obsolete]
public class LegacySpecialRules : ILegacySpecialRulesReader
{
    private const string SectionName = "atsTraits";

    public (List<BaseSpecialRulePreset> Protect, List<BaseSpecialRulePreset> ForceCull) ReadRules(XmlElement kind)
    {
        var section = kind[SectionName];

        if (section != null)
        {
            var parsed = PresetSectionSerialization.Deserialize<LegacyTraitsSectionDto>(section);

            return parsed == null
                ? ([], [])
                : ([.. parsed.KeepTraits], [.. parsed.ForceCullTraits]);
        }

        // Presets saved before the section format carried the lists as direct children.
        var legacyKeep = kind[nameof(LegacyTraitsSectionDto.KeepTraits)];
        var legacyCull = kind[nameof(LegacyTraitsSectionDto.ForceCullTraits)];

        return (
            [.. PresetSectionSerialization.Deserialize<LegacyKeepTraitsListDto>(legacyKeep)?.Trait ?? []],
            [.. PresetSectionSerialization.Deserialize<LegacyForceCullTraitsListDto>(legacyCull)?.Trait ?? []]);
    }
}
