#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>A single force-cull list — the version-1 List-scope preset form (also the legacy
/// flat child of a kind element).</summary>
[Obsolete]
[XmlRoot("ForceCullTraits")]
public class LegacyForceCullTraitsListDto
{
    [XmlElement("Trait")]
    public List<TraitCullRulePreset> Trait = [];
}
