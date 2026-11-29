#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The atsTraits section of a version-1 kind element: the keep and force-cull lists
/// as rule preset models. Delete together with the rest of the Legacy folder.</summary>
[Obsolete]
[XmlRoot("atsTraits")]
public class LegacyTraitsSectionDto
{
    [XmlArray("KeepTraits")]
    [XmlArrayItem("Trait")]
    public List<TraitProtectRulePreset> KeepTraits = [];

    [XmlArray("ForceCullTraits")]
    [XmlArrayItem("Trait")]
    public List<TraitCullRulePreset> ForceCullTraits = [];
}

/// <summary>A single keep list — the version-1 List-scope preset form (also the legacy flat
/// child of a kind element).</summary>
[Obsolete]
[XmlRoot("KeepTraits")]
public class LegacyKeepTraitsListDto
{
    [XmlElement("Trait")]
    public List<TraitProtectRulePreset> Trait = [];
}

/// <summary>A single force-cull list — the version-1 List-scope preset form (also the legacy
/// flat child of a kind element).</summary>
[Obsolete]
[XmlRoot("ForceCullTraits")]
public class LegacyForceCullTraitsListDto
{
    [XmlElement("Trait")]
    public List<TraitCullRulePreset> Trait = [];
}
