namespace ASM;

/// <summary>The V2 file conversion of the concrete-trait priority rule.</summary>
public class V2PriorityTraitRuleConverter : V2PriorityRuleConverter<PriorityTraitRulePreset, V2PriorityTraitRulePreset>
{
    protected override V2PriorityTraitRulePreset ToFileModel(PriorityTraitRulePreset dto) => new() { Has = dto.Has, Trait = dto.Trait };

    protected override PriorityTraitRulePreset ToDto(V2PriorityTraitRulePreset file) => new() { Has = file.Has, Trait = file.Trait };
}
