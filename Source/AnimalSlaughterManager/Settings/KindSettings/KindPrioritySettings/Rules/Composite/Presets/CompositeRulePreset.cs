using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the composite rule: the name of its mode and the conditions' own models.</summary>
[XmlRoot("Composite")]
public class CompositeRulePreset : BasePriorityRulePreset
{
    public string Mode { get; set; } = nameof(CompositeMode.All);

    public List<BasePriorityRulePreset> Conditions { get; set; } = [];

    public override BasePriorityRule ToSetting() => new CompositePriorityRule(this);
}
