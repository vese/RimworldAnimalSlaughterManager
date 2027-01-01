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

    /// <summary>Whether the string is an identifier by the contract of <see cref="Id"/>: not empty, latin letters, digits
    /// and dots only. The line of the file is read apart by «;» and «=», so any other letter in an identifier loses the
    /// weight of its measurement in silence or ties it to a foreign one; one check guards every read and every write of a
    /// weight — a measurement with an identifier off the contract is no measurement of the mod.</summary>
    public static bool IsValidId(string? id)
    {
        if (id == null || id.Length == 0)
        {
            return false;
        }

        foreach (char c in id)
        {
            bool byContract = c == '.' || (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

            if (!byContract)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The translation key of the label of the measurement's slider in the settings window.</summary>
    public string LabelKey { get; }

    /// <summary>The translation key of the tooltip of the measurement's slider.</summary>
    public string DescriptionKey { get; }

    /// <summary>The place of the measurement among the measurements in the settings window: the less comes first; the
    /// diseases come last.</summary>
    public int Order { get; }

    public SlaughterMeasurement(string id, string labelKey, string descriptionKey, int order = 0)
    {
        Id = id;
        LabelKey = labelKey;
        DescriptionKey = descriptionKey;
        Order = order;
    }
}
