using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>
/// The rule-list "SlaughterPreset" carrier that only the refactoring branch wrote — never released; main's own
/// shape is LegacyPresetDto. Read-only — the current version writes its own models.
/// </summary>
[Obsolete]
[XmlRoot("SlaughterPreset")]
public class PresetDto
{
    [XmlElement("Kind")]
    public List<KindPresetDto> Kinds = new List<KindPresetDto>();
}
