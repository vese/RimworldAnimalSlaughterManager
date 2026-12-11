using System.Linq;

namespace ASM;

/// <summary>The V2 file conversion of the composite rule — its conditions through their own converters.</summary>
public class V2CompositeRuleConverter : V2PriorityRuleConverter<CompositeRulePreset, V2CompositeRulePreset>
{
    protected override V2CompositeRulePreset ToFileModel(CompositeRulePreset dto) => new()
    {
        Mode = dto.Mode,
        Conditions = [.. dto.Conditions.Select(V2RuleConversion.ToFile).OfType<V2RulePreset>()]
    };

    // An absent or unknown name of the file leaves the mode it was left with: all.
    protected override CompositeRulePreset ToDto(V2CompositeRulePreset file) => new()
    {
        Mode = file.Mode ?? nameof(CompositeMode.All),
        Conditions = [.. file.Conditions.Select(V2RuleConversion.ToModel).OfType<BasePriorityRulePreset>()]
    };
}
