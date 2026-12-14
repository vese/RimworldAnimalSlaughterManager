using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>
/// The version-2 file model of the composite condition: the name of its mode and its conditions as the conditions
/// they are.
/// </summary>
[XmlType("CompositeCondition")]
public class V2CompositeConditionPreset : V2ConditionPreset
{
    public string? Mode;

    [XmlArrayItem("Condition")]
    public List<V2ConditionPreset> Conditions = [];
}
