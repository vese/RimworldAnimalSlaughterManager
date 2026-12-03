using System.Linq;

namespace ASM;

/// <summary>
/// The converter of a Settings preset model for a file-format version, resolved through ServiceRegistry by the
/// version's converter interface. A new version adds its interface, its converters and one case here.
/// </summary>
internal static class PresetConverterFactory
{
    public static IPresetConverter<TModel>? GetConverter<TModel>(int version) where TModel : BasePreset => version switch
    {
        1 => ServiceRegistry.GetServices<IV1PresetConverter<TModel>>().FirstOrDefault(),
        2 => ServiceRegistry.GetServices<IV2PresetConverter<TModel>>().FirstOrDefault(),
        _ => null,
    };
}
