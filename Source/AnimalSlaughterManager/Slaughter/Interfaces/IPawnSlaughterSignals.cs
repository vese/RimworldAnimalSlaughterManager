using Verse;

namespace ASM;

/// <summary>
/// One measurement of the slaughter tie-breaker signal of an animal for the bucket sort: a source gives the animal's
/// value of its measurement, from -1 (cull first) to 1 (cull last); the core counts the animal's signal as the weighted
/// mean of the measurements — every registered source under its measurement and the diseases — by the weights of the mod's
/// settings (Specs/slaughter-list.md, «Сигнал животного», «Веса измерений в настройках мода»). A source without data gives 0.
/// </summary>
public interface IPawnSlaughterSignals
{
    /// <summary>
    /// The source's short name: the log of the cull choice names the source's part of the animal's signal by it.
    /// </summary>
    string Name { get; }

    /// <summary>The measurement the source brings and measures: the core takes its weight from the mod's settings by it
    /// and shows its slider in the settings window while a source names it. The identifier of the measurement is by the
    /// contract of <see cref="SlaughterMeasurement.Id"/>: not empty, latin letters, digits and dots only; a measurement
    /// with an identifier off the contract is no measurement of the mod — the default weight, no slider. A source without
    /// one — <see langword="null"/> — is at the default weight. A source built against the former contract — without this
    /// member — is read as a failed one: no data, 0.</summary>
    SlaughterMeasurement? Measurement { get; }

    /// <summary>The animal's value of the source's measurement, from -1 to 1; 0 when the source has no data for it.</summary>
    float GetSignals(Pawn pawn);
}
