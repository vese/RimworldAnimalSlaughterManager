#pragma warning disable CS0612, CS0618
using RimWorld;
using System;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>
/// The conditions of an earlier build's save as the current ones: the kinds of the mod — bond, pregnancy, a disease
/// and any disease, a trainable and the training level — by the class name of the priority rule that build kept as the
/// condition and by the fields that rule saved.
/// </summary>
[Obsolete]
public sealed class EarlierConditionReaders : ILegacyConditionReader
{
    public SpecialRuleCondition? Read(string earlierClass, XmlNode node) => earlierClass switch
    {
        "ASM.BondPriorityRule" => new BondCondition { has = LegacySavedConditions.Flag(node, "has", true) },
        "ASM.PregnancyPriorityRule" => new PregnancyCondition { has = LegacySavedConditions.Flag(node, "has", true) },
        "ASM.DiseaseAnyPriorityRule" => new DiseaseAnyCondition { has = LegacySavedConditions.Flag(node, "has", true) },
        "ASM.DiseasePriorityRule" => new DiseaseCondition
        {
            has = LegacySavedConditions.Flag(node, "has", true),
            disease = LegacySavedConditions.Definition<HediffDef>(node, "disease")
        },
        "ASM.TrainingPriorityRule" => new TrainingCondition
        {
            has = LegacySavedConditions.Flag(node, "has", true),
            trainable = LegacySavedConditions.Definition<TrainableDef>(node, "trainable")
        },
        "ASM.TrainingGeneralPriorityRule" => new TrainingGeneralCondition
        {
            type = LegacySavedConditions.Enumeration(node, "type", TrainingGeneralType.PartialOrFull)
        },
        _ => null
    };
}
