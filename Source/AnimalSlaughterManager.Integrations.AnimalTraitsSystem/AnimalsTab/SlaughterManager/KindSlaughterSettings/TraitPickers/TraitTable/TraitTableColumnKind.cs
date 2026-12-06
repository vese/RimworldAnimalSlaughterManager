namespace ASM;

/// <summary>What a column of the trait table shows: the trait's name, its good/bad type, whether ATS passes it to
/// offspring, whether ATS gives it to the kind, or one stat / capacity modifier.</summary>
public enum TraitTableColumnKind
{
    Name,
    Type,
    Inheritability,
    Applicability,
    Stat,
    Cap
}
