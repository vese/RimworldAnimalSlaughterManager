using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition by any hediff of a kind — a wound that still heals, a lasting injury, an implant, an infection, a body part that is gone, an addiction.</summary>
[XmlRoot("HediffAnyCondition")]
public class HediffAnyConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }
    public string? Kind { get; set; }

    public override SpecialListCondition ToCondition() => new HediffAnyCondition(this);
}
