namespace GeneticRim;

/// <summary>The hybrid extension Vanilla Genetics Expanded puts on a kind: the two genomes of the hybrid — the dominant
/// and the secondary one; a field may be empty.</summary>
public class DefExtension_Hybrid : Verse.DefModExtension
{
    public Verse.ThingDef? dominantGenome;
    public Verse.ThingDef? secondaryGenome;
}
