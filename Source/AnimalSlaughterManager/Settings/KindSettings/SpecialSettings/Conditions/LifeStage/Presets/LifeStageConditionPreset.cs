using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the life-stage condition.</summary>
[XmlRoot("LifeStageCondition")]
public class LifeStageConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public string? LifeStage { get; set; }

    public override SpecialListCondition ToCondition() => new LifeStageCondition(this);
}
