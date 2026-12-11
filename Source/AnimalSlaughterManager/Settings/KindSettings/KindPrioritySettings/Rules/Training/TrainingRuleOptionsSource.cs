using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Training rule options of the add-rule menu: a specific trainable (submenu,
/// availability depends on the kind) and the general training-level rule.</summary>
public sealed class TrainingRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddTraining.Translate(),
            () => TrainingSubmenu.Open(animalDef, trainable => addRule(new TrainingPriorityRule { has = true, trainable = trainable }))));
        options.Add(new FloatMenuOption(ASMKeys.CondTrainingLevel.Translate(),
            () => addRule(new TrainingGeneralPriorityRule { type = TrainingGeneralType.None })));
    }
}
