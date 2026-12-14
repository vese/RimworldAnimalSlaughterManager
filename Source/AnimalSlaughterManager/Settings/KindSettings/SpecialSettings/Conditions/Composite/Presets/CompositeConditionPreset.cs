using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the composite condition: the name of its mode and the conditions' own models.</summary>
[XmlRoot("CompositeCondition")]
public class CompositeConditionPreset : SpecialListConditionPreset
{
    public string Mode { get; set; } = nameof(CompositeMode.All);

    public List<SpecialListConditionPreset> Conditions { get; set; } = [];

    public override SpecialListCondition ToCondition() => new CompositeCondition(this);
}
