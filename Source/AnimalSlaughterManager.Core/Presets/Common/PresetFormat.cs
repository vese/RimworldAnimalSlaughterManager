namespace ASM;

public static class PresetFormat
{
    /// <summary>
    /// The current file format. Files of the released mod (main) are the older root-element formats, read through
    /// Legacy. Bump when a model changes and add the matching converter.
    /// </summary>
    public const int CurrentVersion = 2;
}
