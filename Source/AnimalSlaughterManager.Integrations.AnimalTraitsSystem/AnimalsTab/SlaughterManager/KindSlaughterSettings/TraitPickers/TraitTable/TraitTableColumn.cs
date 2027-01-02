using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// A column of the trait table: what it shows and how wide it is. Name, Type, Inheritability and Applicability are
/// fixed; a Stat or Cap column is bound to one stat or capacity and takes its label and defName.
/// </summary>
public sealed class TraitTableColumn
{
    public const float NameWidth = 280f;
    public const float TypeWidth = 70f;
    public const float InheritabilityWidth = 120f;
    public const float ApplicabilityWidth = 110f;
    public const float ModifierWidth = 90f;

    public TraitTableColumnKind Kind { get; }
    public float Width { get; }
    public string Header { get; }
    public string Key { get; }
    public StatDef? Stat { get; }
    public PawnCapacityDef? Cap { get; }

    private TraitTableColumn(TraitTableColumnKind kind, float width, string header, string key, StatDef? stat = null, PawnCapacityDef? cap = null)
    {
        Kind = kind;
        Width = width;
        Header = header;
        Key = key;
        Stat = stat;
        Cap = cap;
    }

    public static TraitTableColumn Name() => new(TraitTableColumnKind.Name, NameWidth, ATSKeys.Trait.Translate(), "name"); // naming-check: ok имя существующее, менялся только класс ключа перевода

    public static TraitTableColumn Type() => new(TraitTableColumnKind.Type, TypeWidth, ATSKeys.TypeCol.Translate(), "type"); // naming-check: ok имя существующее, менялся только класс ключа перевода

    public static TraitTableColumn Inheritability() => new(TraitTableColumnKind.Inheritability, InheritabilityWidth, ATSKeys.InheritabilityCol.Translate(), "inheritability"); // naming-check: ok имя существующее, менялся только класс ключа перевода

    public static TraitTableColumn Applicability() => new(TraitTableColumnKind.Applicability, ApplicabilityWidth, ATSKeys.ApplicabilityCol.Translate(), "applicability"); // naming-check: ok имя существующее, менялся только класс ключа перевода

    public static TraitTableColumn ForStat(StatDef stat) => new(TraitTableColumnKind.Stat, ModifierWidth, stat.LabelCap, stat.defName, stat);

    public static TraitTableColumn ForCap(PawnCapacityDef cap) => new(TraitTableColumnKind.Cap, ModifierWidth, cap.LabelCap, cap.defName, cap: cap);
}
