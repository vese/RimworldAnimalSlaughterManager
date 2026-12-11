using System.Linq;

namespace ASM;

/// <summary>The V2 file conversion of the composite condition — its conditions through their own converters.</summary>
public class V2CompositeConditionConverter : V2ConditionConverter<CompositeConditionPreset, V2CompositeConditionPreset>
{
    protected override V2CompositeConditionPreset ToFileModel(CompositeConditionPreset dto) => new()
    {
        Mode = dto.Mode,
        Conditions = [.. dto.Conditions.Select(V2RuleConversion.ToFile).OfType<V2ConditionPreset>()]
    };

    // An absent or unknown name of the file leaves the mode it was left with: all.
    protected override CompositeConditionPreset ToDto(V2CompositeConditionPreset file) => new()
    {
        Mode = file.Mode ?? nameof(CompositeMode.All),
        Conditions = [.. (file.Conditions ?? []).Select(V2RuleConversion.ToCondition).OfType<SpecialListConditionPreset>()]
    };
}
