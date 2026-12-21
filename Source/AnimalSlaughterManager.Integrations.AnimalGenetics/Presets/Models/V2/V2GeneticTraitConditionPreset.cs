namespace ASM;

/// <summary>The version-2 file model of the condition of an Animal Genetics genetic trait, inside a rule of a special
/// list. A file without the threshold gives the norm.</summary>
[System.Xml.Serialization.XmlType("GeneticTraitCondition")]
public class V2GeneticTraitConditionPreset : V2ConditionPreset
{
    public bool Above;

    public float Threshold = 1f;

    public string? GeneticTrait;
}
