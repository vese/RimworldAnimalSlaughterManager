using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition by any hediff of a kind — a wound that still heals, a lasting injury, an implant.</summary>
[XmlRoot("HediffAnyCondition")]
public class HediffAnyConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; init; }
    public string? Kind { get; init; }

    public override SpecialListCondition ToCondition() => new HediffAnyCondition(this);
}
