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
/// newest-first and filter by name and by the scope toggles. The preset folders are read
/// when the window opens and after a save, an overwrite, a delete or an apply (ReloadEntries);
/// a frame only sorts and filters what was read.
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

    // The presets of each offered scope as last read from the folders — by ReloadEntries, never by a frame.
    private readonly Dictionary<PresetScope, List<PresetEntry>> entries = [];

    // The question of a Load this window asked last — open, or already closed by the answer; null = none was asked.
    // It leaves with the window (PreClose); a repeated Close there does nothing.
    private Dialog_MessageBox? loadQuestion;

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
        field ??= new(GetRowMark, GetRowTip, CanOverwrite, CanDelete, GetConfirmDeleteText, AskLoad, OverwriteEntry, DeleteEntry,
            MarkColumnWidth);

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

        // Opening is the first read of the preset folders.
        ReloadEntries();
    }

    /// <summary>The presets of one offered scope as they are in the folders now. The window reads them in
    /// <see cref="ReloadEntries"/> only.</summary>
    protected virtual List<PresetEntry> ListPresets(PresetScope scope) => PresetRepository.ListPresets(scope);

    /// <summary>Reads the preset folders of every offered scope — the window's only reads of them: at opening and
    /// after a save, an overwrite, a delete or an apply. A frame takes what was read here (Gather) and only sorts
    /// and filters it.</summary>
    private void ReloadEntries()
    {
        foreach (var scope in OfferedScopes)
        {
            entries[scope] = ListPresets(scope);
        }
    }

    /// <summary>Saves the target under the name. The base clears the name field and reports.</summary>
    protected abstract void Save(string name);

    /// <summary>Applies the preset; false = the preset had no usable slice for this target.</summary>
    protected abstract bool Apply(PresetEntry entry);

    /// <summary>The rows of the choice of the load source for a preset — what the Load takes from it, by the window the
    /// question is asked in: a preset of a broader scope (its slice of the window's target) and a preset of the window's
    /// own scope where the question shows what it holds (a Kind preset in the window
    /// of a kind, a list preset in a list's window, a SpecialList or Kind preset in a special list's window; the window of
    /// all settings asks every preset, its own scope included). Null = no choice: nothing to read, no kind with a name,
    /// or nothing to show from the preset. The question asks with the list when there are any.</summary>
    protected virtual PresetLoadChoice? GetLoadChoice(PresetEntry entry) => null;

    /// <summary>The scope of the window's own presets — the narrowest the window edits.</summary>
    protected PresetScope OwnScope => OfferedScopes.Max();

    /// <summary>Whether the Load takes the preset whole, with the game's plain question, where the choice gives no rows
    /// (GetLoadChoice is null): by default a preset of the window's own scope — the window then asks even when the
    /// preset has no slice to load, and the confirming reports that; a window may say no for all its presets, as a
    /// special list's window does: every preset of it is loaded through the choice, and a preset with nothing to show
    /// has nothing to load. A preset that is not taken whole is loaded through the choice of its source; with nothing to
    /// choose there is nothing to load, and it is not asked about (AskLoad).</summary>
    protected virtual bool IsOwnLoad(PresetEntry entry) => entry.scope == OwnScope;

    /// <summary>Applies the preset's slice of the chosen source; false = the preset had no usable slice there. The base
    /// applies the preset whole: a window of the broadest scope needs no source.</summary>
    protected virtual bool ApplyFrom(PresetEntry entry, PresetLoadSource source) => Apply(entry);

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

    /// <summary>The load-confirmation message for the entry: names the preset and what its confirming replaces.</summary>
    protected virtual TaggedString GetConfirmLoadText(PresetEntry entry) =>
        ASMKeys.ConfirmLoadPreset.Translate(entry.name, ASMKeys.LoadTargetKind.Translate(targetLabel));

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

        SaveRow.Draw(inRect.x, inRect.yMax - RowHeight, inRect.width, HasData, SaveAndReload, ref nameBuffer);

        Text.Font = font;
    }

    /// <summary>Saves the target under the name and reads the folders again: the saved preset is in the list at
    /// once.</summary>
    private void SaveAndReload(string name)
    {
        Save(name);
        ReloadEntries();
    }

    private void OverwriteEntry(PresetEntry e)
    {
        SaveAndReload(e.name);
        Messages.Message(string.Format(ASMKeys.PresetOverwritten.Translate(), e.name), MessageTypeDefOf.TaskCompletion, false);
    }

    /// <summary>Applies the preset — the slice of the source when the Load chose one —, then reads the folders again —
    /// an apply is one of the moments the list is re-read. False = the preset had no usable slice for this target.</summary>
    private bool ApplyAndReload(PresetEntry entry, PresetLoadSource? source)
    {
        var applied = source == null ? Apply(entry) : ApplyFrom(entry, source);

        ReloadEntries();

        return applied;
    }

    /// <summary>The row's Load, as the row's other questions (overwrite, delete): asks first — the game's message box
    /// with «Load» and «No» — and only the confirming loads the preset. A refusal — «No», Esc, the cross — changes
    /// nothing: the preset is not applied, the folders are not read again, nothing is reported. Enter does nothing,
    /// as the game's decision boxes without an action of their own. A preset the choice gives rows for (GetLoadChoice)
    /// asks with them — the same box of the game, the list between its text and its buttons; that is how a preset of
    /// a broader scope, a Kind preset in the window of a kind, a list preset in a list's window and every preset of a
    /// special list's window and of the window of all settings are asked. A preset with no rows that is not taken whole
    /// (IsOwnLoad) is not asked about at all — there is nothing to choose and nothing to load, and the Load reports the
    /// no-slice at once.</summary>
    private void AskLoad(PresetEntry entry)
    {
        var text = GetConfirmLoadText(entry);

        // The box of the game with «Load» and «No»; the last argument is Esc's own action — empty, so that Esc closes
        // the question as a refusal, as it closes the game's own confirmations.
        Dialog_MessageBox question;

        if (GetLoadChoice(entry) is { } choice)
        {
            // The source is read when the question is confirmed, not when it is asked: the list is the player's until then.
            question = new Dialog_ConfirmPresetLoad(text, choice, () => LoadEntry(entry, choice.Source));
        }
        else if (!IsOwnLoad(entry))
        {
            // A preset with no rows of the choice that the window does not take whole: no question — the load itself
            // reports the no-slice.
            LoadEntry(entry, null);
            return;
        }
        else
        {
            question = new Dialog_MessageBox(text,
                ASMKeys.LoadPreset.Translate(), () => LoadEntry(entry, null),
                ASMKeys.No.Translate(), null, null, false, null, delegate { })
            { doCloseX = true };
        }

        // The question is the window's while it is up: it leaves with the window (PreClose).
        loadQuestion = question;

        Find.WindowStack.Add(question);
    }

    /// <summary>The question of a Load goes with the window, whichever way the window closes — the player left the map
    /// (MapWindow), the kind's window closed, another preset window opened: its confirming would change a target the
    /// player no longer sees. Without the close sound.</summary>
    public override void PreClose()
    {
        base.PreClose();

        loadQuestion?.Close(doCloseSound: false);
    }

    /// <summary>The confirmed load: applies the preset, reads the folders again and reports — «Preset loaded», or the
    /// no-slice message when the preset had no usable slice for this target. A question that outlived the window
    /// (the window is not on the stack) loads nothing: no target is left that the player sees.</summary>
    private void LoadEntry(PresetEntry entry, PresetLoadSource? source)
    {
        if (!IsOnStack())
        {
            return;
        }

        if (ApplyAndReload(entry, source))
        {
            Messages.Message(string.Format(ASMKeys.PresetLoaded.Translate(), entry.name), MessageTypeDefOf.TaskCompletion, false);
        }
        else
        {
            Messages.Message(ASMKeys.PresetNoSlice.Translate(targetLabel), MessageTypeDefOf.RejectInput, false);
        }
    }

    /// <summary>Whether the window is still on the game's window stack — open; a closed window is not on it. The
    /// stack is asked by its count and indexer, as the mod's windows walk it.</summary>
    private bool IsOnStack()
    {
        var stack = Find.WindowStack;

        for (var i = 0; i < stack.Count; i++)
        {
            if (stack[i] == this)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Deletes the preset and reads the folders again: its row leaves the list at once.</summary>
    private void DeleteEntry(PresetEntry entry)
    {
        PresetRepository.Delete(entry);
        ReloadEntries();
    }

    /// <summary>The rows of one frame: the read entries of the shown scopes that apply to the target, newest-first,
    /// by the name filter. Reads nothing — the folders are read by <see cref="ReloadEntries"/>.</summary>
    private List<PresetEntry> Gather(List<PresetScope> scopes)
    {
        var rows = new List<PresetEntry>();

        foreach (var scope in scopes)
        {
            // A single offered scope has no toggle and always contributes.
            if (scopes.Count == 1 || !scopesState.TryGetValue(scope, out var shown) || shown)
            {
                rows.AddRange(entries[scope].Where(CanApply));
            }
        }

        rows = [.. rows.OrderByDescending(e => e.date).ThenBy(e => e.name)];

        string f = filterBuffer.Trim();

        if (!f.NullOrEmpty())
        {
            rows = [.. rows.Where(e => e.name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)];
        }

        return rows;
    }
}
