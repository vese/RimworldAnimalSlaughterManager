// Breaks one line of the preset windows on purpose — the rules «Чтение папок пресетов» and «Подтверждение
// загрузки пресета» of Specs/presets.md and, since ASM-0044 (M29…), its window rules «Скоупы окна», «Метки чужих скоупов»,
// «SpecialList», «Перезапись», «Удаление», «Имя файла», «Вид без пола» и «Нет среза»: a harness that stays green on a broken
// build is no check. The caller backs the
// file up and restores it. A mutation is a literal found once in its file, or a regular expression (it may then span
// lines; the tree is CRLF).
//   node mutate-browser.js <worktree> <M1..M39> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const browser = 'Source/AnimalSlaughterManager/Presets/Windows/Base/Dialog_PresetBrowser.cs';
const frame = 'rows.AddRange(entries[scope].Where(CanApply));';
const read = 'entries[scope] = ListPresets(scope);';
// The row's Load: the question it opens, its confirming and its refusals, and the question leaving with the window.
const ask = 'var question = new Dialog_MessageBox(GetConfirmLoadText(entry),';
const confirming = 'ASMKeys.LoadPreset.Translate(), () => LoadEntry(entry),';
const refusing = 'ASMKeys.No.Translate(), null, null, false, null, delegate { })';
const loadedReport = /            Messages\.Message\(string\.Format\(ASMKeys\.PresetLoaded\.Translate\(\), entry\.name\), MessageTypeDefOf\.TaskCompletion, false\);\r?\n/;
const closingQuestion = 'loadQuestion?.Close(doCloseSound: false);';
const safeguard = 'if (!IsOnStack())';

// The files of the window rules (ASM-0044).
const kindBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/Dialog_KindSettingsPresetBrowser.cs';
const priorityBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/KindPriorities/Dialog_KindPrioritiesListPresetBrowser.cs';
const specialBrowser = 'Source/AnimalSlaughterManager/Presets/Windows/Dialog_SpecialSettingsListPresetBrowser.cs';
const entry = 'Source/AnimalSlaughterManager/Presets/Models/PresetEntry.cs';
const saveRow = 'Source/AnimalSlaughterManager/Presets/Windows/Base/Elements/SaveRow.cs';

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
  M7: [browser, /var applied = Apply\(entry\);\r?\n\r?\n        ReloadEntries\(\);\r?\n/, 'var applied = Apply(entry);\r\n'],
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
  M12: [browser, ask, `LoadEntry(entry); ${ask}`],
  // The asking is gone: the row's Load applies the preset at once and opens no question.
  M13: [browser, 'Find.WindowStack.Add(question);', 'LoadEntry(entry); if (question == null) Find.WindowStack.Add(question);'],
  // The question carries another text — the delete one.
  M14: [browser, 'GetConfirmLoadText(entry),', 'GetConfirmDeleteText(entry),'],
  // «No» loads the preset.
  M15: [browser, refusing, 'ASMKeys.No.Translate(), () => LoadEntry(entry), null, false, null, delegate { })'],
  // Esc loads the preset.
  M16: [browser, refusing, 'ASMKeys.No.Translate(), null, null, false, null, () => LoadEntry(entry))'],
  // «No» reads the folders again.
  M17: [browser, refusing, 'ASMKeys.No.Translate(), () => ReloadEntries(), null, false, null, delegate { })'],
  // Esc reports a load.
  M18: [browser, refusing, 'ASMKeys.No.Translate(), null, null, false, null, () => Messages.Message(ASMKeys.PresetLoaded.Translate(), MessageTypeDefOf.TaskCompletion, false))'],
  // «Load» in the question loads nothing.
  M19: [browser, confirming, 'ASMKeys.LoadPreset.Translate(), () => { },'],
  // A preset without a slice is reported as loaded.
  M20: [browser, 'if (ApplyAndReload(entry))', 'if (ApplyAndReload(entry) || true)'],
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
  M39: [kindBrowser, /        if \(kd == null\)\r?\n        \{\r?\n            return false;\r?\n        \}\r?\n/, '']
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
