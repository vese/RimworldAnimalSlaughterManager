namespace ASM;

/// <summary>The V2 file conversion of the dragon genome condition.</summary>
public class V2DragonGenomeConditionConverter : V2ConditionConverter<DragonGenomeConditionPreset, V2DragonGenomeConditionPreset>
{
    protected override V2DragonGenomeConditionPreset ToFileModel(DragonGenomeConditionPreset dto) => new() { Has = dto.Has };

    protected override DragonGenomeConditionPreset ToDto(V2DragonGenomeConditionPreset file) => new() { Has = file.Has };
}
