using System.Collections.Generic;

namespace ASM;

/// <summary>
/// The conditions chosen to replace a condition rule's, until its row is drawn again. The choice may bring several —
/// the trait picker lets more than one be picked — and they are applied together: the first takes the rule, each next
/// one a copy of it, with its scope.
/// </summary>
public sealed class ConditionReplacements
{
    private readonly Dictionary<ConditionSpecialRule, List<BasePriorityRule>> chosen = [];

    public void Queue(ConditionSpecialRule rule, BasePriorityRule condition)
    {
        if (!chosen.TryGetValue(rule, out var conditions))
        {
            conditions = [];
            chosen[rule] = conditions;
        }

        conditions.Add(condition);
    }

    /// <summary>
    /// The rules the given one is to be replaced by — itself with the first chosen condition, then a copy of it for
    /// each next one; null when nothing was chosen for it.
    /// </summary>
    public List<ISpecialRule>? Take(ConditionSpecialRule rule)
    {
        if (!chosen.Remove(rule, out var conditions))
        {
            return null;
        }

        // Each keeps the rule's scope; what its condition does not take is replaced (FitScope).
        var age = rule.ageScope;
        var sex = rule.genderScope;
        rule.condition = conditions[0];
        rule.FitScope();
        var rules = new List<ISpecialRule> { rule };

        for (int i = 1; i < conditions.Count; i++)
        {
            var copy = (ConditionSpecialRule)rule.Copy();
            copy.condition = conditions[i];
            copy.ageScope = age;
            copy.genderScope = sex;
            copy.FitScope();
            rules.Add(copy);
        }

        return rules;
    }
}
