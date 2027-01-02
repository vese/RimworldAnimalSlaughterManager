using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The «no condition» entry of the add-condition menu of both special lists, protection and force-cull (the replace
/// menu of a rule's row of either list is the same menu). The source is registered first, so its entry is the first.
/// </summary>
public sealed class UnconditionalConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondGeneralUnconditional.Translate(), () => addCondition(new UnconditionalCondition())));
    }
}
