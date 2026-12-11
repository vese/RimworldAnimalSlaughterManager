namespace ASM;

/// <summary>The V2 file conversion of the condition by one hediff that is not a disease.</summary>
public class V2HediffConditionConverter : V2ConditionConverter<HediffConditionPreset, V2HediffConditionPreset>
{
    protected override V2HediffConditionPreset ToFileModel(HediffConditionPreset dto) => new() { Has = dto.Has, Hediff = dto.Hediff };

    protected override HediffConditionPreset ToDto(V2HediffConditionPreset file) => new() { Has = file.Has, Hediff = file.Hediff };
}
