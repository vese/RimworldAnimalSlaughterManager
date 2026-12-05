using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The defs an integration gives its own rules from — the traits of a mod, say. The menus the mod builds over hediff
/// defs leave them out: the integration offers them itself, through IRuleOptionsSource.
/// </summary>
public interface IRuleDefsSource
{
    IEnumerable<HediffDef> Defs { get; }
}
