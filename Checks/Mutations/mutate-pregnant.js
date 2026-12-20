// Breaks one line of the pregnant flag against the vanilla window on purpose: a harness that stays green on a broken
// build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its file,
// or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-pregnant.js <worktree> <M1..M20> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const S = 'Source/AnimalSlaughterManager';
const settings = `${S}/Settings/PregnantSlaughter/PregnantSlaughterSettings.cs`;
const helper = `${S}/Settings/PregnantSlaughter/PregnantFlagHelper.cs`;
const comp = `${S}/Slaughter/ASM_MapComp.cs`;
const notify = `${S}/Slaughter/Patches/Patch_Notify.cs`;
const rootSettings = `${S}/Settings/SlaughterSettings.cs`;
const toggleHelper = `${S}/Settings/PregnantSlaughter/PregnantSlaughterToggleHelper.cs`;

const mutations = {
  // Resolve: the record is the mode whatever the flag says — the vanilla checkbox after the table's choice changes nothing.
  M1: [settings, 'pregnantModes.TryGetValue(def, out var mode) && IsWithFlag(mode, allowSlaughterPregnant) ? mode : vanilla', 'pregnantModes.TryGetValue(def, out var mode) ? mode : vanilla'],
  // Resolve: a record is taken as with the flag when it is not — Defer and Never with the flag on, Always with it off.
  M2: [settings, '(mode == PregnantSlaughterMode.Always) == allowSlaughterPregnant', '(mode == PregnantSlaughterMode.Always) != allowSlaughterPregnant'],
  // DropVanillaCopies: nothing is dropped — the records of the flags stay choices, as in the old version.
  M3: [settings, 'pregnantModes.Remove(config.animal);', '_ = config;'],
  // DropVanillaCopies: a Defer is dropped with the rest — the player's own choice is lost at every load.
  M4: [settings, '&& !(mode == PregnantSlaughterMode.Defer && !config.allowSlaughterPregnant)', ''],
  // FollowVanilla: the record is left as it was — a Defer stays written while the mode follows the flag.
  M5: [settings, 'pregnantModes[config.animal] = config.allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never;', ''],
  // IsWithFlag: Defer counts as with the flag on — the vanilla checkbox on after the table's Defer leaves the Defer.
  M6: [settings, '(mode == PregnantSlaughterMode.Always) == allowSlaughterPregnant', '(mode != PregnantSlaughterMode.Never) == allowSlaughterPregnant'],
  // FinalizeInit: the load of a map does not drop the records of the flags.
  M7: [comp, 'settings.pregnantSlaughter.DropVanillaCopies(map.autoSlaughterManager?.configs ?? []);', ''],
  // The answer to Notify_ConfigChanged does not mark the list stale.
  M8: [notify, /            Follow\(__instance\);\r?\n            Mark\(__instance\);/, '            Follow(__instance);'],
  // The answer to Notify_ConfigChanged does not make the records follow the flags.
  M9: [notify, /            Follow\(__instance\);\r?\n            Mark\(__instance\);/, '            Mark(__instance);'],
  // HasChange: inverted — an untouched flag is told, a changed one is not.
  M10: [helper, 'was != config.allowSlaughterPregnant', 'was == config.allowSlaughterPregnant'],
  // GetFlags: the snapshot remembers every flag as off — a flag turned off is never a change.
  M11: [helper, 'flags[config.animal] = config.allowSlaughterPregnant;', 'flags[config.animal] = false;'],
  // DropVanillaCopies: a kind whose mode the load changes is not named in the log — the change passes in silence.
  M12: [settings, /LogHelper\.Message\(map, \$"\{config\.animal\.LabelCap\}: pregnant slaughter[^\r\n]*\);/, '_ = flag;'],
  // DropVanillaCopies: the records equal to their flags are dropped with no line about how many.
  M13: [settings, /LogHelper\.Message\(map, equal == 1\r?\n[^\r\n]*\r?\n[^\r\n]*\);/, '_ = equal;'],
  // HandDownMap: the map is not given to the pregnant slaughter settings — the lines of the load name no map.
  M14: [rootSettings, 'pregnantSlaughter.map = map;', ''],
  // GetNext: Defer goes straight to Never — Always is skipped by the click.
  M15: [toggleHelper, 'PregnantSlaughterMode.Defer => PregnantSlaughterMode.Always,', 'PregnantSlaughterMode.Defer => PregnantSlaughterMode.Never,'],
  // GetPaintTarget: a passed row takes a step of its own cycle instead of the pressed row's mode.
  M16: [toggleHelper, 'rowMode == paintMode ? null : paintMode', 'rowMode == paintMode ? null : GetNext(rowMode)'],
  // GetPaintTarget: a row already in the painted mode is written again, and the manager is told of it.
  M17: [toggleHelper, 'rowMode == paintMode ? null : paintMode', 'paintMode'],
  // Set: the vanilla flag is not written with the mode — Defer and Never leave it on, Always off.
  M18: [toggleHelper, 'config.allowSlaughterPregnant = mode == PregnantSlaughterMode.Always;', ''],
  // Set: the kind's record is not written — only the flag.
  M19: [toggleHelper, 'settings.Set(kind, mode);', '_ = settings;'],
  // FinalizeInit: the load of a map adopts the flags as records again, as the version with the gravship bug did — a new
  // map gets a record per kind before the ship brings its flags (ASM-0062, «Посадка гравикорабля»).
  M20: [comp, 'settings.pregnantSlaughter.DropVanillaCopies(map.autoSlaughterManager?.configs ?? []);',
    'foreach (var config in map.autoSlaughterManager?.configs ?? [])\r\n        {\r\n            if (config?.animal != null)\r\n            {\r\n                settings.pregnantSlaughter.pregnantModes[config.animal] = config.allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never;\r\n            }\r\n        }'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-pregnant.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
