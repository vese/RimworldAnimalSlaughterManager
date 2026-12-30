using System.Collections.Generic;

namespace ASM;

/// <summary>
/// The per-kind slice of a preset: the preference and priority models and both special-rules lists. Built and read by
/// KindSettings.ToPreset/FromPreset.
/// </summary>
public class KindPreset : BasePreset
{
    /// <summary>The kind's defName.</summary>
    public string AnimalDefName { get; init; } = null!;

    public PreferenceSettingsPreset Preferences { get; init; } = new();
    public PrioritySettingsPreset Priorities { get; init; } = new();

    public List<BaseSpecialRulePreset> ProtectRules { get; init; } = [];

    public List<BaseSpecialRulePreset> ForceCullRules { get; init; } = [];
}
