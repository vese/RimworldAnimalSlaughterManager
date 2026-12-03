using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using RimWorld;
using Verse;

namespace ASM;

[Obsolete]
[XmlRoot("ConditionPreset")]
public class ConditionPresetDto
{
    [XmlAttribute]
    public string bucket = null!;
    [XmlElement("Cond")] public List<ConditionDto> conditions = new List<ConditionDto>();
}
