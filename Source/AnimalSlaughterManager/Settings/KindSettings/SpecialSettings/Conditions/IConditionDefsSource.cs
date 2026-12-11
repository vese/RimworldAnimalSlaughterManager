using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The defs an integration gives its own conditions from — the traits of a mod, say. The submenus the mod builds
/// over hediff defs for the special lists leave them out: the integration offers them itself, through
/// IConditionOptionsSource.
/// </summary>
public interface IConditionDefsSource
{
    IEnumerable<HediffDef> Defs { get; }
}
