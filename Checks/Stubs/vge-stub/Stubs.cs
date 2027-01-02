// The stand-in of Vanilla Genetics Expanded (package VanillaExpanded.VGeneticsE, assembly GeneticRim): the one comp
// the mod reads without a reference to it — the hybrid's quality. The class and the field carry the names the real mod
// gives them (GeneticRim.CompHybrid.quality), by which HybridQualityHelper finds the comp on a kind and on an animal.
namespace GeneticRim
{
    public class CompHybrid : Verse.ThingComp
    {
        public RimWorld.QualityCategory quality = RimWorld.QualityCategory.Normal;
    }
}
