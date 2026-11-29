using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>A row of the trait table: the trait and its modifiers, aggregated across all of its
/// stages.</summary>
public sealed class TraitTableRow(HediffDef def)
{
    public HediffDef def = def;
    public bool isBad = def.isBad;
    public Dictionary<StatDef, float> statValues = new Dictionary<StatDef, float>();
    public Dictionary<StatDef, string> statStrings = new Dictionary<StatDef, string>();
    public Dictionary<PawnCapacityDef, float> capValues = new Dictionary<PawnCapacityDef, float>();
    public Dictionary<PawnCapacityDef, string> capStrings = new Dictionary<PawnCapacityDef, string>();
}
