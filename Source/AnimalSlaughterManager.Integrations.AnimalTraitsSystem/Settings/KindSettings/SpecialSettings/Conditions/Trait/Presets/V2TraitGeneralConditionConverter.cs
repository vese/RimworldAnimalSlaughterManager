namespace ASM;

/// <summary>The V2 file conversion of the general trait condition.</summary>
public class V2TraitGeneralConditionConverter : V2ConditionConverter<TraitGeneralConditionPreset, V2TraitGeneralConditionPreset>
{
    protected override V2TraitGeneralConditionPreset ToFileModel(TraitGeneralConditionPreset dto) => new()
    {
        Has = dto.Has,
        Type = dto.Type,
        Inheritability = dto.Inheritability,
    };

    protected override TraitGeneralConditionPreset ToDto(V2TraitGeneralConditionPreset file) => new()
    {
        Has = file.Has,
        Type = file.Type,
        Inheritability = file.Inheritability,
    };
}
