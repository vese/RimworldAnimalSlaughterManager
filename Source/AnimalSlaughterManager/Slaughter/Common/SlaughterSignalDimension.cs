namespace ASM;

/// <summary>
/// The dimension of the slaughter tie-breaker signal that a source measures (Specs/slaughter-list.md, «Сигнал
/// животного», «Веса измерений в настройках мода»): the core takes the weight of the dimension from the mod's
/// settings (<c>SlaughterSignalWeightsHelper</c>). The diseases are measured by the core alone; a source that
/// names no dimension of the mod — a third-party one — is <see cref="Other"/>, at the default weight.
/// </summary>
public enum SlaughterSignalDimension
{
    /// <summary>The traits of Animal Traits System («Значение черт Animal Traits System»).</summary>
    Traits = 0,

    /// <summary>The genetic traits of Animal Genetics («Сигналы по генетическим чертам»).</summary>
    GeneticTraits = 1,

    /// <summary>The diseases, −1 or 0 by the vanilla criterion («Значение болезней»): the core's own measurement.</summary>
    Diseases = 2,

    /// <summary>A source that named none of the dimensions of the mod: it goes at the default weight.</summary>
    Other = 3,
}
