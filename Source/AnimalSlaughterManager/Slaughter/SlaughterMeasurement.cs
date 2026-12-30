namespace ASM;

/// <summary>
/// One measurement of the slaughter tie-breaker signal of an animal (Specs/slaughter-list.md, «Сигнал животного», «Веса
/// измерений в настройках мода»): what the core keeps the weight of the measurement by in the settings of the mod and the
/// texts of its slider in the settings window. The measurement is brought by the one that measures it — the core its own
/// diseases (<see cref="Diseases"/>), an integration its own, next to its source (<see cref="IPawnSlaughterSignals.Measurement"/>)
/// — and the core works with any of them alike: it knows the measurements of no other mod and tells none from another. A
/// source without a measurement — or one whose measurement fails on the read — is a source of no measurement of the mod:
/// the default weight, no slider.
/// </summary>
public sealed class SlaughterMeasurement
{
    /// <summary>The core's own measurement: the diseases, −1 or 0 by the vanilla criterion («Значение болезней») — always
    /// measured, last among the measurements.</summary>
    public static SlaughterMeasurement Diseases { get; } = new("diseases", ASMKeys.SettingSignalWeightDiseases, ASMKeys.SettingSignalWeightDiseasesDesc, int.MaxValue);

    /// <summary>What the weight of the measurement is kept by in the settings of the mod — in their file too: latin
    /// letters, digits and dots, unique among the measurements; the file writes «<see cref="Id"/>=weight».</summary>
    public string Id { get; }

    /// <summary>The translation key of the label of the measurement's slider in the settings window.</summary>
    public string LabelKey { get; }

    /// <summary>The translation key of the tooltip of the measurement's slider.</summary>
    public string DescriptionKey { get; }

    /// <summary>The place of the measurement among the measurements in the settings window: the less comes first; the
    /// diseases come last.</summary>
    public int Order { get; }

    /// <summary>The weight of the measurement by default, in percent: all the measurements equal — the plain mean.</summary>
    public int Default { get; }

    /// <summary>The least weight of the measurement, in percent: the measurement does not count.</summary>
    public int Min { get; }

    /// <summary>The greatest weight of the measurement, in percent.</summary>
    public int Max { get; }

    public SlaughterMeasurement(string id, string labelKey, string descriptionKey, int order = 0, int defaultWeight = SlaughterSignalWeightsHelper.Default, int minWeight = SlaughterSignalWeightsHelper.Min, int maxWeight = SlaughterSignalWeightsHelper.Max)
    {
        Id = id;
        LabelKey = labelKey;
        DescriptionKey = descriptionKey;
        Order = order;
        Default = defaultWeight;
        Min = minWeight;
        Max = maxWeight;
    }
}
