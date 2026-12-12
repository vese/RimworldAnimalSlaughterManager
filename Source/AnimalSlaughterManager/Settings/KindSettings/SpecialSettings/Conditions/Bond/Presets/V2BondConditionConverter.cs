namespace ASM;

/// <summary>The V2 file conversion of the bond condition.</summary>
public class V2BondConditionConverter : V2ConditionConverter<BondConditionPreset, V2BondConditionPreset>
{
    protected override V2BondConditionPreset ToFileModel(BondConditionPreset dto) => new() { Has = dto.Has };

    protected override BondConditionPreset ToDto(V2BondConditionPreset file) => new() { Has = file.Has };
}
