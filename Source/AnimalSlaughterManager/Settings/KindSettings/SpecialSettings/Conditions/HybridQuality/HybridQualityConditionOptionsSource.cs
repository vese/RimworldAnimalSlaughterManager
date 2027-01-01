using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The hybrid quality condition option of the special lists' add-condition menu — protection and force-cull alike:
/// offered for a kind whose animals have the hybrid quality; the animals of the game and of other mods get no entry
/// at all, gray or plain. Named by the common name of what the condition checks — the hybrid quality — not by a
/// variant, the option adds the «not below normal» one.
/// </summary>
public sealed class HybridQualityConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // A condition that cannot match an animal of the kind is not offered — the mod is off, or the kind is not a hybrid.
        if (new HybridQualityCondition().WorksForKind(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralHybridQuality.Translate(), () => addCondition(new HybridQualityCondition())));
        }
    }
}
