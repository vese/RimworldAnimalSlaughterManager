using Verse;

namespace ASM;

/// <summary>
/// The label of an add-condition menu option that adds a general condition — one with a «has» and a «has not»
/// variant: the labels of both, «has» first, as the condition's row will show them. An option named by the variant
/// it adds alone does not say that the other one exists (the spec rule «Названия пунктов общих условий»). The
/// sources hand the labels in translated; the label is built of the condition's own labels and follows them. The
/// priority lists' rules name their options by their own helper (RuleMenuLabelHelper): the two families share no
/// code.
/// </summary>
public static class ConditionMenuLabelHelper
{
    public static TaggedString GetLabel(TaggedString has, TaggedString missing) =>
        new TaggedString($"{has} / {missing}");
}
