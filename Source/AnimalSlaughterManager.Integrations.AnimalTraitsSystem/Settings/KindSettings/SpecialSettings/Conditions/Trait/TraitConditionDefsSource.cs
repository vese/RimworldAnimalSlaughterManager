using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The ATS traits — the defs the integration's conditions are made of; the mod's submenu over hediff
/// defs leaves them out and the integration offers them itself.</summary>
public sealed class TraitConditionDefsSource : IConditionDefsSource
{
    public IEnumerable<HediffDef> Defs => AtsApi.KnownTraitDefs;
}
