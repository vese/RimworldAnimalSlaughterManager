namespace ASM;

/// <summary>
/// The version-2 conversion of one condition of the special lists: the Settings DTO and its V2 file model. One
/// converter per condition kind, registered in ServiceRegistry; resolved by the DTO type when writing and by the file
/// model type when reading. The V2 models are the frozen file format: when a DTO changes, its converter adapts, the
/// file does not.
/// </summary>
public interface IV2ConditionConverter : IRulePresetConverter
{
    /// <summary>The condition's DTO as the file model.</summary>
    V2ConditionPreset ToFile(SpecialListConditionPreset dto);

    /// <summary>The condition's DTO from the file model.</summary>
    SpecialListConditionPreset ToModel(V2ConditionPreset file);
}
