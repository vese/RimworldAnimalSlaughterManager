namespace ASM;

/// <summary>
/// One of the buckets a kind's rule lists and age directions are kept by: adult males, young males, adult females,
/// young females — and, for a kind without sexes (KindSexHelper.IsSexless), the kind's own two, its adults and young. Those
/// are buckets of their own, not the females': a kind without sexes has the two alone, and its males' and females'
/// buckets are not used; a kind with sexes has the four.
/// </summary>
public enum RuleBucket
{
    AdultMale,
    YoungMale,
    AdultFemale,
    YoungFemale,
    AdultSexless,
    YoungSexless
}
