using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the dragon genome condition.</summary>
[XmlRoot("DragonGenomeCondition")]
public class DragonGenomeConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public override SpecialListCondition ToCondition() => new DragonGenomeCondition(this);
}
