using System.Collections.Generic;

namespace ASM;

/// <summary>
/// The per-kind slice of a preset: the preference and priority models and both special-rules lists. Built and read by
/// KindSettings.ToPreset/FromPreset.
/// </summary>
public class KindPreset : BasePreset
{
    /// <summary>The kind's defName.</summary>
    public string AnimalDefName { get; set; } = null!;

    public PreferenceSettingsPreset Preferences { get; set; } = new();
    public PrioritySettingsPreset Priorities { get; set; } = new();

    /// <summary>What the kind does with its surplus — slaughtered, or released to the wild (surplus-release.md).</summary>
    public SurplusAction SurplusAction { get; set; } = SurplusAction.Slaughter;

    public List<BaseSpecialRulePreset> ProtectRules { get; set; } = [];

    public List<BaseSpecialRulePreset> ForceCullRules { get; set; } = [];
}
