// Breaks one line of the preset windows on purpose — the rules «Чтение папок пресетов» and «Подтверждение
// загрузки пресета» of Specs/presets.md and, since ASM-0044 (M29…), its window rules «Скоупы окна», «Метки чужих скоупов»,
// «SpecialList», «Перезапись», «Удаление», «Имя файла», «Вид без пола» и «Нет среза»: a harness that stays green on a broken
// build is no check. The caller backs the
// file up and restores it. A mutation is a literal found once in its file, or a regular expression (it may then span
// lines; the tree is CRLF).
// Since ASM-0010 (M40…) the table breaks the choice of the load source too — the rule «Выбор источника загрузки» of the same
// spec: the repository, the rows, the choice, the question with the rows and the windows that offer it. The mutations whose
// line moved in ASM-0010 (M7, M12–M16, M19, M20) say so in their comment.
// Round 3 of ASM-0010 (31.12.2026): the question carries the list of the preset — M46, M49 and M55 are re-issued for it, M56–M63 are new.
// Round 5 of ASM-0010 (31.12.2026): the full choice of the source — M44, M45, M46 and M57 are re-issued for it, M64–M72 are new; its
// final edits re-issue M43 and M64 — the default stands on a row with rules and the gates read the kind's own buckets — and M73–M78 are new.
// Round 6 of ASM-0010 (01.01.2027): the default in the window of a special list, the row of a foreign rule by the name of its type and the step
// of the rules' rows — M79–M82 are new; the comment of M46 names the mutation re-issued in round 5.
// Round 8 of ASM-0010 (02.01.2027): the question of a Load by the owner's five points — checkboxes, the empty list, the own-scope preset in the
// question. Re-issued in place: M44, M64, M75 and M76 (their comments say why); M83–M91 are new. The guard of Fits (round 7) left with the
// gate of a list's window — the name filter stands in ForKinds alone, under M54, caught by a FAIL line since this round.
// Round 9 of ASM-0010 (02.01.2027): the branches of round 8 that had no mutant (the review r9) — the checkbox switch itself, the filter of the
// switched-on lists, the radio of a kind's row and the checkbox of a kind, the folding at a switch, the lists of the source, the muting by the
// kind of the window, the title, the step and the folding of the own-scope preset, the fields of the slice carried by its copy in the windows of
// a kind and of all settings. M91's comment names the check that catches it in the log; re-issued in place: M45 (the gate by rules left ForSpecialList) and M63 (IsOwnLoad of a special list's window — false for every preset since the round); M92–M109 are new.
//   node mutate-browser.js <worktree> <M1..M109> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const browser = 'Source/AnimalSlaughterManager/Presets/Windows/Base/Dialog_PresetBrowser.cs';
const frame = 'rows.AddRange(entries[scope].Where(CanApply));';
const read = 'entries[scope] = ListPresets(scope);';
// The row's Load: the question it opens, its confirming and its refusals, and the question leaving with the window.
// ASM-0010: the text is taken first and the box is built in either branch of the asking.
const ask = 'question = new Dialog_MessageBox(text,';
// ASM-0010: the load takes the source it is given (null — the whole preset).
const confirming = 'ASMKeys.LoadPreset.Translate(), () => LoadEntry(entry, null),';
const refusing = 'ASMKeys.No.Translate(), null, null, false, null, delegate { })';
const loadedReport = /            Messages\.Message\(string\.Format\(ASMKeys\.PresetLoaded\.Translate\(\), entry\.name\), MessageTypeDefOf\.TaskCompletion, false\);\r?\n/;
const closingQuestion = 'loadQuestion?.Close(doCloseSound: false);';
const safeguard = 'if (!IsOnStack())';

