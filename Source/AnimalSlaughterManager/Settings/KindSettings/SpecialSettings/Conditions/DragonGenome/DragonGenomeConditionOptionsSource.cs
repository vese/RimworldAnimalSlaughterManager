using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The dragon genome condition option of the special lists' add-condition menu: offered for a kind whose
/// animals carry the dragon genome alone — a kind without it gets no entry at all, gray or plain. Named by the common
/// name of what the condition checks — the dragon genome — not by a variant, the option adds the «with» one.</summary>
public sealed class DragonGenomeConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // A condition that cannot match an animal of the kind is not offered.
        if (new DragonGenomeCondition().WorksForKind(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralDragonGenome.Translate(), () => addCondition(new DragonGenomeCondition { has = true })));
        }
    }
}
