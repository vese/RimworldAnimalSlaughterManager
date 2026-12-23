// Breaks one line of "every line of the log about a map names the map first, as the game's own log does" on purpose: a
// harness that stays green on a broken build is no check. The caller backs the files up and restores them.
//   node mutate-maplog.js <worktree> <M1..M30>
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const helper = core + 'System/LogHelper.cs';
const comp = core + 'Slaughter/ASM_MapComp.cs';
const selectionLog = core + 'Slaughter/SlaughterSelectionLog.cs';
const builder = core + 'Slaughter/SlaughterListBuilder.cs';
const rootSettings = core + 'Settings/SlaughterSettings.cs';
const kind = core + 'Settings/KindSettings/KindSettings.cs';
const priority = core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettings.cs';
const preferences = core + 'Settings/Shared/PreferenceSettings/BasePreferenceSettings.cs';
const special = core + 'Settings/KindSettings/SpecialSettings/';
const set = special + 'SpecialRulesSet.cs';
const rules = special + 'SpecialRulesSettings.cs';
const legacy = core + 'Legacy/KindSettings/LegacySavedSpecialRules.cs';
const egg = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/Helpers/PregnancyAndEggUtility.cs';

// Each mutation: the file and the one line to break (a literal that must be found once).
const mutations = {
  // The line: the map's name is left out / is the mod's own, not the game's.
  M1: [helper, ['"[ASM] " + (map != null ? map + ": " : "") + text', '"[ASM] " + text']],
  M2: [helper, ['map + ": "', '"map " + map.uniqueID + ": "']],
  // The breakdown of the slaughter list: the log forgets its map / the line is written without it. (What the component
  // hands the log at a rebuild is not asked: its flag comes off the mod's entry class, which the stand-in cannot load.)
  M3: [selectionLog, ['        this.map = map;', '        this.map = null;']],
  M4: [selectionLog, ['LogHelper.Message(map, "Slaughter list: "', 'LogHelper.Message(null, "Slaughter list: "']],
  // The component gives the settings their map when it reads them / once the map is loaded; the settings hand it down
  // once the save is read / in the post-load pass; a kind's settings made later get it too — as they are made
  // (KindSettings.HandDownMap).
  M5: [comp, [/        settings\.map = map;\r?\n        settings\.ExposeData\(\);/, '        settings.ExposeData();']],
  M6: [comp, [/        settings\.map = map;\r?\n        settings\.HandDownMap\(\);/, '        settings.HandDownMap();']],
  M7: [rootSettings, [/            kindSettings \?\?= \[\];\r?\n            HandDownMap\(\);/, '            kindSettings ??= [];']],
  M8: [rootSettings, [/        HandDownMap\(\);\r?\n    \}\r?\n\}/, '    }\n}']],
  M9: [rootSettings, [/s = new KindSettings\(globalSettings\);\r?\n            s\.HandDownMap\(map\);/, 's = new KindSettings(globalSettings);']],
  // Handing the map down stops at the map's directions / the kinds' settings / a kind's lists, directions or special
  // rules / one of the two lists.
  M10: [rootSettings, ['        globalSettings.preferenceSettings.map = map;', '        globalSettings.preferenceSettings.map = null;']],
  M11: [rootSettings, ['                kind?.HandDownMap(map);', '                kind?.HandDownMap(null);']],
  M12: [kind, ['        prioritySettings.map = map;', '        prioritySettings.map = null;']],
  M13: [kind, ['        preferenceSettings.map = map;', '        preferenceSettings.map = null;']],
  M14: [kind, ['        specialRules.HandDownMap(map);', '        specialRules.HandDownMap(null);']],
  M15: [rules, ['        protectRules.map = map;', '        protectRules.map = null;']],
  M16: [rules, ['        forceCullRules.map = map;', '        forceCullRules.map = null;']],
  // The line itself is written without the map: a list carried over / dropped after a save is read, a direction taken
  // from the females', a rule's scope changed.
  M17: [priority, ['LogHelper.Message(map, $"{kind.LabelCap}: {count} {(count == 1 ? "priority rule" : "priority rules")} of the {GetTitle(null, females)} list', 'LogHelper.Message(null, $"{kind.LabelCap}: {count} {(count == 1 ? "priority rule" : "priority rules")} of the {GetTitle(null, females)} list']],
  M18: [priority, ['LogHelper.Message(map, $"{kind.LabelCap}: {count} {(count == 1 ? "priority rule" : "priority rules")} of the {GetTitle(null, bucket)} list dropped', 'LogHelper.Message(null, $"{kind.LabelCap}: {count} {(count == 1 ? "priority rule" : "priority rules")} of the {GetTitle(null, bucket)} list dropped']],
  M19: [preferences, ['            LogHelper.Message(map, kind == null', '            LogHelper.Message(null, kind == null']],
  M20: [set, ['                LogHelper.Message(map, $"{kind?.LabelCap ?? "The kind"}, {List} rule', '                LogHelper.Message(null, $"{kind?.LabelCap ?? "The kind"}, {List} rule']],
  // A kind whose settings did not read — Scribe leaves null for it in the dictionary until the post-load pass drops it:
  // the handing down does not skip it / the kind asked for before that pass does not get fresh settings.
  M21: [rootSettings, ['                kind?.HandDownMap(map);', '                kind.HandDownMap(map);']],
  M22: [rootSettings, ['!kindSettings.TryGetValue(def, out var s) || s == null', '!kindSettings.TryGetValue(def, out var s)']],
  // The red and yellow lines: Error, Warning and ErrorOnce write the line the helper made (the tag, the map) / a plain text.
  M23: [helper, ['Log.Error(GetLine(map, text))', 'Log.Error(text)']],
  M24: [helper, ['Log.Warning(GetLine(map, text))', 'Log.Warning(text)']],
  M29: [helper, ['Log.ErrorOnce(GetLine(map, text), key)', 'Log.ErrorOnce(text, key)']],
  // A rule of an old save that no reader knows: kept for the list's post-load pass / written with the map there.
  M25: [legacy, ['        unread.Add(element);', '']],
  M26: [set, ['LogHelper.Error(map, "A rule of an old save', 'LogHelper.Error(null, "A rule of an old save']],
  // The progress of a forming egg that does not read: with the animal's map / once per session.
  M27: [egg, ['LogHelper.Error(p?.Map, ', 'LogHelper.Error(null, ']],
  M28: [egg, ['        eggProgressReported = true;', '']],
  // The source of the animal's signal that fails on the call: with the animal's map.
  M30: [builder, ['LogHelper.ErrorOnce(pawn.Map, ', 'LogHelper.ErrorOnce(null, ']],
};

if (!root || !mutations[id]) {
  console.error('usage: node mutate-maplog.js <worktree> <M1..M30>');
    process.exit(2);
}

const [file, [wanted, to]] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const eol = text.includes('\r\n') ? '\r\n' : '\n';
// A literal must be found once; a regular expression is written with \r?\n where the line breaks are (the tree is CRLF).
const from = wanted instanceof RegExp ? wanted : wanted.replace(/\n/g, eol);
const count = wanted instanceof RegExp ? (text.match(new RegExp(from.source, `g${from.flags.replace('g', '')}`)) ?? []).length : text.split(from).length - 1;

if (count !== 1) {
  console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
    process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to.replace(/\n/g, eol)));
const shown = wanted instanceof RegExp ? wanted.source : wanted;
console.log(`${id}: ${file.split('/').pop()}: ${shown.trim()} -> ${to.trim() || '(removed)'}`);
