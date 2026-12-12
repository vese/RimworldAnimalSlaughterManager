namespace ASM;

/// <summary>The V2 file conversion of the pregnancy condition.</summary>
public class V2PregnancyConditionConverter : V2ConditionConverter<PregnancyConditionPreset, V2PregnancyConditionPreset>
{
    protected override V2PregnancyConditionPreset ToFileModel(PregnancyConditionPreset dto) => new() { Has = dto.Has };

    protected override PregnancyConditionPreset ToDto(V2PregnancyConditionPreset file) => new() { Has = file.Has };
}
