// Breaks one line of the alert of the priority conflicts on purpose (ASM-0092: «Оповещение о конфликтах», «Настройка
// оповещения о конфликтах» and the «но» of «Проверка при закрытии» Specs/kind-settings.md; «Оповещение о проблемах на всех
// картах» Specs/validation-rules.md) — the setting that hides the alert, the click's step (the ring over all the maps, the
// switch of the map, the closing of the kind window without its report) and the choice of the line (MapKindProblemsHelper).
// A harness that stays green on a broken build is no check. The caller backs the files up and restores them. A mutation is
// a literal (or a pattern) found once in its file.
//   node mutate-alert-click.js <worktree> <A1..A20> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const priority = 'Source/AnimalSlaughterManager/Alerts/Settings/KindSettings/KindPrioritySettings/';
const helper = priority + 'MapKindProblemsHelper.cs';
const alert = priority + 'Alert_PriorityRuleProblems.cs';
const windowFile = 'Source/AnimalSlaughterManager/AnimalsTab/SlaughterManager/KindSlaughterSettings/Dialog_KindSlaughterSettings.cs';
const settings = 'Source/AnimalSlaughterManager/System/ASMSettings.cs';

const nextLine = 'return problems[(at + 1) % problems.Count];';
const onMapView = 'if (!MapKindProblemsHelper.IsMapView(WorldRendererUtility.WorldSelected, Find.CurrentMap))';
const stepGuard = new RegExp(onMapView.replace(/[()]/g, '\\$&') + '\\r?\\n        \\{\\r?\\n            return;\\r?\\n        \\}\\r?\\n\\r?\\n        var stack');
const reportGuard = /!MapKindProblemsHelper\.IsMapView\(WorldRendererUtility\.WorldSelected, Find\.CurrentMap\)\)\r?\n        \{\r?\n            return AlertReport\.Inactive;/;

const mutations = {
  // The choice of the line: the map of the open window is forgotten (a kind of the same name on another map is taken for
  // it); the open window is not asked; the window of the first line is taken for none; the same kind again; a kind is
  // skipped; no ring — the last line keeps the click; without a window the current map's first is forgotten; the empty
  // list is indexed.
  A1: [helper, 'problems[i].Settings == openSettings && problems[i].Kind == openKind', 'problems[i].Kind == openKind'],
  A2: [helper, 'if (openSettings != null && openKind != null)', 'if (false)'],
  A3: [helper, 'if (at >= 0)', 'if (at > 0)'],
  A4: [helper, nextLine, 'return problems[at];'],
  A5: [helper, nextLine, 'return problems[(at + 2) % problems.Count];'],
  A6: [helper, nextLine, 'return problems[Math.Min(at + 1, problems.Count - 1)];'],
  A7: [helper, 'if (problems[i].Map == currentMap)', 'if (false)'],
  A8: [helper, 'return problems.Count > 0 ? problems[0] : default;', 'return problems[0];'],
  // The click's step: the ring in the order of the description (the current map first) — the third map is never reached;
  // no switch of the map; the switch without the game's setter; the switch is silent; the world view and a game without
  // maps are not asked.
  A9: [alert, 'MapKindProblemsHelper.GetProblems(Current.Game.Maps, null, problems);', 'MapKindProblemsHelper.GetProblems(Current.Game.Maps, currentMap, problems);'],
  A10: [alert, 'if (next.Map != currentMap)', 'if (false)'],
  A11: [alert, 'Current.Game.CurrentMap = next.Map;', 'currentMap = next.Map;'],
  A12: [alert, 'SoundDefOf.MapSelected.PlayOneShotOnCamera();', ''],
  A13: [alert, stepGuard, 'if (false)\n        {\n            return;\n        }\n\n        var stack'],
  // The report: the setting does not hide the alert; the world view is not asked.
  A14: [alert, 'if (!ASMMod.Settings.showRuleProblemsAlert', 'if (false'],
  A15: [alert, reportGuard, 'false)\n        {\n            return AlertReport.Inactive;'],
  // The closing by the click: the window is closed as the player closes it; the mark is not read; the mark is not set.
  A16: [alert, 'kindWindow.CloseByAlertClick();', 'kindWindow.Close();'],
  A17: [windowFile, 'if (IsClosedByMapChange || IsClosedByAlertClick)', 'if (IsClosedByMapChange)'],
  A18: [windowFile, 'IsClosedByAlertClick = true;', 'IsClosedByAlertClick = false;'],
  // The setting in the file: the value by default is written as «off» (and read so from a file without the field); off
  // by default.
  A19: [settings, 'Scribe_Values.Look(ref showRuleProblemsAlert, "showRuleProblemsAlert", true);', 'Scribe_Values.Look(ref showRuleProblemsAlert, "showRuleProblemsAlert", false);'],
  A20: [settings, 'public bool showRuleProblemsAlert = true;', 'public bool showRuleProblemsAlert = false;']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-alert-click.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
