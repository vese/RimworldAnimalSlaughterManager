using System;

namespace ASM;

/// <summary>Base of the conditions' converters: the typed conversions, the typeless dispatch done here.</summary>
public abstract class V2ConditionConverter<TDto, TFile> : IV2ConditionConverter
    where TDto : SpecialListConditionPreset
    where TFile : V2ConditionPreset
{
    public Type DtoType => typeof(TDto);

    public Type FileType => typeof(TFile);

    public V2ConditionPreset ToFile(SpecialListConditionPreset dto) => ToFileModel((TDto)dto);

    public SpecialListConditionPreset ToModel(V2ConditionPreset file) => ToDto((TFile)file);

    /// <summary>The file model of the DTO: every file field from the DTO.</summary>
    protected abstract TFile ToFileModel(TDto dto);

    /// <summary>The DTO of the file model: every DTO field from the file, defaults for the fields the file predates.</summary>
    protected abstract TDto ToDto(TFile file);
}
