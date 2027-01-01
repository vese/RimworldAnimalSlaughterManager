using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The «no condition» entry of the protection list's add-condition menu (the replace menu of a protection rule's row
/// is the same menu). The entry goes to the protection list alone (IProtectOnlyConditionSource); a kind without sexes
/// gets none at all — the rule keeps males or females, and the kind has neither.
/// </summary>
public sealed class UnconditionalConditionOptionsSource : IConditionOptionsSource, IProtectOnlyConditionSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // A rule that cannot match an animal of the kind is not offered.
        if (!KindSexHelper.IsSexless(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralUnconditional.Translate(), () => addCondition(new UnconditionalCondition())));
        }
    }
}