// The files of the window rules (ASM-0044).
const kindBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/Dialog_KindSettingsPresetBrowser.cs';
const priorityBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/KindPriorities/Dialog_KindPrioritiesListPresetBrowser.cs';
const specialBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/Dialog_SpecialSettingsListPresetBrowser.cs';
// Round 8 of ASM-0010: the window of all settings chooses by checkboxes.
const allBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/Dialog_SettingsPresetBrowser.cs';
const entry = 'Source/AnimalSlaughterManager/Presets/Models/PresetEntry.cs';
const saveRow = 'Source/AnimalSlaughterManager/Presets/Windows/Base/Elements/SaveRow.cs';
// The files of the choice of the load source (ASM-0010).
const repository = 'Source/AnimalSlaughterManager/Presets/PresetRepository.cs';
const loadChoice = 'Source/AnimalSlaughterManager/Presets/Windows/Base/PresetLoadChoice.cs';
const loadRow = 'Source/AnimalSlaughterManager/Presets/Windows/Base/PresetLoadRow.cs';
const confirmLoad = 'Source/AnimalSlaughterManager/Presets/Windows/Base/Dialog_ConfirmPresetLoad.cs';

const mutations = {
  // A frame reads the folders itself — the window as it was before the rule.
  M1: [browser, frame, 'rows.AddRange(ListPresets(scope).Where(CanApply));'],
  // The read step reads nothing.
  M2: [browser, read, 'entries[scope] = [];'],
  // The read step stops at the first scope.
  M3: [browser, /entries\[scope\] = ListPresets\(scope\);\r?\n/, 'entries[scope] = ListPresets(scope);\r\n        break;\r\n'],
  // A save does not read the folders again.
  M4: [browser, /        Save\(name\);\r?\n        ReloadEntries\(\);\r?\n/, '        Save(name);\r\n'],
  // An overwrite saves without reading the folders again.
  M5: [browser, 'SaveAndReload(e.name);', 'Save(e.name);'],
  // A delete does not read the folders again.
  M6: [browser, /        PresetRepository\.Delete\(entry\);\r?\n        ReloadEntries\(\);\r?\n/, '        PresetRepository.Delete(entry);\r\n'],
  // An apply does not read the folders again.
  // ASM-0010: with a source the apply goes through ApplyFrom; the read after it is the same step.
  M7: [browser, /var applied = source == null \? Apply\(entry\) : ApplyFrom\(entry, source\);\r?\n\r?\n        ReloadEntries\(\);\r?\n/, 'var applied = source == null ? Apply(entry) : ApplyFrom(entry, source);\r\n'],
  // The oldest preset leads.
  M8: [browser, 'rows = [.. rows.OrderByDescending(e => e.date).ThenBy(e => e.name)];', 'rows = [.. rows.OrderBy(e => e.date).ThenBy(e => e.name)];'],
  // The name filters nothing.
  M9: [browser, 'if (!f.NullOrEmpty())', 'if (f.Length < 0)'],
  // A scope switched off is listed all the same.
  M10: [browser, 'if (scopes.Count == 1 || !scopesState.TryGetValue(scope, out var shown) || shown)', 'if (scopes.Count == 1 || scopesState.TryGetValue(scope, out var shown) || shown)'],
  // A preset that does not apply to the target is listed.
  M11: [browser, frame, 'rows.AddRange(entries[scope]);'],
  // ---- Подтверждение загрузки пресета: the row's Load is asked first.
  // The preset is applied before the answer — and asked about all the same.
  // ASM-0010: the literal moved to the branch without the rows (ask).
  M12: [browser, ask, `LoadEntry(entry, null); ${ask}`],
  // The asking is gone: the row's Load applies the preset at once and opens no question.
  // ASM-0010: the replacement names the load with its source.
  M13: [browser, 'Find.WindowStack.Add(question);', 'LoadEntry(entry, null); if (question == null) Find.WindowStack.Add(question);'],
  // The question carries another text — the delete one.
  // ASM-0010: the text is taken before the box is built.
  M14: [browser, 'var text = GetConfirmLoadText(entry);', 'var text = GetConfirmDeleteText(entry);'],
  // «No» loads the preset.
  // ASM-0010: the replacement names the load with its source.
  M15: [browser, refusing, 'ASMKeys.No.Translate(), () => LoadEntry(entry, null), null, false, null, delegate { })'],
  // Esc loads the preset.
  // ASM-0010: the replacement names the load with its source.
  M16: [browser, refusing, 'ASMKeys.No.Translate(), null, null, false, null, () => LoadEntry(entry, null))'],
  // «No» reads the folders again.
  M17: [browser, refusing, 'ASMKeys.No.Translate(), () => ReloadEntries(), null, false, null, delegate { })'],
  // Esc reports a load.
  M18: [browser, refusing, 'ASMKeys.No.Translate(), null, null, false, null, () => Messages.Message(ASMKeys.PresetLoaded.Translate(), MessageTypeDefOf.TaskCompletion, false))'],
  // «Load» in the question loads nothing.
  // ASM-0010: the literal (confirming) names the load with its source.
  M19: [browser, confirming, 'ASMKeys.LoadPreset.Translate(), () => { },'],
  // A preset without a slice is reported as loaded.
  // ASM-0010: the step takes the source.
  M20: [browser, 'if (ApplyAndReload(entry, source))', 'if (ApplyAndReload(entry, source) || true)'],
  // A loaded preset is not reported.
  M21: [browser, loadedReport, ''],
  // The cross does not close the question.
  M22: [browser, '{ doCloseX = true };', '{ doCloseX = false };'],
  // ---- The question leaves with the window that asked it (the fix round, ASM-0009).
  // The question outlives the window: the window closes, the question stays.
  M23: [browser, /        loadQuestion\?\.Close\(doCloseSound: false\);\r?\n/, ''],
  // The window forgets the question without closing it.
  M24: [browser, closingQuestion, 'loadQuestion = null;'],
  // The question leaves with the window's close sound.
  M25: [browser, closingQuestion, 'loadQuestion?.Close();'],
  // The safeguard is gone: the confirming of a question that outlived the window applies the preset.
  M26: [browser, safeguard, 'if (false)'],
  // The safeguard is upside down: the confirming of an open window applies nothing.
  M27: [browser, safeguard, 'if (IsOnStack())'],
  // The stack is read wrong: any other window on it passes for this one.
  M28: [browser, 'if (stack[i] == this)', 'if (stack[i] != this)'],
  // ---- ASM-0044: the window rules of Specs/presets.md in the real windows (the second block of preset-browser-check).
  // ---- Перезапись: a preset of another scope or bucket can be overwritten.
  M29: [kindBrowser, 'protected override bool CanOverwrite(PresetEntry entry) => entry.scope == PresetScope.Kind && HasData;', 'protected override bool CanOverwrite(PresetEntry entry) => HasData;'],
  M30: [priorityBrowser, 'entry.scope == PresetScope.PriorityList && entry.bucket == folder && HasData;', 'entry.scope == PresetScope.PriorityList && HasData;'],
  // ---- Удаление: a preset of the context's own scope is not deletable.
  M31: [entry, 'public bool DeletableFrom(PresetScope context) => scope >= context;', 'public bool DeletableFrom(PresetScope context) => scope > context;'],
  // ---- SpecialList: a preset of the other list is listed.
  M32: [specialBrowser, 'protected override bool CanApply(PresetEntry entry) => entry.scope != PresetScope.SpecialList || entry.bucket == SpecialListPresetBuckets.GetBucket(list);', 'protected override bool CanApply(PresetEntry entry) => true;'],
  // ---- Скоупы окна: the window of a kind offers its own scope alone.
  M33: [kindBrowser, 'protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.Kind, PresetScope.All];', 'protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.Kind];'],
  // ---- Метки чужих скоупов: the bucket of a list preset and the scope of an All row are not marked.
  M34: [priorityBrowser, 'return KindPrioritySettings.GetTitle(kind, other);', 'return null;'],
  M35: [kindBrowser, /    protected override string\? GetRowMark\(PresetEntry entry\) =>\r?\n        entry\.scope == PresetScope\.All \? ASMKeys\.PresetAllMark\.Translate\(\) : null;\r?\n/, '    protected override string? GetRowMark(PresetEntry entry) => null;\r\n'],
  // ---- Имя файла: the characters of the game's list stay in the name.
  M36: [saveRow, 'if (invalidNameChars.Contains(c))', 'if (false)'],
  // ---- Перезапись: the overwrite is not reported.
  M37: [browser, /        Messages\.Message\(string\.Format\(ASMKeys\.PresetOverwritten\.Translate\(\), e\.name\), MessageTypeDefOf\.TaskCompletion, false\);\r?\n/, ''],
  // ---- Вид без пола: the title of the list window of a kind without a sex names a bucket of a kind with a sex.
  M38: [priorityBrowser, 'targetLabel = KindPrioritySettings.GetTitle(kind, bucket);', 'targetLabel = ASMKeys.AdultMales.Translate();'],
  // ---- Нет среза: a preset without a slice is applied all the same.
  M39: [kindBrowser, /        if \(kd == null\)\r?\n        \{\r?\n            return false;\r?\n        \}\r?\n/, ''],
  // ---- ASM-0010: the choice of the load source — the rule «Выбор источника загрузки» of Specs/presets.md, in the harness's third block.
  // ---- The repository ignores the chosen kind: an All preset gives the target's own slice.
  M40: [repository, 'k.AnimalDefName == (sourceDefName ?? targetDef.defName)', 'k.AnimalDefName == targetDef.defName'],
  // ---- «Load» of the question with the rows loads the whole preset, not the chosen source.
  M41: [browser, '() => LoadEntry(entry, choice.Source)', '() => LoadEntry(entry, null)'],
  // ---- The target's own kind is not chosen by default.
  M42: [loadChoice, 'return own >= 0 ? own : 0;', 'return 0;'],
  // ---- The window's own bucket is not chosen by default.
  // Round 5, the final edits: the default takes the own bucket only while it holds rules — the kind's first bucket with
  // rules otherwise (the empty rows stand on last); caught by the checks «своя корзина окна пуста…» and «окно списка другой корзины…» of preset-browser-check.
  M43: [loadChoice, 'if (ownBucket >= 0 && kind.Priorities.GetBucket(bucket).Count > 0)', 'if (false)'],
  // ---- Buckets without rules are offered. Round 8 of ASM-0010 re-issues M44: the list of every window but a special list's one is built from
  // the kind's own buckets — the mutant gives the six of no kind.
  M44: [loadChoice, 'List<RuleBucket> buckets = [.. KindPrioritySettings.GetBuckets(def)];', 'List<RuleBucket> buckets = [.. KindPrioritySettings.GetBuckets(null)];'],
  // ---- The gate by rules is back in the window of a special list: a preset without a single non-empty list of this type is not asked — re-issued in round 9 (its line left with the gate; caught by the check «окно особого списка, ни у одного вида пресета правил этого типа нет — …»).
  M45: [loadChoice, 'preset is null ? null : ForKinds(preset.Kinds, target, Mode.SpecialList, list: list)', 'preset is null || !preset.Kinds.Any(slice => GetList(slice, list) is { Count: > 0 }) ? null : ForKinds(preset.Kinds, target, Mode.SpecialList, list: list)'],
  // ---- Round 5: the guard IsChoosable is gone in Select — a row without a source (a kind's row in a list window) is chosen,
  // and Source throws KeyNotFoundException; caught by that exception in the check «строка вида кнопки не имеет — её выбор ничего не
  // меняет» of preset-browser-check — the harness stops red on it, not by a FAIL line.
  M46: [loadChoice, 'if (!row.IsChoosable || row == Chosen)', 'if (row == Chosen)'],
  // ---- «Load» in the question with the rows loads nothing.
  M47: [confirmLoad, 'ASMKeys.LoadPreset.Translate(), confirmed,', 'ASMKeys.LoadPreset.Translate(), null,'],
  // ---- The cross does not close the question with the rows.
  M48: [confirmLoad, 'doCloseX = true;', 'doCloseX = false;'],
  // ---- The window is not the size of the game's box.
  M49: [confirmLoad, 'base.InitialSize;', 'new Vector2(640f, 300f);'],
  // ---- The window of a kind offers no choice for an All preset.
  M50: [kindBrowser, 'entry.scope == PresetScope.All ? PresetLoadChoice.ForKind(', 'false ? PresetLoadChoice.ForKind('],
  // ---- The window of a list offers no choice for a Kind preset.
  M51: [priorityBrowser, 'PresetScope.Kind ? PresetLoadChoice.ForPriorityListOfKind(', 'PresetScope.Kind && false ? PresetLoadChoice.ForPriorityListOfKind('],
  // ---- The window of a list offers no choice for an All preset.
  M52: [priorityBrowser, 'PresetScope.All ? PresetLoadChoice.ForPriorityList(', 'PresetScope.All && false ? PresetLoadChoice.ForPriorityList('],
  // ---- The window of a special list offers no choice for an All preset.
  M53: [specialBrowser, 'entry.scope == PresetScope.All ? PresetLoadChoice.ForSpecialList(', 'false ? PresetLoadChoice.ForSpecialList('],
  // ---- Slices of an All preset that name no kind are offered all the same (an empty label and option).
  M54: [loadChoice, '.Where(slice => HasKindName(slice.AnimalDefName))', ''],
  // ---- A folded kind's row does not unfold.
  M55: [loadChoice, 'row.IsExpanded = !row.IsExpanded;', 'row.IsExpanded = false;'],
  // ---- The buckets of a folded kind stay in the list.
  M56: [loadChoice, 'if (kind.IsExpanded)', 'if (true)'],
  // ---- A kind's name says nothing of its non-empty buckets.
  M57: [loadChoice, 'Translate(GetKindLabel(name), buckets.Count(option => kinds[i].Priorities.GetBucket(option).Count > 0))', 'Translate(GetKindLabel(name), 0)'],
  // ---- Every kind's row stands open however many kinds there are.
  M58: [loadChoice, 'this.kinds.Count <= FewKinds || kind == chosenKind', 'true || kind == chosenKind'],
  // ---- The chosen row's button is not on.
  M59: [loadChoice, 'row.IsChosen = true;', 'row.IsChosen = false;'],
  // ---- The row that was chosen keeps its button on.
  M60: [loadChoice, 'Chosen!.IsChosen = false;', ''],
  // ---- A broader preset with nothing to take from it is asked about all the same.
  M61: [browser, 'else if (!IsOwnLoad(entry))', 'else if (false)'],
  // ---- The list runs under the buttons.
  M62: [confirmLoad, 'inRect.yMax - ButtonHeight - RowsGap - top', 'inRect.yMax - top'],
  // ---- The window of a special list takes a preset with no rows of the choice whole, with the game's plain box — the old IsOwnLoad; re-issued in round 9 for the window's IsOwnLoad (false for every preset) — caught by the check «All, где записей без имени вида только и есть, — …».
  M63: [specialBrowser, 'protected override bool IsOwnLoad(PresetEntry entry) => false;', 'protected override bool IsOwnLoad(PresetEntry entry) => entry.scope != PresetScope.All;'],
  // ---- A list window asks about a preset with nothing to take from it.
  // Round 5, the final edits: the gate reads the kind's own buckets (Fits) — the kinds' bucket sets differ. Round 8 of ASM-0010 re-issues M64:
  // the gate by rules is gone (a preset without a single non-empty list is asked all the same, the owner's point 2) — the mutant brings it
  // back — caught by the checks «окно списка, пресет Kind без единого непустого списка…» and «All, где во всех списках нужного типа нет правил…».
  M64: [loadChoice, 'preset is null ? null : ForKinds(preset.Kinds, target, Mode.Bucket, bucket: bucket)', 'preset is null || !preset.Kinds.Any(slice => slice.Priorities.GetBucket(bucket).Count > 0) ? null : ForKinds(preset.Kinds, target, Mode.Bucket, bucket: bucket)'],
  // ---- An empty list is not marked.
  M65: [loadChoice, 'rules.Count == 0 ? ASMKeys.LoadSourceEmptyList.Translate(title)', 'false ? ASMKeys.LoadSourceEmptyList.Translate(title)'],
  // ---- The rules of a list are not in the question.
  M66: [loadChoice, 'rows.AddRange(row.Rows);', ''],
  // ---- A rule that does not fit the window's bucket is not muted.
  M67: [loadChoice, 'windowBucket is not { } window || rule.HasNullDef || !rule.IsSuitableFor(window) || !rule.WorksForKind(target)', 'false'],
  // ---- An empty bucket chosen in the question reports the no-slice.
  M68: [priorityBrowser, 'source.Bucket != null', 'false'],
  // ---- The empty slice of an explicitly chosen bucket is not read.
  M69: [repository, 'rules.Count > 0 || allowEmpty', 'rules.Count > 0'],
  // ---- The empty list of the chosen kind reports the no-slice.
  M70: [specialBrowser, 'applyList(entry, source.KindDefName, true)', 'applyList(entry, source.KindDefName, false)'],
  // ---- A rule of a special list that cannot work for the kind's animals is not muted.
  M71: [loadChoice, 'rule.HasNullDef || !rule.WorksForKind(target)', 'false'],
  // ---- The empty list of the chosen kind is not read in the repository.
  M72: [repository, 'rules is { Count: 0 } && allowEmpty', 'false'],
  // ---- Round 5, the final edits: the branches the full choice grew.
  // ---- An empty list of a special list's kind is not marked.
  M73: [loadChoice, 'rules.Count == 0 ? ASMKeys.LoadSourceEmptyList.Translate(GetKindLabel(name))', 'rules.Count < 0 ? ASMKeys.LoadSourceEmptyList.Translate(GetKindLabel(name))'],
  // ---- A special list's kind row does not fold over its rules.
  M74: [loadChoice, 'kindRow.IsFoldable = rules.Count > 0;', 'kindRow.IsFoldable = false;'],
  // ---- The question of a special list offers only the kinds with rules of its type, not every kind of the preset — caught by the check «окно особого списка, All — все виды пресета по имени…» of preset-browser-check. Round 8 of ASM-0010 re-issues M75: the call names the mode now.
  M75: [loadChoice, 'ForKinds(preset.Kinds, target, Mode.SpecialList, list: list)', 'ForKinds(preset.Kinds.Where(slice => GetList(slice, list).Count > 0), target, Mode.SpecialList, list: list)'],
  // ---- Round 8 of ASM-0010 re-issues M76: the guard of Fits went with the gate (the name filter stands in ForKinds, M54); now — a kind of the
  // window of all settings stands switched off at the asking — caught by the check «окно всех настроек, All — …» of preset-browser-check.
  M76: [loadChoice, 'kindRow2.IsChecked = true;', 'kindRow2.IsChecked = false;'],
  // ---- The buckets of a kind's slice carry no buttons — caught by the check «окно списка, пресет Kind с правилами в двух корзинах…» of preset-browser-check.
  M77: [loadChoice, 'kindRow2.Rows[j].IsChoosable = true;', 'kindRow2.Rows[j].IsChoosable = false;'],
  // ---- The default stands on an empty row while the preset has rules in a bucket of another kind — caught by the check «All, где правила только у вида без полов…» of preset-browser-check.
  M78: [loadChoice, 'if (kinds[kindIndex].Priorities.GetBucket(bucketsOf[kindIndex][bucketIndex]).Count == 0)', 'if (false)'],
  // ---- Round 6 of ASM-0010 (01.01.2027): the default in the window of a special list, the row of a foreign rule, the step of the rules' rows.
  // ---- In the window of a special list the current kind's empty row stands on while another kind holds rules — a load without a
  // look would clear the target's list — caught by the check «окно особого списка, список этого типа у текущего вида пуст…» of preset-browser-check.
  M79: [loadChoice, 'list is { } ofList && GetList(kinds[chosenKindIndex], ofList).Count == 0', 'list is { } ofList && GetList(kinds[chosenKindIndex], ofList).Count < 0'],
  // ---- The rules of a bucket stand one step in, not two — caught by the check «отступ строк правил списков — значением…» and the layout checks.
  M80: [loadChoice, 'Depth = 2,', 'Depth = 1,'],
  // ---- A rule of a foreign integration in a special list stands without the name of its type — caught by the check «правило чужой интеграции в списке пресета — …» of preset-browser-check.
  M81: [loadChoice, ': rule.GetType().Name)', ': "")'],
  // ---- The rules of a special list stand two steps in, not one — caught by the check «окно особого списка, All — …» of preset-browser-check.
  M82: [loadChoice, 'Depth = 1,', 'Depth = 2,'],
  // ---- Round 8 of ASM-0010 (02.01.2027): the question of a Load by the owner's five points of issue #93.
  // ---- The lists of a kind stand switched off at the asking — caught by the checks «окно вида, пресет Kind — …», «окно вида, All — …» and «окно всех настроек, All — …» of preset-browser-check.
  M83: [loadChoice, 'list.IsChecked = on;', 'list.IsChecked = false;'],
  // ---- A switch of the kind in the window of a kind does not switch the lists of the new kind on — caught by the check «переключение вида — …».
  M84: [loadChoice, 'SetListsOn(kind);', ''],
  // ---- A list switched off in the window of a kind is applied all the same — caught by the check «подтверждение с одним выключенным списком…».
  M85: [kindBrowser, 'buckets.Contains(bucket) ? kd.Priorities.GetBucket(bucket) : own.ToPreset(bucket)', 'kd.Priorities.GetBucket(bucket)'],
  // ---- A kind switched off in the window of all settings is taken all the same — caught by the check «чекбокс вида выключается…» and the confirming.
  M86: [loadChoice, 'if (kinds[i].IsChecked)', 'if (true)'],
  // ---- A preset of the list's own scope is asked by the game's plain box, without its rules — caught by the check «окно списка, пресет своего скоупа…».
  M87: [priorityBrowser, ': entry.scope == PresetScope.PriorityList ? PresetLoadChoice.ForOwnList(', ': false ? PresetLoadChoice.ForOwnList('],
  // ---- A list switched off in the window of all settings is applied all the same — caught by the check «подтверждение в окне всех настроек…».
  M88: [allBrowser, 'lists.Contains(bucket) ? kd.Priorities.GetBucket(bucket) : own.ToPreset(bucket)', 'kd.Priorities.GetBucket(bucket)'],
  // ---- The window of a kind asks about a Kind preset by the game's plain box — caught by the check «окно вида, пресет своего скоупа (Kind) — …».
  M89: [kindBrowser, ': entry.scope == PresetScope.Kind ? PresetLoadChoice.ForKind(', ': false ? PresetLoadChoice.ForKind('],
  // ---- The window of all settings asks about an All preset by the game's plain box — caught by the check «окно всех настроек, строка All — …».
  M90: [allBrowser, 'PresetLoadChoice.ForAll(PresetRepository.ReadAllKindsSettings(entry))', 'PresetLoadChoice.ForAll(null)'],
  // ---- A kind switched off and on again in the window of all settings keeps its lists off — caught by the check «окно всех настроек — чекбокс вида
  // выключается…» (the lists off while the kind is off is its FAIL line; «вид включённый обратно…» comes after it in the harness).
  M91: [loadChoice, 'SetListsOn(row, !row.IsChecked);', ''],
  // ---- Round 9 of ASM-0010 (02.01.2027): the branches of round 8 without a mutant (the review r9).
  // ---- The kind's checkbox itself does not turn off in the window of all settings — caught by the check «окно всех настроек — чекбокс вида выключается…».
  M92: [loadChoice, /SetListsOn\(row, !row\.IsChecked\);\r?\n\s*row\.IsChecked = !row\.IsChecked;/, 'SetListsOn(row, !row.IsChecked);'],
  // ---- A list's checkbox does not turn off — caught by the check «чекбокс списка выключается — …».
  M93: [loadChoice, /\r?\n\s*row\.IsChecked = !row\.IsChecked;\r?\n\s*\}/, '\n    }'],
  // ---- A list switched off in the window of a kind is taken for the source all the same — caught by the checks «чекбокс списка выключается — …» and «подтверждение с одним выключенным списком…».
  M94: [loadChoice, 'if (kinds[kindIndex].Rows[j].IsChecked)', 'if (true)'],
  // ---- A kind's row of the window of a kind has no radio: no switch of the kind — caught by the check «переключение вида — …».
  M95: [loadChoice, 'kindRow2.IsChoosable = true;', ''],
  // ---- A kind's row of the window of all settings has no checkbox — caught by the check «окно всех настроек, All — …».
  M96: [loadChoice, 'kindRow2.IsCheckable = true;', ''],
  // ---- A kind's lists have no checkbox in the window of a kind — caught by the check «окно вида, пресет Kind — …».
  M97: [loadChoice, 'list.IsCheckable = true;', ''],
  // ---- A switch of the kind leaves the other kinds open — caught by the check «переключение вида — …».
  M98: [loadChoice, 'kind.IsExpanded = kind == row;', 'kind.IsExpanded = true;'],
  // ---- The source of the window of a kind names no list of the chosen kind — caught by the checks «чекбокс списка выключается — …» and «подтверждение со всеми включёнными списками…».
  M99: [loadChoice, 'Buckets = mode == Mode.KindChecks ? GetCheckedLists(kinds.IndexOf(chosen)) : null', 'Buckets = mode == Mode.KindChecks ? new List<RuleBucket>() : null'],
  // ---- The rules are muted by the kind of the preset, not of the window — caught by the check «окно вида, которого игра рождает только самцами…».
  M100: [loadChoice, 'mode == Mode.AllChecks ? def : taken ? target : def', 'mode == Mode.AllChecks ? def : def'],
  // ---- The title of the own-scope preset is the window's bucket, not the one it was saved as — caught by the check «окно списка, пресет своего скоупа другой корзины…».
  M101: [loadChoice, 'KindPrioritySettings.GetTitle(ofKind, savedAs ?? bucket)', 'KindPrioritySettings.GetTitle(ofKind, bucket)'],
  // ---- The rules of the own-scope preset stand two steps in — caught by the checks «окно особого списка, пресет Kind — …» and «окно списка, пресет своего скоупа другой корзины…».
  M102: [loadChoice, 'rule.Depth = 1;', 'rule.Depth = 2;'],
  // ---- The own-scope preset's title does not fold — caught by the check «окно списка, пресет своего скоупа — …».
  M103: [loadChoice, 'IsFoldable = true, IsExpanded = true };', 'IsFoldable = false, IsExpanded = true };'],
  // ---- The copy of the slice in the window of a kind loses the preferences — caught by the check «подтверждение после переключения на вид без полов…».
  M104: [kindBrowser, 'Preferences = kd.Preferences, Priorities = priorities', 'Preferences = new(), Priorities = priorities'],
  // ---- … loses the protection list — caught by the check «подтверждение после переключения на вид без полов…».
  M105: [kindBrowser, 'Priorities = priorities, ProtectRules = kd.ProtectRules', 'Priorities = priorities, ProtectRules = []'],
  // ---- … loses the force-cull list — caught by the check «подтверждение после переключения на вид без полов…».
  M106: [kindBrowser, 'ProtectRules = kd.ProtectRules, ForceCullRules = kd.ForceCullRules', 'ProtectRules = kd.ProtectRules, ForceCullRules = []'],
  // ---- The copy of the slice in the window of all settings loses the preferences — caught by the check «окно всех настроек, под видом один список выключен…».
  M107: [allBrowser, 'Preferences = kd.Preferences, Priorities = priorities', 'Preferences = new(), Priorities = priorities'],
  // ---- … loses the protection list — caught by the check «окно всех настроек, под видом один список выключен…».
  M108: [allBrowser, 'Priorities = priorities, ProtectRules = kd.ProtectRules', 'Priorities = priorities, ProtectRules = []'],
  // ---- … loses the force-cull list — caught by the check «окно всех настроек, под видом один список выключен…».
  M109: [allBrowser, 'ProtectRules = kd.ProtectRules, ForceCullRules = kd.ForceCullRules', 'ProtectRules = kd.ProtectRules, ForceCullRules = []'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-browser.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = from instanceof RegExp ? text.match(from)?.[0] : text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: ${from instanceof RegExp ? 'the pattern' : 'the line'} is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ')}`);
