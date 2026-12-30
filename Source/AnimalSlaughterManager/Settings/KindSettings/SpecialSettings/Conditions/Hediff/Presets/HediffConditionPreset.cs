using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition by one hediff that is not a disease.</summary>
[XmlRoot("HediffCondition")]
public class HediffConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; init; }

    public string? Hediff { get; init; }

    public override SpecialListCondition ToCondition() => new HediffCondition(this);
}
