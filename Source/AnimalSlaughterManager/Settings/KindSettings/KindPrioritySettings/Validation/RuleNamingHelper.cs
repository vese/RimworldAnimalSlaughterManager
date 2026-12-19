using Verse;

namespace ASM;

/// <summary>
/// How a validation message names a rule of the list: by the caption of its row and its 1-based number — the caption
/// alone does not tell duplicates apart, the number alone says nothing of the rule. And how it names a set of the
/// group — the animals a rule takes: by the caption alone.
/// </summary>
public static class RuleNamingHelper
{
    /// <summary>The rule as a message names it: the caption of its row with its 1-based number in the list.</summary>
    public static string GetNameWithNumber(BasePriorityRule rule, int index) =>
        ASMKeys.ValidationRuleRef.Translate(rule.Label, index + 1);

    /// <summary>The set a message tells of (Specs/validation-rules.md, «Множества в сообщении о закрытии»): the
    /// caption of the rule that closed it, without the number — the caption with the number is a rule's name, for the
    /// player to go and fix; here the message tells which animals are taken.</summary>
    public static string GetSetName(BasePriorityRule rule) =>
        ASMKeys.ValidationSetRef.Translate(rule.Label);
}
