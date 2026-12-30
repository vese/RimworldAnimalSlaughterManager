namespace ASM;

/// <summary>
/// The translation keys of the measurement of the slaughter signal that the Animal Traits System integration brings with
/// its source (<c>TraitSlaughterSignals.TraitsMeasurement</c>): the label and the tooltip of its slider in the settings
/// window. Read by the integration alone; the core's code never names them — it takes the keys from the measurement.
/// </summary>
public static class AtsKeys
{
    public const string TraitSignalWeightLabel = "ASM.AtsSettingSignalWeight";
    public const string TraitSignalWeightLabelDesc = "ASM.AtsSettingSignalWeightDesc";
}
