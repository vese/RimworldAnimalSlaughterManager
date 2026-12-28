// Breaks one line of the tooltips of a rule row — the static methods of KindSlaughterPrioritiesTab and
// ConditionSpecialRulesSource, the names of the rules about one trait and one disease, what a rule tells about
// itself — on purpose: a harness that stays green on a broken build is no check. The caller backs the files up and
// restores them. A mutation is a literal found once in its file.
//   node mutate-rowtips.js <worktree> <M1..M25> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const tab = 'Source/AnimalSlaughterManager/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/KindSlaughterPriorities/KindSlaughterPrioritiesTab.cs';
const source = 'Source/AnimalSlaughterManager/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs';
const traitRule = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/KindPrioritySettings/Rules/Trait/TraitPriorityRule.cs';
const traitCondition = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitCondition.cs';
const diseaseRule = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Disease/DiseasePriorityRule.cs';
const diseaseCondition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Disease/DiseaseCondition.cs';
const hediffRule = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Hediff/HediffPriorityRule.cs';
const hediffCondition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Hediff/HediffCondition.cs';
const rowJoin = 'problems is { Count: > 0 } ? string.Join("\\n", problems) : null';
const noticeOnly = 'return tip;';
const withNotice = 'return tip == null ? kindNotice : tip + "\\n\\n" + kindNotice;';
const beforeIcon = 'new Rect(row.x, row.y, icon.x - row.x, row.height)';
const afterIcon = 'new Rect(icon.xMax, row.y, row.xMax - icon.xMax, row.height)';
const withInfo = 'return info is { Length: > 0 } ? click + "\\n\\n" + info : click;';
const traitTells = 'public override string? GetInfoTip() => trait == null ? null : TraitDisplay.GetTip(trait);';
const traitNames = '(has ? ASMKeys.CondHasTrait : ASMKeys.CondNoTrait)';
const diseaseNames = '(has ? ASMKeys.CondHasDisease : ASMKeys.CondNoDisease)';
const asBefore = '(has ? ASMKeys.CondHas : ASMKeys.CondMissing)';

const mutations = {
  // The icon says the notice and forgets the problems.
  M1: [tab, withNotice, 'return kindNotice;'],
  // The icon without a notice says nothing.
  M2: [tab, noticeOnly, 'return null;'],
  // The notice comes before the problems.
  M3: [tab, withNotice, 'return tip == null ? kindNotice : kindNotice + "\\n\\n" + tip;'],
  // No blank line between the problems and the notice.
  M4: [tab, withNotice, 'return tip == null ? kindNotice : tip + "\\n" + kindNotice;'],
  // The problems on one line.
  M5: [tab, rowJoin, 'problems is { Count: > 0 } ? string.Join(" ", problems) : null'],
  // Without problems the row gets an empty tip.
  M6: [tab, rowJoin, 'problems is { Count: >= 0 } ? string.Join("\\n", problems) : null'],
  // The row's tip runs under the icon again: two messages there.
  M7: [tab, beforeIcon, 'new Rect(row.x, row.y, row.width, row.height)'],
  // The part after the icon begins at the icon.
  M8: [tab, afterIcon, 'new Rect(icon.x, row.y, row.xMax - icon.x, row.height)'],
  // The label's tip in the priorities list loses what the rule tells about itself.
  M9: [tab, withInfo, 'return click;'],
  // No blank line between the line about the click and what the rule tells.
  M10: [tab, withInfo, 'return info is { Length: > 0 } ? click + "\\n" + info : click;'],
  // What the rule tells comes before the line about the click.
  M11: [tab, withInfo, 'return info is { Length: > 0 } ? info + "\\n\\n" + click : click;'],
  // The label's tip in a special list loses what the condition tells about itself.
  M12: [source, withInfo, 'return click;'],
  // There too no blank line between the two parts.
  M13: [source, withInfo, 'return info is { Length: > 0 } ? click + "\\n" + info : click;'],
  // The rule about one trait tells nothing.
  M14: [traitRule, traitTells, 'public override string? GetInfoTip() => null;'],
  // The condition about one trait tells nothing.
  M15: [traitCondition, traitTells, 'public override string? GetInfoTip() => null;'],
  // The rule about one disease tells nothing.
  M16: [diseaseRule, 'public override string? GetInfoTip() => disease?.Description is { Length: > 0 } description ? description : null;', 'public override string? GetInfoTip() => null;'],
  // The condition about one disease tells nothing.
  M17: [diseaseCondition, 'public override string? GetInfoTip() => disease?.Description is { Length: > 0 } description ? description : null;', 'public override string? GetInfoTip() => null;'],
  // The rule about one injury, implant or effect tells nothing.
  M18: [hediffRule, 'public override string? GetInfoTip() => hediff?.Description is { Length: > 0 } description ? description : null;', 'public override string? GetInfoTip() => null;'],
  // The condition about one injury, implant or effect tells nothing.
  M19: [hediffCondition, 'public override string? GetInfoTip() => hediff?.Description is { Length: > 0 } description ? description : null;', 'public override string? GetInfoTip() => null;'],
  // The rule about one trait is named as it was — «has» without the word «trait».
  M20: [traitRule, traitNames, asBefore],
  // The condition about one trait is named as it was.
  M21: [traitCondition, traitNames, asBefore],
  // The rule about one disease is named as it was.
  M22: [diseaseRule, diseaseNames, asBefore],
  // The condition about one disease is named as it was.
  M23: [diseaseCondition, diseaseNames, asBefore],
  // The label's tip in the priorities list keeps the platform's line breaks of what the rule tells.
  M24: [tab, 'var info = rule.GetInfoTip()?.Replace("\\r\\n", "\\n");', 'var info = rule.GetInfoTip();'],
  // The label's tip in a special list keeps them too.
  M25: [source, 'var info = rule.condition?.GetInfoTip()?.Replace("\\r\\n", "\\n");', 'var info = rule.condition?.GetInfoTip();']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-rowtips.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: the line is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.slice(0, 90)} -> ${to.slice(0, 90)}`);
