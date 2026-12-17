using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The pregnancy rule option of the add-rule menu: offered by the list of adult females alone, and
/// only for a kind whose animals can get pregnant — a kind without sexes or one whose animals never get
/// pregnant gets no entry at all, gray or plain. Named by both variants of the rule (RuleMenuLabelHelper), the
/// option adds the «pregnant» one. Both answers are asked of the rule itself, so a preset applied to a list
/// leaves out the same rule the menu of it does not offer.</summary>
public sealed class PregnancyRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var offered = new PregnancyPriorityRule { has = true };

        // Only the adult females' list holds the rule, and only where there is a pregnancy to test for: a rule
        // that cannot match an animal of the kind is not offered.
        if (offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef))
        {
            options.Add(new FloatMenuOption(RuleMenuLabelHelper.GetLabel(ASMKeys.CondPregnantHas.Translate(), ASMKeys.CondPregnantMissing.Translate()), () => addRule(offered)));
        }
    }
}
