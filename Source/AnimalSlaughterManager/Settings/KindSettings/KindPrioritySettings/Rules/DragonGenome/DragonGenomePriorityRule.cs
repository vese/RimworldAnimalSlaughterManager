using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The dragon genome rule: whether the animal's kind carries the dragon genome — the genome Dragon Genetics
/// gives its hybrids, in either field of the kind's hybrid extension (<see cref="DragonGenomeHelper"/>).</summary>
public class DragonGenomePriorityRule : BasePriorityRule
{
    public bool has = true;

    public override string Label => has ? ASMKeys.CondDragonGenomeHas.Translate() : ASMKeys.CondDragonGenomeMissing.Translate();

    public override BasePriorityRule Clone() => new DragonGenomePriorityRule() { has = has };

    public override BasePriorityRulePreset ToPreset() => new DragonGenomeRulePreset { Has = has };

    public DragonGenomePriorityRule()
    {
    }

    public DragonGenomePriorityRule(DragonGenomeRulePreset preset)
    {
        has = preset.Has;
    }

    public override bool Matches(Pawn? p) => p != null && DragonGenomeHelper.IsDragonGenomeKind(p.def) == has;

    // Both variants carry the notice: in a kind without the dragon genome «with» matches nothing and «without» everything.
    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.DragonGenomeImpossibleTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => DragonGenomeHelper.IsDragonGenomeKind(animalDef);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }

    private static readonly Type[] groupTypes = [typeof(DragonGenomeRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => groupTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is DragonGenomePriorityRule rule && has == rule.has;

    protected override void ChangeVariantInternal() => has = !has;
}
