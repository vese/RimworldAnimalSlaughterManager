using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The hediffs the pregnancy condition is about: the pregnancy itself. The submenus the mod builds over hediff
/// defs for the special lists leave them out — the pregnancy has its option of its own, with the age and sex it
/// allows.
/// </summary>
public sealed class PregnancyConditionDefsSource : IConditionDefsSource
{
    public IEnumerable<HediffDef> Defs => [.. HediffConditionDefs.All.Where(hediff => hediff.hediffClass != null && typeof(Hediff_Pregnant).IsAssignableFrom(hediff.hediffClass))];
}
