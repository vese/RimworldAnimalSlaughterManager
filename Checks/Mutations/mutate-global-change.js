// Breaks one line of the asking before a change of a global age direction on purpose: a harness that stays green on a
// broken build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its
// file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-global-change.js <worktree> <M1..M29> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const window = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/';
const helper = window + 'Tabs/GeneralSettings/GlobalSettingsChangeHelper.cs';
const dialog = window + 'Dialog_ConfirmGlobalChange.cs';
const kindWindow = window + 'Dialog_KindSlaughterSettings.cs';
const settings = core + 'System/ASMSettings.cs';

const mutations = {
  M1: [helper, 'pair.Value.preferenceSettings.Matches(settings.preferenceSettings, pair.Key)', '!pair.Value.preferenceSettings.Matches(settings.preferenceSettings, pair.Key)'],
  M2: [helper, 'Matches(settings.preferenceSettings, pair.Key)', 'Matches(settings.preferenceSettings, null)'],
  M3: [helper, 'if (KindPrioritySettings.GetBuckets(def).Contains(bucket))', 'if (true)'],
  M4: [helper, / {8}settings\.preferenceSettings\.Set\(bucket, value\);\r?\n/, ''],
  M5: [helper, / {16}kindSettings\[def\]\.preferenceSettings\.Set\(bucket, value\);\r?\n/, ''],
  M6: [helper, 'if (ASMMod.Settings.confirmGlobalChange)', 'if (!ASMMod.Settings.confirmGlobalChange)'],
  M7: [helper, 'if (settings.preferenceSettings.Get(bucket) == value)', 'if (false)'],
  M8: [helper, /apply\)\);\r?\n {12}return;\r?\n/, 'apply));\r\n'],
  M9: [dialog, 'if (dontShowAgain)', 'if (!dontShowAgain)'],
  M10: [dialog, 'ASMMod.Settings.confirmGlobalChange = false;', 'ASMMod.Settings.confirmGlobalChange = true;'],
  M11: [dialog, / {12}confirmedAct\(\);\r?\n/, ''],
  M12: [dialog, ', answer.Confirm, static delegate { }', ', null, static delegate { }'],
  M13: [settings, 'public bool confirmGlobalChange = true;', 'public bool confirmGlobalChange = false;'],
  M14: [settings, /\r?\n {8}Scribe_Values\.Look\(ref confirmGlobalChange, "confirmGlobalChange", true\);/, ''],
  M15: [settings, '"confirmGlobalChange", true)', '"confirmGlobalChanged", true)'],
  M16: [dialog, / {16}ASMMod\.Settings\.Write\(\);\r?\n/, ''],
  M17: [dialog, / {16}ASMMod\.Settings\.Write\(\);\r?\n {12}\}/, '            }\n            ASMMod.Settings.Write();'],
  M18: [kindWindow, / {8}for \(var i = Find\.WindowStack\.Count - 1; i >= 0; i--\)\r?\n {8}\{\r?\n {12}if \(Find\.WindowStack\[i\] is Dialog_ConfirmGlobalChange asking\)\r?\n {12}\{\r?\n {16}asking\.Close\(doCloseSound: false\);\r?\n {12}\}\r?\n {8}\}\r?\n/, ''],
  M19: [kindWindow, 'asking.Close(doCloseSound: false);', 'asking.Close();'],
  // The row of the box over the buttons (the placing is judged by the rects the stand-ins remember):
  M20: [dialog, 'base.DoWindowContents(inRect);', 'base.DoWindowContents(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - BoxRowGap - BoxRowHeight));'],
  M21: [dialog, 'inRect.height - ButtonHeight - BoxRowGap - BoxRowHeight', 'inRect.height'],
  M22: [dialog, 'inRect.height - ButtonHeight - BoxRowGap - BoxRowHeight', 'inRect.height + BoxRowGap'],
  M23: [dialog, 'private const float BoxRowHeight = 28f;', 'private const float BoxRowHeight = 20f;'],
  M24: [dialog, 'private const float BoxRowGap = 6f;', 'private const float BoxRowGap = 36f;'],
  M25: [dialog, / {8}base\.DoWindowContents\(inRect\);\r?\n/, ''],
  M26: [dialog, / {8}Widgets\.CheckboxLabeled\([^\r\n]*\r?\n/, ''],
  M27: [dialog, 'ASMKeys.ConfirmGlobalChangeDontShowAgain.Translate(), ref answer.dontShowAgain', 'ASMKeys.SettingConfirmGlobalChange.Translate(), ref answer.dontShowAgain'],
  M28: [dialog, 'new Rect(inRect.x, inRect.height', 'new Rect(inRect.x, inRect.y'],
  M29: [dialog, 'inRect.width, BoxRowHeight)', 'inRect.width / 2f, BoxRowHeight)'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-global-change.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
