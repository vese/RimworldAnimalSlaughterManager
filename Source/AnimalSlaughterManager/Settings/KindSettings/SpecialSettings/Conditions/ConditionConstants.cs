namespace ASM;

/// <summary>What a condition of the special lists takes unless it narrows it.</summary>
public static class ConditionConstants
{
    public const string MissingLabel = "?";

    /// <summary>
    /// Every age group, the widest first: what a condition takes unless it narrows it. The first of the list is what a
    /// rule takes when its age group is not on the list (ConditionSpecialRule.FitScope).
    /// </summary>
    public static readonly AgeScope[] AnyAgeScope = [AgeScope.Both, AgeScope.Adult, AgeScope.Young];

    /// <summary>Every sex, the widest first — see AnyAgeScope.</summary>
    public static readonly GenderScope[] AnyGenderScope = [GenderScope.Any, GenderScope.Male, GenderScope.Female];
}
