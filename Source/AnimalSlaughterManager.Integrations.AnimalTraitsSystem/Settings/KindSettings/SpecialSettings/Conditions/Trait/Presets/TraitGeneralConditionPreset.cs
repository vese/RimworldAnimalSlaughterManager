using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the general trait condition.</summary>
[XmlRoot("TraitGeneralCondition")]
public class TraitGeneralConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; init; }

    public string Type { get; init; } = null!;

    public string Inheritability { get; init; } = null!;

    public override SpecialListCondition ToCondition() => new TraitGeneralCondition(this);
}
