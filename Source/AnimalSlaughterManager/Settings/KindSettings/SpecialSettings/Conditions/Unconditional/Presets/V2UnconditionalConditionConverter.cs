namespace ASM;

/// <summary>The V2 file conversion of the condition without a trait: the type alone, without fields.</summary>
public class V2UnconditionalConditionConverter : V2ConditionConverter<UnconditionalConditionPreset, V2UnconditionalConditionPreset>
{
    protected override V2UnconditionalConditionPreset ToFileModel(UnconditionalConditionPreset dto) => new();

    protected override UnconditionalConditionPreset ToDto(V2UnconditionalConditionPreset file) => new();
}
