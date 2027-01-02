// Breaks one line of the asking before a reset in the window of a kind's settings on purpose: a harness that stays
// green on a broken build is no check. The caller backs the files up and restores them. A mutation is a literal found
// once in its file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-reset-confirm.js <worktree> <M1..M55> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const window = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/';
const helper = window + 'Tabs/ResetConfirmationHelper.cs';
const priorities = window + 'Tabs/KindSlaughterPriorities/KindSlaughterPrioritiesTab.cs';
const special = window + 'Tabs/SpecialSettings/SpecialSettingsTab.cs';
const kind = core + 'Settings/KindSettings/KindSettings.cs';
const ruleSet = core + 'Settings/KindSettings/KindPrioritySettings/PriorityRuleSet.cs';
const preferences = core + 'Settings/Shared/PreferenceSettings/BasePreferenceSettings.cs';
const modEntry = core + 'System/ASMMod.cs';
const modSettings = core + 'System/ASMSettings.cs';

// What a tab passes the helper — whether there is something to reset and the text of the asking — and the box it opens.
const prioritiesAsked = 'Ask(settings.IsPrioritiesCustomized(animalDef, comp.GlobalSettings), ASMKeys.ConfirmResetPriorities.Translate';
const kindAsked = 'Ask(settings.HasSomethingToReset(animalDef, comp.GlobalSettings), ASMKeys.ConfirmResetKind';
const kindHas = 'settings.HasSomethingToReset(animalDef, comp.GlobalSettings)';
const kindAskedByPriorities = kindAsked.replace(kindHas, 'settings.IsPrioritiesCustomized(animalDef, comp.GlobalSettings)');
const box = 'CreateConfirmation(text, reset, destructive: true)';

