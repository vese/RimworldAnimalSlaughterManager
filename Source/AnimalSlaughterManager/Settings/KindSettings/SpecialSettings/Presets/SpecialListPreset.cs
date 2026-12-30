using System.Collections.Generic;

namespace ASM;

/// <summary>A special-rules list as the Settings-side model: the rules of one list (see
/// SpecialListKind) in order.</summary>
public class SpecialListPreset : BasePreset
{
    public required SpecialListKind List { get; init; }

    public List<BaseSpecialRulePreset> Rules { get; init; } = [];
}
