using System.Collections.Generic;

namespace ASM;

/// <summary>A special-rules list as the Settings-side model: the rules of one list (see
/// SpecialListKind) in order.</summary>
public class SpecialListPreset : BasePreset
{
    public SpecialListKind List { get; set; }

    public List<BaseSpecialRulePreset> Rules { get; set; } = [];
}
