// Breaks one line of the kinds without a sex on purpose: a harness that stays green on a broken build is no check.
// The caller backs the files up and restores them. A mutation is a literal found once in its file, or a regular
// expression (it may then span lines; the tree is CRLF).
//   node mutate-sexless.js <worktree> <M1..M23> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const helper = core + 'Settings/Shared/KindSex.cs';
const engine = core + 'Slaughter/SlaughterListBuilder.cs';
const bucket = core + 'Slaughter/CullBucket.cs';
const table = core + 'AnimalsTab/SlaughterManager/Elements/SlaughterTable.cs';
const settings = core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettings.cs';
const pregnancy = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyPriorityRule.cs';
const menu = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyRuleOptionsSource.cs';
const condition = core + 'Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs';
const source = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs';

const sterile = 'race.lifeStageAges?.Any(age => age.def.reproductive) == true';
const pregnancyNotice = 'KindSex.CanGetPregnant(animalDef) ? null : ASMKeys.PregnancyImpossibleTip.Translate().Resolve()';

const mutations = {
  M1: [helper, 'public static bool IsSexless(ThingDef? kind) => kind?.race is { hasGenders: false };', 'public static bool IsSexless(ThingDef? kind) => kind?.race is { hasGenders: true };'],
  M2: [helper, /            && race\.forceGender != Gender\.Male\r?\n/, ''],
  M3: [helper, /Gender\.Male\r?\n            && race\.lifeStageAges\?\.Any\(age => age\.def\.reproductive\) == true;/, 'Gender.Male;'],
  M4: [helper, /        if \(race == null\)\r?\n        \{\r?\n            return true;/, '        if (race == null)\n        {\n            return false;'],
  M5: [helper, sterile, sterile.replace('== true', '== false')],
  M6: [engine, 'new CullBucket(sexless ? Gender.None : Gender.Female, true, config.maxFemales)', 'new CullBucket(Gender.Female, true, config.maxFemales)'],
  M7: [engine, 'new CullBucket(sexless ? Gender.None : Gender.Female, false, config.maxFemalesYoung)', 'new CullBucket(Gender.Female, false, config.maxFemalesYoung)'],
  M8: [engine, 'int protectedTotal = protectedPawns.Count(pawn => pawn.def == config.animal);', 'int protectedTotal = buckets.Sum(b => b.ProtectedCount);'],
  M9: [engine, 'string sex = bucket.Sexless ? "sexless" : bucket.Male ? "males" : "females";', 'string sex = bucket.Male ? "males" : "females";'],
  M10: [engine, '$"sexless {GetLimit(females.Limit)} / young {GetLimit(femalesYoung.Limit)}"', '$"sexless {GetLimit(femalesYoung.Limit)} / young {GetLimit(females.Limit)}"'],
  M11: [engine, 'var sexless = KindSex.IsSexless(config.animal);', 'var sexless = false;'],
  M12: [bucket, 'public bool Sexless => gender == Gender.None;', 'public bool Sexless => gender == Gender.Male;'],
  M13: [table, 'bool femaleSide = !sexless ? pa.gender == Gender.Female : pa.gender == Gender.None;', 'bool femaleSide = pa.gender == Gender.Female;'],
  M14: [settings, 'KindSex.IsSexless(kind) ? sexlessKeys : keys', 'keys'],
  M15: [settings, 'return bucket.Adult ? ASMKeys.Adults.Translate() : ASMKeys.Young.Translate();', 'return bucket.Adult ? ASMKeys.Young.Translate() : ASMKeys.Adults.Translate();'],
  M16: [settings, '$"{GetTitle(animalDef, x.Key)} ({x.ProblemsCount})"', '$"{ruleSetsNames[x.Key].Translate()} ({x.ProblemsCount})"'],
  M17: [pregnancy, pregnancyNotice, 'KindSex.CanGetPregnant(animalDef) ? null : null'],
  M18: [menu, 'if (KindSex.CanGetPregnant(animalDef))', 'if (KindSex.CanGetPregnant(animalDef) || animalDef != null)'],
  M19: [condition, 'genderScope != GenderScope.Any && KindSex.IsSexless(animalDef)', 'genderScope != GenderScope.Any && !KindSex.IsSexless(animalDef)'],
  M20: [condition, 'return conditionNotice == null ? sexNotice : sexNotice + "\\n\\n" + conditionNotice;', 'return conditionNotice == null ? sexNotice : conditionNotice + "\\n\\n" + sexNotice;'],
  M21: [source, 'bool gray = sexless && scope != GenderScope.Any;', 'bool gray = !sexless && scope != GenderScope.Any;'],
  M22: [engine, '!sexless || pawn.gender == Gender.None ? buckets.FirstOrDefault(bucket => bucket.Matches(pawn)) : null', 'buckets.FirstOrDefault(bucket => bucket.Matches(pawn))'],
  M23: [table, 'bool inColumns = femaleSide || !sexless && pa.gender == Gender.Male;', 'bool inColumns = femaleSide || pa.gender == Gender.Male;']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-sexless.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
