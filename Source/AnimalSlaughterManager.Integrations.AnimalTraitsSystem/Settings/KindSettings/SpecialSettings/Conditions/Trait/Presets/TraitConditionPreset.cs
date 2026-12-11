using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition of one concrete trait.</summary>
[XmlRoot("TraitCondition")]
public class TraitConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public string? Trait { get; set; }

    public override SpecialListCondition ToCondition() => new TraitCondition(this);
}
