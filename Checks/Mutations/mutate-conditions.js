// Breaks one condition of the special-rules code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them.
//   node mutate-conditions.js <worktree> <M1..M6>
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const ats = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const set = core + 'Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs';
const rule = core + 'Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs';
const replacements = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionReplacements.cs';
const legacy = ats + 'Legacy/TraitProtectRule.cs';

// Each mutation: the file and the one line to break (a literal that must be found once, or a regular expression).
const mutations = {
    M1: [set, ['            rules = [.. rules.Select(LegacySavedSpecialRules.ToCurrent)];', '            _ = rules.Select(LegacySavedSpecialRules.ToCurrent).ToList();']],
    M2: [rule, ['Scribe_Deep.Look(ref condition, "condition");', 'Scribe_Deep.Look(ref condition, "cond");']],
    M3: [legacy, ['condition = new TraitPriorityRule { has = true, trait = trait },', 'condition = new TraitPriorityRule { has = false, trait = trait },']],
    M4: [replacements, ['for (int i = 1; i < conditions.Count; i++)', 'for (int i = 0; i < conditions.Count; i++)']],
    M5: [rule, [/^        && genderScope\.Matches\(pawn\)\r?\n/m, '']],
    M6: [replacements, ['rule.condition = conditions[0];', 'rule.condition = conditions[^1];']],
};

if (!root || !mutations[id]) {
    console.error('usage: node mutate-conditions.js <worktree> <M1..M6>');
    process.exit(2);
}

const [file, [from, to]] = mutations[id];
const full = path.join(root, file);
const source = fs.readFileSync(full, 'utf8');
const count = from instanceof RegExp ? (source.match(new RegExp(from.source, `g${from.flags.replace('g', '')}`)) ?? []).length : source.split(from).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
    process.exit(1);
}

fs.writeFileSync(full, source.replace(from, to));
console.log(`${id}: ${file.split('/').pop()}: ${(from.source ?? from).trim()} -> ${to.trim()} || '(removed)'}`);
