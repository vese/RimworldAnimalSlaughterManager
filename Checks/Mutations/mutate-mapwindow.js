// Breaks one line of the map windows on purpose (MapWindow and the windows on it): a harness that stays green on a
// broken build is no check. A mutation is a literal found once in its file; the caller backs the files up and
// restores them. The tree is CRLF — a literal keeps to one line.
//   node mutate-mapwindow.js <worktree> <M1..M8> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const integration = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const mapWindow = core + 'Ui/MapWindow.cs';
const kindWindow = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Dialog_KindSlaughterSettings.cs';
const presetBrowser = core + 'Presets/Windows/Base/Dialog_PresetBrowser.cs';
const traitTable = integration + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/TraitTable/Dialog_TraitTable.cs';

const mutations = {
    // A window of the current map is the one closed, the ones left behind stay.
    M1: [mapWindow, 'private bool IsLeftBehind => Find.CurrentMap != Map;', 'private bool IsLeftBehind => Find.CurrentMap == Map;'],
    // The close sound of a closing the player did not ask for.
    M2: [mapWindow, 'window.Close(doCloseSound: false);', 'window.Close();'],
    // One by one: inside the stack's own loop the window after a closed one skips its update.
    M3: [mapWindow, 'if (stack[i] is MapWindow { IsLeftBehind: true } window)', 'if (stack[i] is MapWindow { IsLeftBehind: true } window && window == this)'],
    // The closing by a map change is not told apart from the player's.
    M4: [mapWindow, 'window.IsClosedByMapChange = true;', ';'],
    // A window without a map: left behind by any.
    M5: [mapWindow, 'protected Map Map { get; } = Find.CurrentMap;', 'protected Map Map { get; } = null;'],
    // The report on closing shown for the wrong kind of closing.
    M6: [kindWindow, 'if (IsClosedByMapChange)', 'if (!IsClosedByMapChange)'],
    // A window off the base class.
    M7: [presetBrowser, 'public abstract class Dialog_PresetBrowser : MapWindow', 'public abstract class Dialog_PresetBrowser : Window'],
    M8: [traitTable, 'public abstract class Dialog_TraitTable : MapWindow', 'public abstract class Dialog_TraitTable : Window'],
};

if (id === '--list') {
    for (const key of Object.keys(mutations)) console.log(`${key}\t${mutations[key][0]}\t${mutations[key][1]}`);
    process.exit(0);
}

if (!root || !mutations[id]) {
    console.error('usage: node mutate-mapwindow.js <worktree> <M1..M8> | --list');
    process.exit(2);
}

const file = path.join(root, mutations[id][0]);
const [, from, to] = mutations[id];
const source = fs.readFileSync(file, 'utf8');
const count = source.split(from).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times in ${mutations[id][0]}, expected once`);
    process.exit(1);
}

fs.writeFileSync(file, source.replace(from, () => to));
console.log(`${id}: ${mutations[id][0]}\n ${from.trim()}\n -> ${to.trim()}`);
