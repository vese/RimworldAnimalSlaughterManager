using System;

namespace ASM;

/// <summary>Base of the special-rule converters: the typed conversions, the typeless dispatch done here.</summary>
public abstract class V2SpecialRuleConverter<TDto, TFile> : IV2SpecialRuleConverter
    where TDto : BaseSpecialRulePreset
    where TFile : V2SpecialRulePreset
{
    public Type DtoType => typeof(TDto);

    public Type FileType => typeof(TFile);

    public V2SpecialRulePreset ToFile(BaseSpecialRulePreset dto) => ToFileModel((TDto)dto);

    public BaseSpecialRulePreset ToModel(V2SpecialRulePreset file) => ToDto((TFile)file);

    /// <summary>The file model of the DTO: every file field from the DTO.</summary>
    protected abstract TFile ToFileModel(TDto dto);

    /// <summary>The DTO of the file model: every DTO field from the file, defaults for the fields the file predates.</summary>
    protected abstract TDto ToDto(TFile file);
}
