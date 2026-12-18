using Verse;

namespace ASM;

/// <summary>
/// How a validation message names a rule of the list: by the caption of its row and its 1-based number — the caption
/// alone does not tell duplicates apart, the number alone says nothing of the rule.
/// </summary>
public static class RuleNamingHelper
{
    /// <summary>The rule as a message names it: the caption of its row with its 1-based number in the list.</summary>
    public static string GetNameWithNumber(BasePriorityRule rule, int index) =>
        ASMKeys.ValidationRuleRef.Translate(rule.Label, index + 1);
}
