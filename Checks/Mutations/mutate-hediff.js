// Breaks one condition of the hediff-groups code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them.
//   node mutate-hediff.js <worktree> <M1..M20>       breaks the line
//   node mutate-hediff.js <worktree> <M1..M20> --file  prints the worktree-relative file it breaks
const fs = require('fs');
const path = require('path');

const [root, id, mode] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const ats = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const rules = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Hediff/';
const group = core + 'Settings/KindSettings/KindPrioritySettings/Validation/Validators/ClosureValidator/HediffSetRuleGroup.cs';

// Each mutation: the file and the one line to break (found once). M6 and M7 went with the kind checks they
// broke: a rule reaches a hediff group by the kind of its hediff, so the group no longer re-checks it. A «from» ending in a newline takes the file's own
// line ending.
const mutations = {
    M1: [rules + 'HediffKind.cs', ['typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)', 'typeof(Hediff_Injury).IsAssignableFrom(hediffClass)']],
    M2: [rules + 'HediffKind.cs', ['return hediff.countsAsAddedPartOrImplant ? HediffKind.Implant : HediffKind.Effect;', 'return HediffKind.Effect;']],
    M3: [rules + 'HediffPriorityRule.cs', ['?.HasHediff(hediff) ?? false) == has;', '?.HasHediff(hediff) ?? false) != has;']],
    M4: [rules + 'HediffAnyPriorityRule.cs', ['if (hediff.def.GetKind() == kind)', 'if (hediff.def.GetKind() != kind)']],
    M5: [rules + 'HediffPriorityRule.cs', ['=> !has && !other.has && hediff?.GetKind() == other.kind;', '=> !has && !other.has;']],
    M8: [rules + 'HediffMenuDefs.cs', ['hediff.GetKind() == kind && !claimed.Contains(hediff.defName)', 'hediff.GetKind() == kind']],
    M9: [rules + 'HediffMenuDefs.cs', ['hediff.GetKind() == kind && !claimed.Contains(hediff.defName)', '!claimed.Contains(hediff.defName)']],
    M10: [rules + 'HediffDisplay.cs', ['var key = (Kind: hediff.GetKind(), Label:', 'var key = (Kind: HediffKind.Effect, Label:']],
    M11: [rules + 'HediffDisplay.cs', ['if (owner != all)', 'if (owner == all)']],
    M12: [rules + 'HediffRuleOptionsSource.cs', ['OpenSubmenu(HediffKind.Implant, hediff => addRule(new HediffPriorityRule', 'OpenSubmenu(HediffKind.Injury, hediff => addRule(new HediffPriorityRule']],
    M13: [core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettingsRegistration.cs', ['        RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffAnyRuleConverter());\n', '']],
    M14: [group, ['|| has.Keys.Any(d => HasActiveClaim(has[d], active) && notHas.TryGetValue(d, out var i) && HasActiveClaim(i, active));', '|| has.Count > 0;']],
    M15: [group, ['HasActiveClaim(noneClaimer, active) || notHas.Values.Any(i => HasActiveClaim(i, active));', 'HasActiveClaim(noneClaimer, active) || notHas.Values.Any(i => HasActiveClaim(i, active)) || has.Values.Any(i => HasActiveClaim(i, active));']],
    M16: [group, ['|| has.Keys.Any(d => HasActiveClaim(has[d], active) && notHas.TryGetValue(d, out var i) && HasActiveClaim(i, active));', '|| false;']],
    M17: [rules + 'Presets/V2HediffRuleConverter.cs', ['Hediff = file.Hediff', 'Hediff = null']],
    M18: [ats + 'Settings/KindSettings/KindPrioritySettings/Rules/Trait/TraitRuleDefsSource.cs', ['Defs => AtsApi.KnownTraitDefs;', 'Defs => [];']],
    M19: [rules + 'HediffAnyPriorityRule.cs', ['=> has && other.has && other.hediff?.GetKind() == kind;', '=> has && other.has;']],
    M20: [rules + 'HediffPriorityRule.cs', ['HediffKind.Injury => [typeof(InjuryRuleGroup)],', 'HediffKind.Injury => [typeof(ImplantRuleGroup)],']],
};

if (!root || !mutations[id]) {
    console.error('usage: node mutate-hediff.js <worktree> <M1..M20> [--file]');
    process.exit(2);
}

const [file, [from, to]] = mutations[id];

if (mode === '--file') {
    console.log(file);
    process.exit(0);
}

const full = path.join(root, file);
const source = fs.readFileSync(full, 'utf8');
const eol = source.includes('\r\n') ? '\r\n' : '\n';
const needle = from.endsWith('\n') ? from.slice(0, -1) + eol : from;
const count = source.split(needle).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
    process.exit(1);
}

fs.writeFileSync(full, source.replace(needle, to));
console.log(`${id}: ${file.split('/').pop()}: ${from.trim().slice(0, 90)} -> ${to.trim().slice(0, 60) || '(removed)'}`);
