using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The ATS traits — the defs the integration's rules are made of; the mod's menus over hediff defs leave them
/// out and the integration offers them itself.</summary>
public sealed class TraitRuleDefsSource : IRuleDefsSource
{
    public IEnumerable<HediffDef> Defs => AtsApi.KnownTraitDefs;
}
