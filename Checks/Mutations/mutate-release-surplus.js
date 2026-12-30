// Breaks one line of the release mode of a kind's surplus on purpose (Specs/surplus-release.md): a harness that stays
// green on a broken build is no check. The caller backs the files up and restores them. A mutation is a literal found
// once in its file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-release-surplus.js <worktree> <M1..M10> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const engine = core + 'Slaughter/SlaughterListBuilder.cs';
const helper = core + 'Slaughter/Release/ReleaseDesignationHelper.cs';
const kind = core + 'Settings/KindSettings/KindSettings.cs';
const converter = core + 'Presets/Converters/V2/V2KindPresetConverter.cs';

const mutations = {
  // M1: a kind in the release mode fills the slaughter list all the same.
  M1: [engine, 'List<Pawn> list = releaseList is { } releases && kindSettings?.surplusAction == SurplusAction.Release ? releases : slaughterList;',
    'List<Pawn> list = releaseList is { } releases && kindSettings?.surplusAction == SurplusAction.Release ? slaughterList : slaughterList;'],
  // M2: the designation of an animal that left the list stays.
  M2: [helper, 'if (pawn.Map == map && !release.Contains(pawn))', 'if (false)'],
  // M3: the release mode alone does not make the kind customized — the mod's list does not stand in for the game's.
  M3: [kind, /\r?\n {8}\|\| surplusAction != SurplusAction\.Slaughter;/, ';'],
  // M4: a save without the node reads as the release.
  M4: [kind, 'Scribe_Values.Look(ref surplusAction, "surplusAction", SurplusAction.Slaughter);', 'Scribe_Values.Look(ref surplusAction, "surplusAction", SurplusAction.Release);'],
  // M5: the file of the preset does not carry the mode.
  M5: [converter, / {8}SurplusAction = model\.SurplusAction,\r?\n/, ''],
  // M6: the designation is never set.
  M6: [helper, / {12}manager\.AddDesignation\(new Designation\(pawn, DesignationDefOf\.ReleaseAnimalToWild\)\);\r?\n/, ''],
  // M7: the player's «Slaughter» is not respected.
  M7: [helper, 'if (pawn.Map != map || manager.DesignationOn(pawn, DesignationDefOf.Slaughter) != null)', 'if (pawn.Map != map)'],
  // M8: the force-cull does not take its animals out of the release list.
  M8: [engine, 'releaseList.RemoveAll(slaughterList.Contains);', ''],
  // M9: the log says «culled» for the release.
  M9: [engine, 'string culled = release ? "to release" : "culled";', 'string culled = "culled";'],
  // M10: the reset of the kind leaves the release mode.
  M10: [kind, / {8}surplusAction = SurplusAction\.Slaughter;\r?\n/g, ''],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-release-surplus.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
