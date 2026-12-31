namespace ASM;

/// <summary>The V2 file conversion of the rule by any hediff of a kind — a wound that still heals, a lasting injury, an implant, an infection, a body part that is gone, an addiction.</summary>
public class V2HediffAnyRuleConverter : V2PriorityRuleConverter<HediffAnyRulePreset, V2HediffAnyRulePreset>
{
    protected override V2HediffAnyRulePreset ToFileModel(HediffAnyRulePreset dto) => new() { Has = dto.Has, Kind = dto.Kind };

    protected override HediffAnyRulePreset ToDto(V2HediffAnyRulePreset file) => new() { Has = file.Has, Kind = file.Kind ?? nameof(HediffAnyKind.Injury) };
}
