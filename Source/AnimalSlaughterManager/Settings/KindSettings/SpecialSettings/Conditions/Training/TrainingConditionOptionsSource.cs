using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Training condition options of the special lists' add-condition menu: a specific trainable (submenu, availability depends on the kind) and the general training level.</summary>
public sealed class TrainingConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialRuleCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddTraining.Translate(),
            () => TrainingSubmenu.Open(animalDef, trainable => addCondition(new TrainingCondition { has = true, trainable = trainable }))));
        options.Add(new FloatMenuOption(ASMKeys.CondTrainingLevel.Translate(),
            () => addCondition(new TrainingGeneralCondition { type = TrainingGeneralType.None })));
    }
}
