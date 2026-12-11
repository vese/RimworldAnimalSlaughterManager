using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition by any hediff of a group — an injury, an implant.</summary>
[XmlRoot("HediffAnyCondition")]
public class HediffAnyConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public string? Group { get; set; }

    public override SpecialListCondition ToCondition() => new HediffAnyCondition(this);
}
