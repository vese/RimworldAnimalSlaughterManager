using System;

namespace ASM;

/// <summary>Base of the priority-rule converters: the typed conversions, the typeless dispatch done here.</summary>
public abstract class V2PriorityRuleConverter<TDto, TFile> : IV2PriorityRuleConverter
    where TDto : BasePriorityRulePreset
    where TFile : V2RulePreset
{
    public Type DtoType => typeof(TDto);

    public Type FileType => typeof(TFile);

    public V2RulePreset ToFile(BasePriorityRulePreset dto) => ToFileModel((TDto)dto);

    public BasePriorityRulePreset ToModel(V2RulePreset file) => ToDto((TFile)file);

    /// <summary>The file model of the DTO: every file field from the DTO.</summary>
    protected abstract TFile ToFileModel(TDto dto);

    /// <summary>The DTO of the file model: every DTO field from the file, defaults for the fields the file predates.</summary>
    protected abstract TDto ToDto(TFile file);
}
