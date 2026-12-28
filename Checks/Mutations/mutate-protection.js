// Breaks one line of the individual protection on purpose: a harness that stays green on a broken build is no check.
// The caller backs the files up and restores them. A mutation is a literal found once in its file, or a regular
// expression (it may then span lines; the tree is CRLF).
//   node mutate-protection.js <worktree> <M1..M17> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const S = 'Source/AnimalSlaughterManager';
const store = `${S}/Settings/IndividualProtection/IndividualProtectionStore.cs`;
const helper = `${S}/Settings/IndividualProtection/IndividualProtectionHelper.cs`;
const gameComp = `${S}/Settings/IndividualProtection/ASM_GameComp.cs`;
const comp = `${S}/Slaughter/ASM_MapComp.cs`;
const legacy = `${S}/Legacy/IndividualProtection/LegacySavedProtection.cs`;
const engine = `${S}/Slaughter/SlaughterListBuilder.cs`;
const gizmo = `${S}/Gizmos/IndividualProtection/Patch_PawnGizmos.cs`;
const column = `${S}/AnimalsTab/IndividualProtection/PawnColumnWorker_IndivProtection.cs`;

const mutations = {
  // IsProtected: nothing is protected — the list, the gizmo and the column are blind to the store.
  M1: [helper, 'Protection?.IsProtected(pawn) ?? false', 'false'],
  // HasProtectedOnMap: inverted — a map without a protected animal gets the mod's list, the one with it the game's.
  // (The round of ASM-0067: the store is taken once before the animals are walked — the lines moved with it.)
  M2: [helper, 'SpawnedColonyAnimals.Any(pawn => protection.IsProtected(pawn))', 'SpawnedColonyAnimals.Any(pawn => !protection.IsProtected(pawn))'],
  // HasProtectedOnMap: any protection of the game replaces every map's list — an animal on another map counts here.
  M3: [helper, 'map?.mapPawns?.SpawnedColonyAnimals.Any(pawn => protection.IsProtected(pawn)) ?? false', 'protection?.protectedPawnIDs.Count > 0'],
  // The game's component does not save the protection: it is gone after a load.
  M4: [gameComp, 'individualProtection.ExposeData();', ''],
  // LegacySavedProtection.GetAll: the records stay in the map's set after the hand-over.
  M5: [legacy, /protectedPawnIDs = \[\];\r?\n        return taken;/, 'return taken;'],
  // LegacySavedProtection.ExposeData: the map's node is written again — the old format, empty, in every save.
  M6: [legacy, /        if \(Scribe\.mode == LoadSaveMode\.Saving\)\r?\n        \{\r?\n            return;\r?\n        \}\r?\n/, ''],
  // FinalizeInit: the load of a map does not hand the old records over — the protection of an old save is lost.
  M7: [comp, '        HandOverSavedProtection();', ''],
  // Adopt: the records handed over are dropped — the protection of an old save is lost. (The round of ASM-0067: M8 before
  // it was the hand-over keeping a copy of the map's records through LegacySavedProtection.IDs; the reader left the code
  // with the round, and a copy cannot be made at the call site anymore — M5 keeps the break "the map keeps its records".)
  M8: [store, 'protectedPawnIDs.Add(id);', ''],
  // The line of the log about the hand-over names no map.
  M9: [comp, 'LogHelper.Message(map, saved.Count == 1', 'LogHelper.Message(null, saved.Count == 1'],
  // CanAutoSlaughterNow: the protected animal is a candidate of every list.
  M10: [engine, '        && !IndividualProtectionHelper.IsProtected(pawn)', ''],
  // ReplacesGameList: a protected animal on the map does not make the mod's list stand in for the game's.
  M11: [engine, 'IndividualProtectionHelper.HasProtectedOnMap(mgr.map) || ', ''],
  // Toggle: the click only protects — the second click lifts nothing.
  M12: [store, 'protectedPawnIDs.Remove(p.thingIDNumber);', ''],
  // The gizmo patch's postfix: the animal check is gone — a human colonist gets the gizmo too. (28.12.2026, ASM-0043 — the
  // rules «Только животные» and «Переключение» of the gizmo and of the column: the harness asks the postfix and the worker.)
  M13: [gizmo, '|| !__instance.RaceProps.Animal', ''],
  // The gizmo patch's postfix: the gizmo never shows the protection — isActive answers false.
  M14: [gizmo, 'isActive = () => IndividualProtectionHelper.IsProtected(__instance)', 'isActive = () => false'],
  // The column's HasCheckbox: the animal check is gone — a human colonist gets the checkbox.
  M15: [column, 'pawn.RaceProps.Animal && ', ''],
  // The column's HasCheckbox: the faction check is gone — an animal of another faction gets the checkbox.
  M16: [column, 'pawn.Faction == Faction.OfPlayer && ', ''],
  // The column's GetValue: the checkbox never shows the protection.
  M17: [column, 'GetValue(Pawn pawn) => IndividualProtectionHelper.IsProtected(pawn)', 'GetValue(Pawn pawn) => false'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-protection.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
// The anchor must be found exactly once — a regular expression is counted by a global search over its source: found
// twice, the replace below would silently rewrite the first match, which may be another line than the one meant.
const found = from instanceof RegExp ? text.match(from)?.[0] : from;
const count = from instanceof RegExp ? (text.match(new RegExp(from.source, from.flags.includes('g') ? from.flags : from.flags + 'g')) || []).length : text.split(from).length - 1;

if (count !== 1) {
  console.error(`${id}: ${from instanceof RegExp ? 'the pattern' : 'the line'} is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
