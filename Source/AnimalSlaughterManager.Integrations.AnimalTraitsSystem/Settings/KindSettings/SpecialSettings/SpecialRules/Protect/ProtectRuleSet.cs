using Verse;

namespace ASM;

/// <summary>The keep-trait rules of the protection list.</summary>
public class ProtectRuleSet(SpecialRulesSet<IProtectRule> set) : KindTraitsRuleSet<IProtectRule, TraitProtectRule>(set)
{
    public override ITraitRulesListSection<TraitProtectRule> GetEditor() => new TraitProtectRulesListSection(this);

    public override SpecialListKind List => SpecialListKind.Protect;

    public override string PresetsFolder => "Keep";

    protected override TraitProtectRule Create(HediffDef trait) => new(trait);
}
