using Verse;

namespace ASM;

/// <summary>
/// The label of an add-rule menu option that adds a general rule — one with a «has» and a «has not» variant: the
/// labels of both, «has» first, as the rule's row will show them. An option named by the variant it adds alone
/// does not say that the other one exists (the spec rule «Названия пунктов общих правил»). The sources hand the
/// labels in translated; the label is built of the rule's own labels and follows them. The special lists'
/// conditions name their options by their own helper (ConditionMenuLabelHelper): the two families share no code.
/// </summary>
public static class RuleMenuLabelHelper
{
    public static TaggedString Variants(TaggedString has, TaggedString missing) =>
        new TaggedString($"{has} / {missing}");
}
