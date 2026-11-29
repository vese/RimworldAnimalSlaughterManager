using Verse;

namespace ASM;

/// <summary>
/// Converts a Settings preset model into the file form of a format version and back; resolved by the model's type and
/// the file's version.
/// </summary>
public interface IPresetConverter<TModel> where TModel : BasePreset
{
    /// <summary>The model in the file form of this version.</summary>
    PresetFile ToFile(TModel model, PresetScope scope, string? bucket = null);

    /// <summary>
    /// The model from the file; null when the file is not one of this model. A version-1 file arrives with Version 1
    /// and its raw text as the content; targetDef is the kind the preset is applied to.
    /// </summary>
    TModel? ToModel(PresetFile file, ThingDef? targetDef = null);
}
