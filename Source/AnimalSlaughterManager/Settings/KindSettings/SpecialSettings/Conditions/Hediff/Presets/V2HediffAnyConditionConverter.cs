namespace ASM;

/// <summary>The V2 file conversion of the condition by any hediff of a kind — a wound that still heals, a lasting injury, an implant, an infection, a body part that is gone, an addiction.</summary>
public class V2HediffAnyConditionConverter : V2ConditionConverter<HediffAnyConditionPreset, V2HediffAnyConditionPreset>
{
    protected override V2HediffAnyConditionPreset ToFileModel(HediffAnyConditionPreset dto) => new() { Has = dto.Has, Kind = dto.Kind };

    protected override HediffAnyConditionPreset ToDto(V2HediffAnyConditionPreset file) => new() { Has = file.Has, Kind = file.Kind ?? nameof(HediffAnyConditionKind.Injury) };
}
