using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Contributes options to the add-condition menu of the special lists; every option applies its condition through the
/// addCondition callback. One option per condition: it adds the «has» variant, the other variants are reached by
/// clicking the condition's label in the row. The option of a general condition — one not bound to a concrete
/// hediff, trainable or trait — is named by the common name of what the condition checks (its own translation
/// key — `ASM.CondGeneral…`; the training level keeps its release key `ASM.CondTrainingLevel`), never by one of
/// its variants nor by both: a variant alone hides the other one, and the two together are a list of variants
/// rather than a name; the options of the submenus by a concrete hediff, trainable or trait keep the name
/// of the variant they add. The menu is assembled from all registered sources — no single place knows the full
/// condition list.
/// </summary>
public interface IConditionOptionsSource
{
    void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition);
}
