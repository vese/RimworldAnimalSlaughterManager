using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The defs that have rules of their own already — an integration gives its rules from the traits of its mod —:
/// the menus the mod builds over hediff defs leave them out, the rule's own option offers them instead.
/// </summary>
public interface IRuleDefsSource
{
    IEnumerable<HediffDef> Defs { get; }
}
