using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The shared preset-browser frame: a search row with scope-type toggles on top, a zebra list
/// of preset rows (load / overwrite / delete, date, a mark column), and a save row pinned to
/// the bottom — the layout of RimWorld's save/load list. A window declares the scopes it
/// offers and lists each shown scope's entries; a single scope hides the toggle strip.
/// Subclasses also provide saving, applying and the row marks. Rows always reserve the same
/// set of columns, so they stay aligned when a button or mark is absent. Entries sort
/// newest-first and filter by name and by the scope toggles.
/// </summary>
public abstract class Dialog_PresetBrowser : MapWindow
{
    // Row heights follow the font, like the settings windows' controls.
    internal static readonly float RowHeight = UIConstants.ButtonHeight + 2f * UIConstants.TextPaddingY;

    // The enum's own values in numeric order (All — the broadest — first).
    private static readonly PresetScope[] ScopeValues = [.. ((PresetScope[])Enum.GetValues(typeof(PresetScope))).OrderByDescending(x => (int)x)];

    private Vector2 scroll;
    private float listHeight = 9999f;
    private string nameBuffer = string.Empty;
    private string filterBuffer = string.Empty;
    private Dictionary<PresetScope, bool> scopesState = [];

    /// <summary>The target the presets apply to (a kind's or bucket's label): the argument the
    /// subclass's title key translates with and the name the no-slice message quotes.</summary>
    protected TaggedString targetLabel;

    public override Vector2 InitialSize => new(820f, 600f);

    /// <summary>The scopes this browser offers (its own scope plus any broader ones it
    /// imports from). One scope — no toggle strip.</summary>
    protected abstract IEnumerable<PresetScope> OfferedScopes { get; }

    /// <summary>True when the target actually has data worth saving (enables the save row).</summary>
    protected abstract bool HasData { get; }

    /// <summary>The folder this window's own presets are stored in — what the open-folder button opens. The own
    /// scope is the narrowest one offered; a list window adds its bucket.</summary>
    protected virtual string PresetsFolder => PresetRepository.GetScopeFolder(OfferedScopes.Max());

    private EntryRowController RowController =>
        field ??= new(GetRowMark, GetRowTip, CanOverwrite, CanDelete, GetConfirmDeleteText, Apply, OverwriteEntry, targetLabel, MarkColumnWidth);

    private const float MarkColumnMinWidth = 80f;

    /// <summary>The width of the rows' mark column: the longest of the marks this window's rows can carry — a mark
    /// that wraps is a mark half lost.</summary>
    protected virtual float MarkColumnWidth => LongestMark(ASMKeys.PresetAllMark.Translate(), ASMKeys.PresetKindMark.Translate());

    protected static float LongestMark(params TaggedString[] marks) =>
        Mathf.Max(MarkColumnMinWidth, marks.Select(mark => Text.CalcSize(mark).x + UIConstants.GapX).Max());

    protected Dialog_PresetBrowser()
    {
        doCloseX = true;
        draggable = true;
        resizeable = true;
    }

    /// <summary>One preset window at a time: the game closes the open windows of the type being added, and a window
    /// of another type closes here the one that is open. The list is walked on a copy — Close removes from the live one.</summary>
    public override void PreOpen()
    {
        base.PreOpen();

        foreach (var window in Find.WindowStack.Windows.OfType<Dialog_PresetBrowser>().ToList())
        {
            window.Close(doCloseSound: false);
        }
    }

    /// <summary>Saves the target under the name. The base clears the name field and reports.</summary>
    protected abstract void Save(string name);

    /// <summary>Applies the preset; false = the preset had no usable slice for this target.</summary>
    protected abstract bool Apply(PresetEntry entry);

    /// <summary>Whether the preset can apply to this window's target at all; the ones that cannot are not
    /// listed.</summary>
    protected virtual bool CanApply(PresetEntry entry) => true;

    /// <summary>Returns the row's mark-column content (cross-scope or cross-bucket mark); null = empty.</summary>
    protected virtual string? GetRowMark(PresetEntry entry) => null;

    /// <summary>Returns the row's tooltip; null = none.</summary>
    protected virtual string? GetRowTip(PresetEntry entry) => null;

    /// <summary>Whether the row carries the Overwrite button.</summary>
    protected virtual bool CanOverwrite(PresetEntry entry) => HasData;

    /// <summary>Whether the row carries the Delete button.</summary>
    protected virtual bool CanDelete(PresetEntry entry) => true;

    /// <summary>The delete-confirmation message for the entry.</summary>
    protected virtual string GetConfirmDeleteText(PresetEntry entry) => string.Format(ASMKeys.ConfirmDelete.Translate(), entry.name);

    public override void DoWindowContents(Rect inRect)
    {
        var font = Text.Font;
        Text.Font = GameFont.Small;

        // As in vanilla's file lists: the content starts at the top edge, no gap under the title.
        var top = inRect.y;
        var scopes = ScopeValues.Where(OfferedScopes.Contains).ToList();

        top = SearchRow.Draw(inRect.x, top, inRect.width, scopes, ref scopesState, ref filterBuffer,
            () => PresetRepository.OpenFolder(PresetsFolder));

        // The preset list fills everything between the search block and the save row; the block ends with the
        // toggles-and-folder row, which needs a clear gap to read as separate from the list.
        var listTop = top + UIConstants.GapY * 2;
        var listBottom = inRect.yMax - RowHeight - UIConstants.GapX;
        PresetList.Draw(inRect.x, listTop, inRect.width, listBottom - listTop, Gather(scopes), filterBuffer, RowController, ref scroll, ref listHeight);

        SaveRow.Draw(inRect.x, inRect.yMax - RowHeight, inRect.width, HasData, Save, ref nameBuffer);

        Text.Font = font;
    }

    private void OverwriteEntry(PresetEntry e)
    {
        Save(e.name);
        Messages.Message(string.Format(ASMKeys.PresetOverwritten.Translate(), e.name), MessageTypeDefOf.TaskCompletion, false);
    }

    private List<PresetEntry> Gather(List<PresetScope> scopes)
    {
        var entries = new List<PresetEntry>();

        foreach (var scope in scopes)
        {
            // A single offered scope has no toggle and always contributes.
            if (scopes.Count == 1 || !scopesState.TryGetValue(scope, out var shown) || shown)
            {
                entries.AddRange(PresetRepository.ListPresets(scope).Where(CanApply));
            }
        }

        entries = [.. entries.OrderByDescending(e => e.date).ThenBy(e => e.name)];

        string f = filterBuffer.Trim();

        if (!f.NullOrEmpty())
        {
            entries = [.. entries.Where(e => e.name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)];
        }

        return entries;
    }
}
