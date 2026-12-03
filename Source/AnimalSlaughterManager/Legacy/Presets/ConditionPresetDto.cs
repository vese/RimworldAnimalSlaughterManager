using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

[Obsolete]
[XmlRoot("ConditionPreset")]
public class ConditionPresetDto
{
    [XmlAttribute]
    public string bucket = null!;
    [XmlElement("Cond")] public List<ConditionDto> conditions = new List<ConditionDto>();
}
