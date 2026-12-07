// Breaks one line of the composite condition's code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file, or a
// regular expression (it may then span lines).
//   node mutate-composite.js <worktree> <M1..> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const settings = core + 'Settings/KindSettings/KindPrioritySettings/';
const special = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/';
const rule = settings + 'Rules/Composite/CompositePriorityRule.cs';
const converter = settings + 'Rules/Composite/Presets/V2CompositeRuleConverter.cs';
const dialog = special + 'Dialog_CompositeCondition.cs';
const source = special + 'ConditionSpecialRulesSource.cs';
const registration = settings + 'KindPrioritySettingsRegistration.cs';

const mutations = {
    M1: [rule, 'public override bool HasNullDef => !HasConditions || conditions.Any(', 'public override bool HasNullDef => conditions.Any('],
    M2: [rule, 'live.All(condition => condition.Matches(p))', 'live.Any(condition => condition.Matches(p))'],
    M3: [rule, ': live.Any(condition => condition.Matches(p));', ': live.All(condition => condition.Matches(p));'],
    M4: [rule, 'if (p == null || HasNullDef)', 'if (p == null)'],
    M5: [rule, 'conditions = [.. conditions.Select(condition => condition.Clone())]', 'conditions = conditions'],
    M6: [rule, 'other is CompositePriorityRule composite && mode == composite.mode', 'other is CompositePriorityRule composite'],
    M7: [rule, 'conditions.Count == composite.conditions.Count', 'true'],
    M8: [rule, 'Scribe_Collections.Look(ref conditions, "conditions", LookMode.Deep);', 'Scribe_Collections.Look(ref conditions, "conds", LookMode.Deep);'],
    M9: [rule, '        conditions ??= [];', '        _ = conditions;'],
    M10: [rule, 'if (group.conditions.Count > 1)', 'if (group.conditions.Count >= 1)'],
    M11: [rule, '            yield return group;', '            yield break;'],
    M12: [rule, 'condition is CompositePriorityRule group ? group.LeafCount : 1', 'condition is CompositePriorityRule group ? 1 : 1'],
    M13: [rule, '(mode == CompositeMode.All ? ASMKeys.CompositeAnd : ASMKeys.CompositeOr)', '(mode == CompositeMode.All ? ASMKeys.CompositeOr : ASMKeys.CompositeAnd)'],
    M14: [rule, '.FirstOrDefault(notice => notice != null)', '.FirstOrDefault()'],
    M15: [rule, 'conditions = [.. preset.Conditions.Select(dto => dto.ToSetting())];', 'conditions = [];'],
    M16: [rule, 'Mode = mode.ToString(),', 'Mode = nameof(CompositeMode.All),'],
    M17: [rule, '        SettingsChangeTracker.Raise();', '        _ = value;'],
    M18: [rule, 'Scribe_Values.Look(ref mode, "mode", CompositeMode.All);', 'Scribe_Values.Look(ref mode, "mode", CompositeMode.Any);'],
    M19: [rule, '$"({nested.Label})"', 'nested.Label'],
    M20: [rule, '(mode == CompositeMode.All ? ASMKeys.CompositeAllShort : ASMKeys.CompositeAnyShort)', '(mode == CompositeMode.All ? ASMKeys.CompositeAnyShort : ASMKeys.CompositeAllShort)'],
    M21: [rule, 'Enum.TryParse(preset.Mode, out mode);', 'Enum.TryParse<CompositeMode>(preset.Mode, out _);'],
    M22: [dialog, 'onBuilt?.Invoke(root);', 'onBuilt?.Invoke(new CompositePriorityRule());'],
    M23: [dialog, '            built = true;', '            _ = true;'],
    M24: [dialog, /base\.PostClose\(\);\r?\n\s*root\.Simplify\(\);\r?\n/, 'base.PostClose();\n'],
    M25: [dialog, 'mode = parent.mode == CompositeMode.All ? CompositeMode.Any : CompositeMode.All', 'mode = parent.mode'],
    M26: [dialog, /(var group = new CompositePriorityRule \{ mode = [^\n]*\};\r?\n\s*parent\.conditions\.Add\(group\);\r?\n\s*SettingsChangeTracker\.Raise\(\);\r?\n\s*)OpenConditionMenu\(group\);/, '$1'],
    M27: [dialog, /(private void Removed\(\)\r?\n\s*\{\r?\n\s*)root\.Simplify\(\);\r?\n/, '$1'],
    M28: [dialog, 'if (!built)', 'if (false)'],
    M29: [source, /options\.Add\(new FloatMenuOption\(ASMKeys\.CompositeAdd\.Translate\(\), \(\) => OpenCompositeEditor\(animalDef, composite => add\(\[CreateRule\(list, composite\)\]\)\)\)\);\r?\n/, ''],
    M30: [source, 'composite => replacements.Queue(rule, composite)', 'composite => { }'],
    M31: [source, /options\.Add\(new FloatMenuOption\(ASMKeys\.CompositeAdd\.Translate\(\), \(\) => OpenCompositeEditor\(animalDef, composite => replacements\.Queue\(rule, composite\)\)\)\);\r?\n/, ''],
    M32: [registration, /RuleConverters\.Add<IV2PriorityRuleConverter>\(new V2CompositeRuleConverter\(\)\);\r?\n/, ''],
    M33: [converter, 'Mode = dto.Mode,', 'Mode = nameof(CompositeMode.All),'],
    M34: [converter, 'Mode = file.Mode ?? nameof(CompositeMode.All),', 'Mode = nameof(CompositeMode.Any),'],
    M35: [converter, 'Conditions = [.. dto.Conditions.Select(V2RuleConversion.ToFile).OfType<V2RulePreset>()]', 'Conditions = []'],
    M36: [converter, 'Conditions = [.. file.Conditions.Select(V2RuleConversion.ToModel).OfType<BasePriorityRulePreset>()]', 'Conditions = []'],
    M37: [rule, 'CompositePriorityRule group => group.HasConditions && group.HasNullDef,', 'CompositePriorityRule group => group.HasNullDef,'],
    M38: [rule, 'conditions.Where(condition => condition is not CompositePriorityRule { HasConditions: false })', 'conditions.Where(condition => condition is not CompositePriorityRule { HasConditions: false } || true)'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-composite.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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

fs.writeFileSync(full, text.replace(from, to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
