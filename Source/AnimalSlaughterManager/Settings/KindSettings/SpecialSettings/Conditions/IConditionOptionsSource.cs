using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Contributes options to the add-condition menu of the special lists; every option applies its condition through the
/// addCondition callback. One option per condition: it adds the «has» variant, the other variants are reached by
/// clicking the condition's label in the row. The option of a condition with a «has» and a «has not» variant is
/// named by both (ConditionMenuLabelHelper), so that the other one is seen before the condition is added. The menu
/// is assembled from all registered sources — no single place knows the full condition list.
/// </summary>
public interface IConditionOptionsSource
{
    void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition);
}
