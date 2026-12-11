namespace ASM;

/// <summary>The V2 file conversion of the condition by any hediff of a group — an injury, an implant.</summary>
public class V2HediffAnyConditionConverter : V2ConditionConverter<HediffAnyConditionPreset, V2HediffAnyConditionPreset>
{
    protected override V2HediffAnyConditionPreset ToFileModel(HediffAnyConditionPreset dto) => new() { Has = dto.Has, Group = dto.Group };

    protected override HediffAnyConditionPreset ToDto(V2HediffAnyConditionPreset file) => new() { Has = file.Has, Group = file.Group ?? nameof(HediffGroup.Injury) };
}
