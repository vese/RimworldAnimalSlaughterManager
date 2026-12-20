using Verse;

namespace ASM;

/// <summary>
/// A rule group whose closure depends on what the kind's animals can be: the validation context hands it the kind
/// before the pass (<see cref="RuleValidationContext"/>); null when no kind is given — such a group then closes by
/// its kindless model.
/// </summary>
public interface IKindRuleGroup
{
    /// <summary>The kind whose rule lists are validated; null without a kind.</summary>
    ThingDef? Kind { get; set; }
}
