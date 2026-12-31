// Breaks one line of the stock of a gravship flight on purpose (Specs/gravship-settings.md): a harness that stays green
// on a broken build is no check. The caller backs the files up and restores them. A mutation is a literal found once in
// its file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-gravship.js <worktree> <M141..M158> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const store = core + 'Settings/Gravship/GravshipSettingsStore.cs';
const helper = core + 'Settings/Gravship/GravshipSettingsHelper.cs';
const modSettings = core + 'System/ASMSettings.cs';
const comp = core + 'Settings/ASM_GameComp.cs';

const replace = 'var replace = mode == GravshipSettingsMode.Carry || (mode == GravshipSettingsMode.CarryToNewMap && !existingMap);';

const mutations = {
  // The landing: what each mode replaces.
  // M141: C replaces on an existing map too — the condition of the existing map is not looked at.
  M141: [store, replace, 'var replace = mode == GravshipSettingsMode.Carry || mode == GravshipSettingsMode.CarryToNewMap;'],
  // M142: B replaces too.
  M142: [store, replace, 'var replace = true;'],
  // M143: the stock is not spent by a landing — the next ship without a launch of its own inherits it.
  M143: [store, / {8}var taken = stock;\r?\n {8}Clear\(\);\r?\n/, '        var taken = stock;\n'],
  // M144: the launch keeps a reference to the launch map's settings, not a copy.
  M144: [store, 'stock = copy;', 'stock = from;'],
  // M145: a config without the field reads as A, not B.
  M145: [modSettings, 'Scribe_Values.Look(ref gravshipSettingsMode, "gravshipSettingsMode", GravshipSettingsMode.StayWithMap);', 'Scribe_Values.Look(ref gravshipSettingsMode, "gravshipSettingsMode", GravshipSettingsMode.Carry);'],
  // M146: the launch takes the stock in A and C alone.
  M146: [helper, 'store?.Capture(comp.settings);', 'if (ASMMod.Settings.gravshipSettingsMode != GravshipSettingsMode.StayWithMap) store?.Capture(comp.settings);'],
  // M147: the settings that arrive are not initialized — they do not learn their map.
  M147: [store, / {8}comp\.InitSettings\(\);\r?\n/, ''],
  // M148: a ship without a stock replaces the settings with nothing.
  M148: [store, 'if (stock == null)', 'if (false)'],
  // The launch in the game's order (ASM-0095, the fix of the self-check): the stock is taken before the game's method —
  // after it the engine is off its map —, kept only when the ship is there, dropped when the making broke; the copy's
  // root gets the post-load pass.
  M149: [helper, / {8}CaptureFrom\(launchMap\);\r?\n/, ''],
  M150: [helper, / {8}if \(!shipMade\)\r?\n {8}\{\r?\n {12}Stock\?\.Clear\(\);\r?\n {8}\}\r?\n/, ''],
  // M151: a launch that ended without its postfix seeing the ship keeps the stock — the finalizer does not drop it.
  M151: [helper, / {8}stockUnconfirmed = false;\r?\n {8}Stock\?\.Clear\(\);\r?\n/, '            stockUnconfirmed = false;\n'],
  M152: [store, / {12}Scribe\.loader\.initer\.RegisterForPostLoadInit\(copy\);\r?\n/, ''],
  // The groups no mutation of the first round reached: the stock in the save, the marking of the landing map's list,
  // the default of the mode's field, the reset by a map without the mod's component; the mark of the launch.
  M153: [comp, / {8}gravshipSettings\.ExposeData\(\);\r?\n/, ''],
  M154: [store, / {8}comp\.MarkDirty\(\);\r?\n/, ''],
  M155: [modSettings, 'public GravshipSettingsMode gravshipSettingsMode = GravshipSettingsMode.StayWithMap;', 'public GravshipSettingsMode gravshipSettingsMode = GravshipSettingsMode.Carry;'],
  M156: [helper, / {12}store\?\.Clear\(\);\r?\n/, ''],
  M157: [helper, / {8}stockUnconfirmed = true;\r?\n/, ''],
  M158: [helper, / {8}if \(!stockUnconfirmed\)\r?\n {8}\{\r?\n {12}return;\r?\n {8}\}\r?\n/, ''],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-gravship.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
