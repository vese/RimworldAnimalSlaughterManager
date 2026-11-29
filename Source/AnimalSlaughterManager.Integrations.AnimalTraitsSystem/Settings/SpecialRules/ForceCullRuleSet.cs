using Verse;

namespace ASM;

/// <summary>The force-cull trait rules of the force-cull list.</summary>
public class ForceCullRuleSet(SpecialRulesSet<ISpecialRule> set) : KindTraitsRuleSet<ISpecialRule, TraitCullRule>(set)
{
    public override ITraitRulesListSection<TraitCullRule> GetEditor() => new TraitCullRulesListSection(this);

    public override SpecialListKind List => SpecialListKind.ForceCull;

    public override string PresetsFolder => "ForceCull";

    protected override TraitCullRule Create(HediffDef trait) => new(trait);
}
