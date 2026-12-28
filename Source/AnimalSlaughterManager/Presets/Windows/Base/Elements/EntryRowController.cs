using System;
using Verse;

namespace ASM;

/// <summary>The row's policy from the browser: the marks and gating, the load (asked first), overwrite and delete actions.</summary>
internal sealed class EntryRowController(
    Func<PresetEntry, string?> getMark,
    Func<PresetEntry, string?> getTip,
    Func<PresetEntry, bool> canOverwrite,
    Func<PresetEntry, bool> canDelete,
    Func<PresetEntry, string> getConfirmDeleteText,
    Action<PresetEntry> load,
    Action<PresetEntry> overwrite,
    Action<PresetEntry> delete,
    TaggedString targetLabel,
    float markColumnWidth)
{
    public Func<PresetEntry, string?> GetMark => getMark;
    public Func<PresetEntry, string?> GetTip => getTip;
    public Func<PresetEntry, bool> CanOverwrite => canOverwrite;
    public Func<PresetEntry, bool> CanDelete => canDelete;
    public Func<PresetEntry, string> GetConfirmDeleteText => getConfirmDeleteText;

    /// <summary>The row's Load: asks first — only the confirming applies the preset.</summary>
    public Action<PresetEntry> Load => load;
    public Action<PresetEntry> Overwrite => overwrite;
    public Action<PresetEntry> Delete => delete;
    public TaggedString TargetLabel => targetLabel;
    public float MarkColumnWidth => markColumnWidth;
}
