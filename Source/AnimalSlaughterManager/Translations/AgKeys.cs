namespace ASM;

/// <summary>
/// The translation keys of the measurement of the slaughter signal that the Animal Genetics integration brings with its
/// source (<c>GeneticTraitSlaughterSignals.GeneticTraitsMeasurement</c>): the label and the tooltip of its slider in the
/// settings window. Read by the integration alone; the core's code never names them — it takes the keys from the measurement.
/// </summary>
public static class AgKeys
{
    public const string GeneticTraitSignalWeightLabel = "ASM.AgSettingSignalWeight";
    public const string GeneticTraitSignalWeightLabelDesc = "ASM.AgSettingSignalWeightDesc";
}
