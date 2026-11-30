using RimWorld;
using Verse;

namespace ASM;

/// <summary>A column of the trait table: its kind and layout, plus the stat or capacity a
/// modifier column is bound to.</summary>
public sealed class TraitTableColumn(TraitTableColumnKind kind, float width, string header, string key)
{
    public TraitTableColumnKind kind = kind;
    public StatDef? stat;
    public PawnCapacityDef? cap;
    public float width = width;
    public string header = header;
    public string key = key;
}
