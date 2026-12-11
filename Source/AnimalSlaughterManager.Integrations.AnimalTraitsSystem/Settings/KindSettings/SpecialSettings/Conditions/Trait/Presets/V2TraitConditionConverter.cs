namespace ASM;

/// <summary>The V2 file conversion of the condition of one concrete trait.</summary>
public class V2TraitConditionConverter : V2ConditionConverter<TraitConditionPreset, V2TraitConditionPreset>
{
    protected override V2TraitConditionPreset ToFileModel(TraitConditionPreset dto) => new() { Has = dto.Has, Trait = dto.Trait };

    protected override TraitConditionPreset ToDto(V2TraitConditionPreset file) => new() { Has = file.Has, Trait = file.Trait };
}
