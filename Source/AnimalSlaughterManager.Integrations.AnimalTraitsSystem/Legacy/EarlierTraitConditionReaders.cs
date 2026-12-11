#pragma warning disable CS0612, CS0618
using RimWorld;
using System;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>
/// The trait conditions of an earlier build's save as the current ones: by the class name of the trait rule that
/// build kept as the condition and by the fields that rule saved.
/// </summary>
[Obsolete]
public sealed class EarlierTraitConditionReaders : ILegacyConditionReader
{
    public SpecialRuleCondition? Read(string earlierClass, XmlNode node) => earlierClass switch
    {
        "ASM.TraitPriorityRule" => new TraitCondition
        {
            has = LegacySavedConditions.Flag(node, "has", true),
            trait = LegacySavedConditions.Definition<HediffDef>(node, "trait")
        },
        "ASM.TraitGeneralPriorityRule" => new TraitGeneralCondition
        {
            has = LegacySavedConditions.Flag(node, "has", true),
            type = LegacySavedConditions.Enumeration(node, "type", TraitType.Both),
            inheritability = LegacySavedConditions.Enumeration(node, "inheritability", TraitInheritability.Both)
        },
        _ => null
    };
}