const mutations = {
  // The helper: when it asks, what it opens, what the confirming runs.
  M1: [helper, 'if (!somethingToReset)', 'if (false)'],
  M2: [helper, 'if (!somethingToReset)', 'if (true)'],
  M3: [helper, box, 'CreateConfirmation(text, reset, destructive: false)'],
  M4: [helper, `Find.WindowStack.Add(Dialog_MessageBox.${box});`, 'reset();'],
  M5: [helper, box, 'CreateConfirmation(text, () => { }, destructive: true)'],
  // The tab of the priorities: its two buttons.
  M6: [priorities, prioritiesAsked, prioritiesAsked.replace('Ask(settings.IsPrioritiesCustomized(animalDef, comp.GlobalSettings)', 'Ask(true')],
  M7: [priorities, prioritiesAsked, prioritiesAsked.replace('settings.IsPrioritiesCustomized(animalDef, comp.GlobalSettings)', 'settings.prioritySettings.HasRules')],
  M8: [priorities, 'ASMKeys.ConfirmResetPriorities.Translate(animalDef.LabelCap)', 'ASMKeys.ConfirmResetKind.Translate(animalDef.LabelCap)'],
  M9: [priorities, / {12}settings\.prioritySettings\.Reset\(\);\r?\n/, ''],
  M10: [priorities, / {12}settings\.preferenceSettings\.Reset\(comp\.GlobalSettings\.preferenceSettings\);\r?\n/, ''],
  M11: [priorities, '() => settings.Reset(comp.GlobalSettings)', '() => settings.prioritySettings.Reset()'],
  // M12, M19: the kind's button of the tab asks by the priorities alone — the special rules are left out of the asking.
  M12: [priorities, kindAsked, kindAskedByPriorities],
  M13: [priorities, '(ASMKeys.ResetPriorities, ResetTabSettings)', '(ASMKeys.ResetPriorities, OpenKindPresetsWindow)'],
  M14: [priorities, '(ASMKeys.ResetKind, ResetAllSettings)', '(ASMKeys.ResetKind, ResetTabSettings)'],
  // The tab of the special rules: its two buttons.
  M15: [special, 'Ask(settings.specialRules.Customized, ASMKeys.ConfirmResetSpecialRules', 'Ask(true, ASMKeys.ConfirmResetSpecialRules'],
  M16: [special, 'settings.specialRules.Reset)', 'settings.specialRules.protectRules.Clear)'],
  M17: [special, 'ASMKeys.ConfirmResetSpecialRules.Translate(animalDef.LabelCap)', 'ASMKeys.ConfirmResetPriorities.Translate(animalDef.LabelCap)'],
  M18: [special, '() => settings.Reset(comp.GlobalSettings)', '() => settings.specialRules.Reset()'],
  M19: [special, kindAsked, kindAskedByPriorities],
  M20: [special, '(ASMKeys.ResetSpecialRules, ResetTabSettings)', '(ASMKeys.ResetSpecialRules, OpenKindPresetsWindow)'],
  M21: [special, '(ASMKeys.ResetKind, ResetAllSettings)', '(ASMKeys.ResetKind, ResetTabSettings)'],
  // What there is to reset in the priorities.
  M22: [kind, '!preferenceSettings.Matches(globals.preferenceSettings, kind) || prioritySettings.HasRules', 'preferenceSettings.Matches(globals.preferenceSettings, kind) || prioritySettings.HasRules'],
  M23: [kind, '!preferenceSettings.Matches(globals.preferenceSettings, kind) || prioritySettings.HasRules', '!preferenceSettings.Matches(globals.preferenceSettings, kind)'],
  M24: [kind, 'Matches(globals.preferenceSettings, kind)', 'Matches(globals.preferenceSettings, null)'],
  // What there is to reset in the kind: the asking of both tabs' «reset the whole kind» asks by it.
  M25: [kind, 'IsPrioritiesCustomized(kind, globals) || specialRules.Customized', 'IsPrioritiesCustomized(kind, globals)'],
  // What a reset reports: every part of a reset tells the change tracker itself (Specs/kind-settings.md, «Сброс сообщает об
  // изменении») — a confirmed reset marks the slaughter lists stale at once, not at the game's next Notify_*.
  M26: [ruleSet, / {8}if \(hadRules\)\r?\n {8}\{\r?\n {12}SettingsChangeTracker\.Raise\(\);\r?\n {8}\}\r?\n/, ''],
  M27: [preferences, /SlaughterPreference\.OldestFirst;\r?\n {8}SettingsChangeTracker\.Raise\(\);\r?\n/, 'SlaughterPreference.OldestFirst;\n'],
  M28: [preferences, / {8}SettingsChangeTracker\.Raise\(\);\r?\n {4}\}\r?\n\r?\n {4}public bool Matches\(BasePreferenceSettings other\) =>/, '    }\n\n    public bool Matches(BasePreferenceSettings other) =>'],
  // The reset button of the mod's settings window (ASM-0114): when it asks, what it opens, what the confirming runs.
  M29: [modEntry, 'Ask(Settings.HasSomethingToReset(), ', 'Ask(true, '],
  M30: [modEntry, 'ResetConfirmationHelper.Ask(Settings.HasSomethingToReset(), ASMKeys.ConfirmResetModSettings.Translate(), Settings.Reset);', 'Settings.Reset();'],
  M31: [modEntry, 'list.ButtonText(ASMKeys.ResetModSettings.Translate())', 'list.ButtonText(ASMKeys.ResetKind.Translate())'],
  M32: [modEntry, 'ASMKeys.ConfirmResetModSettings.Translate(), Settings.Reset);', 'ASMKeys.ConfirmResetKind.Translate(), Settings.Reset);'],
  M33: [modEntry, 'ASMKeys.ConfirmResetModSettings.Translate(), Settings.Reset);', 'ASMKeys.ConfirmResetModSettings.Translate(), () => { });'],
  // The reset of the mod's settings (ASMSettings.Reset): a setting left as it was.
  M34: [modSettings, / {8}enableLogging = false;/, '        enableLogging = true;'],
  M35: [modSettings, / {8}hideVanillaSlaughterButton = false;/, '        hideVanillaSlaughterButton = true;'],
  M36: [modSettings, / {8}confirmGlobalChange = true;/, '        confirmGlobalChange = false;'],
  M37: [modSettings, / {8}showImpossibleItems = true;/, '        showImpossibleItems = false;'],
  M38: [modSettings, / {8}showRuleProblemsAlert = true;/, '        showRuleProblemsAlert = false;'],
  M39: [modSettings, / {8}useSlaughterSignals = true;/, '        useSlaughterSignals = false;'],
  // …tells the change tracker nothing, or every time (its checkbox tells it only when the setting of the signals changed).
  M40: [modSettings, / {8}if \(useSignals != useSlaughterSignals \|\| keptWeights\)\r?\n {8}\{\r?\n {12}SettingsChangeTracker\.Raise\(\);\r?\n {8}\}\r?\n/, ''],
  M41: [modSettings, 'if (useSignals != useSlaughterSignals || keptWeights)', 'if (true)'],
  // What there is to reset in the mod's settings: a setting the asking forgets, the asking always, never.
  M42: [modSettings, / {8}enableLogging\r?\n {8}\|\| hideVanillaSlaughterButton/, '        false || hideVanillaSlaughterButton'],
  M43: [modSettings, / {8}enableLogging\r?\n {8}\|\| hideVanillaSlaughterButton/, '        true || hideVanillaSlaughterButton'],
  M44: [modSettings, / {8}\|\| !useSlaughterSignals\r?\n/, '        || false\n'],
  M45: [modSettings, /\r?\n {8}\|\| !confirmGlobalChange/, ''],
  // The order of the frame: the asking button drawn above the checkboxes as well — the same block once more before
  // the boxes, so the click is made by it as before; where the button stands in the frame is seen by the frame checks
  // of the reset-confirm-check harness alone.
  M46: [modEntry, / {8}list\.Begin\(inRect\);\r?\n/, `        list.Begin(inRect);
        if (list.ButtonText(ASMKeys.ResetModSettings.Translate()))
        {
            ResetConfirmationHelper.Ask(Settings.HasSomethingToReset(), ASMKeys.ConfirmResetModSettings.Translate(), Settings.Reset);
        }

`],
  // The mode of a gravship flight among the reset ones (ASM-0095): the asking forgets the mode; the reset leaves it as it was.
  M47: [modSettings, /\r?\n {8}\|\| gravshipSettingsMode != GravshipSettingsMode\.StayWithMap;/, ';'],
  M48: [modSettings, / {8}gravshipSettingsMode = GravshipSettingsMode\.StayWithMap;\r?\n/, ''],
  // The weights of the measurements of the slaughter signal among the reset ones (ASM-0106): a weight left as it was;
  // the asking forgets a weight; the reset does not tell the change tracker about a changed weight.
  M49: [modSettings, / {8}weightsById\.Clear\(\);\r?\n(?= {8}gravshipSettingsMode)/, ''],
  M50: [modSettings, / {8}\|\| HasSignalWeights\(\)\r?\n/, ''],
  M51: [modSettings, 'if (useSignals != useSlaughterSignals || keptWeights)', 'if (useSignals != useSlaughterSignals)'],
  // The grouping mode of the slaughter manager among the reset ones (ASM-0144): the asking forgets the mode;
  // the reset leaves it as it was; undefined enum numbers are not clamped to None; missing field defaults to ByType.
  M52: [modSettings, /\r?\n {8}\|\| slaughterGroupingMode != SlaughterGroupingMode\.None/, ''],
  M53: [modSettings, / {8}slaughterGroupingMode = SlaughterGroupingMode\.None;\r?\n/, ''],
  M54: [modSettings, 'Enum.IsDefined(typeof(SlaughterGroupingMode), slaughterGroupingMode) ? slaughterGroupingMode : SlaughterGroupingMode.None', 'slaughterGroupingMode'],
  M55: [modSettings, '"slaughterGroupingMode", SlaughterGroupingMode.None)', '"slaughterGroupingMode", SlaughterGroupingMode.ByType)'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-reset-confirm.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
