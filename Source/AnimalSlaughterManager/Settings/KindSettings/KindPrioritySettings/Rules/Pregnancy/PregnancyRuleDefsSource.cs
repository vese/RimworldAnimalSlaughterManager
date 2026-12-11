using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The hediffs the pregnancy rule is about: the pregnancy itself. The submenus the mod builds over hediff defs
/// leave them out — the pregnancy has its option of its own, with the age and sex it allows.
/// </summary>
public sealed class PregnancyRuleDefsSource : IRuleDefsSource
{
    public IEnumerable<HediffDef> Defs => [.. HediffMenuDefs.All.Where(hediff => hediff.hediffClass != null && typeof(Hediff_Pregnant).IsAssignableFrom(hediff.hediffClass))];
}
