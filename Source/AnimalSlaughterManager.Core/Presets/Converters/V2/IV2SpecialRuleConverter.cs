using System;

namespace ASM;

/// <summary>
/// The version-2 conversion of one special rule (protection or force-cull): the Settings DTO and its V2 file
/// model. One converter per rule type, registered in ServiceRegistry; resolved by the DTO type when writing and by
/// the file model type when reading. The V2 models are the frozen file format: when a DTO changes, its converter
/// adapts, the file does not.
/// </summary>
public interface IV2SpecialRuleConverter : IRulePresetConverter
{
    /// <summary>The rule's DTO as the file model.</summary>
    V2SpecialRulePreset ToFile(BaseSpecialRulePreset dto);

    /// <summary>The rule's DTO from the file model.</summary>
    BaseSpecialRulePreset ToModel(V2SpecialRulePreset file);
}
