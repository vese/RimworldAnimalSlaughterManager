using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The defs that have conditions of their own already — an integration gives its conditions from the traits of
/// its mod —: the submenus the mod builds over hediff defs for the special lists leave them out; its own option
/// offers them, through IConditionOptionsSource.
/// </summary>
public interface IConditionDefsSource
{
    IEnumerable<HediffDef> Defs { get; }
}
