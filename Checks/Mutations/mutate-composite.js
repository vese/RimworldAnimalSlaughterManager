// Breaks one line of the composite condition's code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file, or a
// regular expression (it may then span lines).
// The composite is a condition of the special lists since its rework on the conditions' classes (PR #60): M1-M5,
// M8-M21, M37, M38 — whom it matches, what it shows, its copy, its tidying, its save; M6, M7, M39-M43 — the age
// groups and the sexes it lets a rule take; M22-M28, M44, M45 — the editor; M29-M31, M46, M47 — the menus;
// M32-M36, M49-M51 — the converter, its registration and the file model (M50, M51 — its name in the file, a constant of
// the format: «CompositeCondition», as every condition's is «<kind>Condition»).
//   node mutate-composite.js <worktree> <M1..> [--file] | --ids | --list
const fs = require('fs');
const path = require('path');

const [root, id, mode] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const conditions = core + 'Settings/KindSettings/SpecialSettings/Conditions/Composite/';
const special = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/';
const rule = conditions + 'CompositeCondition.cs';
const converter = conditions + 'Presets/V2CompositeConditionConverter.cs';
const dialog = special + 'Dialog_CompositeCondition.cs';
const source = special + 'ConditionSpecialRulesSource.cs';
const registration = core + 'Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs';
const fileModel = core + 'Presets/Models/V2/V2CompositeConditionPreset.cs';
const dto = conditions + 'Presets/CompositeConditionPreset.cs';

const mutations = {
    M1: [rule, 'public override bool HasNullDef => !HasConditions || conditions.Any(', 'public override bool HasNullDef => conditions.Any('],
    M2: [rule, 'live.All(condition => condition.Matches(pawn))', 'live.Any(condition => condition.Matches(pawn))'],
    M3: [rule, ': live.Any(condition => condition.Matches(pawn));', ': live.All(condition => condition.Matches(pawn));'],
    M4: [rule, 'if (pawn == null || HasNullDef)', 'if (pawn == null)'],
    M5: [rule, 'conditions = [.. conditions.Select(condition => condition.Clone())]', 'conditions = conditions'],
    M6: [rule, 'var scope = scopeOf(condition) is { Count: > 0 } own ? own : every;', 'var scope = every;'],
    M7: [rule, 'scopes.IntersectWith(scope);', 'scopes.UnionWith(scope);'],
    M8: [rule, 'Scribe_Collections.Look(ref conditions, "conditions", LookMode.Deep);', 'Scribe_Collections.Look(ref conditions, "conds", LookMode.Deep);'],
    M9: [rule, '        conditions ??= [];', '        _ = conditions;'],
    M10: [rule, 'if (group.conditions.Count > 1)', 'if (group.conditions.Count >= 1)'],
    M11: [rule, '            yield return group;', '            yield break;'],
    M12: [rule, 'condition is CompositeCondition group ? group.LeafCount : 1', 'condition is CompositeCondition group ? 1 : 1'],
    M13: [rule, '(mode == CompositeMode.All ? ASMKeys.CompositeAnd : ASMKeys.CompositeOr)', '(mode == CompositeMode.All ? ASMKeys.CompositeOr : ASMKeys.CompositeAnd)'],
    M14: [rule, '.FirstOrDefault(notice => notice != null)', '.FirstOrDefault()'],
    M15: [rule, 'conditions = [.. preset.Conditions.Select(dto => dto.ToCondition())];', 'conditions = [];'],
    M16: [rule, 'Mode = mode.ToString(),', 'Mode = nameof(CompositeMode.All),'],
    M17: [rule, '        SettingsChangeTracker.Raise();', '        _ = value;'],
    M18: [rule, 'Scribe_Values.Look(ref mode, "mode", CompositeMode.All);', 'Scribe_Values.Look(ref mode, "mode", CompositeMode.Any);'],
    M19: [rule, '$"({nested.Label})"', 'nested.Label'],
    M20: [rule, '(mode == CompositeMode.All ? ASMKeys.CompositeAllShort : ASMKeys.CompositeAnyShort)', '(mode == CompositeMode.All ? ASMKeys.CompositeAnyShort : ASMKeys.CompositeAllShort)'],
    M21: [rule, 'Enum.TryParse(preset.Mode, out mode);', 'Enum.TryParse<CompositeMode>(preset.Mode, out _);'],
    M22: [dialog, 'onBuilt?.Invoke(root);', 'onBuilt?.Invoke(new CompositeCondition());'],
    M23: [dialog, '            built = true;', '            _ = true;'],
    M24: [dialog, /base\.PostClose\(\);\r?\n\s*root\.Simplify\(\);\r?\n/, 'base.PostClose();\n'],
    M25: [dialog, 'mode = parent.mode == CompositeMode.All ? CompositeMode.Any : CompositeMode.All', 'mode = parent.mode'],
    M26: [dialog, /(var group = new CompositeCondition \{ mode = [^\n]*\};\r?\n\s*parent\.conditions\.Add\(group\);\r?\n\s*Edited\(\);\r?\n\s*)OpenConditionMenu\(group\);/, '$1'],
    M27: [dialog, /(private void Removed\(\)\r?\n\s*\{\r?\n\s*)root\.Simplify\(\);\r?\n/, '$1'],
    M28: [dialog, 'if (!built)', 'if (false)'],
    M29: [source, /options\.Add\(new FloatMenuOption\(ASMKeys\.CompositeAdd\.Translate\(\), \(\) => OpenCompositeEditor\(animalDef, composite => add\(\[ConditionSpecialRule\.For\(list, composite\)\]\)\)\)\);\r?\n/, ''],
    M30: [source, 'composite => replace(rule.WithConditions([composite]))', 'composite => { }'],
    M31: [source, /options\.Add\(new FloatMenuOption\(ASMKeys\.CompositeAdd\.Translate\(\), \(\) => OpenCompositeEditor\(animalDef, composite => replace\(rule\.WithConditions\(\[composite\]\)\)\)\)\);\r?\n/, ''],
    M32: [registration, /RuleConverters\.Add<IV2ConditionConverter>\(new V2CompositeConditionConverter\(\)\);\r?\n/, ''],
    M33: [converter, 'Mode = dto.Mode,', 'Mode = nameof(CompositeMode.All),'],
    M34: [converter, 'Mode = file.Mode ?? nameof(CompositeMode.All),', 'Mode = nameof(CompositeMode.Any),'],
    M35: [converter, 'Conditions = [.. dto.Conditions.Select(V2RuleConversion.ToFile).OfType<V2ConditionPreset>()]', 'Conditions = []'],
    M36: [converter, 'Conditions = [.. (file.Conditions ?? []).Select(V2RuleConversion.ToCondition).OfType<SpecialListConditionPreset>()]', 'Conditions = []'],
    M37: [rule, 'CompositeCondition group => group.HasConditions && group.HasNullDef,', 'CompositeCondition group => group.HasNullDef,'],
    M38: [rule, 'conditions.Where(condition => condition is not CompositeCondition { HasConditions: false })', 'conditions.Where(condition => condition is not CompositeCondition { HasConditions: false } || true)'],
    M39: [rule, 'scopes.UnionWith(scope);', 'scopes.IntersectWith(scope);'],
    M40: [rule, 'if (mode == CompositeMode.Any && scopes.Count == 0)', 'if (false)'],
    M41: [rule, 'return [.. every.Where(scopes.Contains)];', 'return [.. scopes];'],
    M42: [rule, '.Select(condition => condition.ScopeTip).FirstOrDefault(tip => tip != null)', '.Select(condition => condition.ScopeTip).FirstOrDefault()'],
    M43: [rule, 'condition is CompositeCondition group ? group.Leaves() : [condition]', 'condition is CompositeCondition group ? Enumerable.Empty<SpecialListCondition>() : [condition]'],
    M44: [dialog, /(group\.SetMode\(group\.mode == CompositeMode\.All \? CompositeMode\.Any : CompositeMode\.All\);\r?\n\s*)onEdited\?\.Invoke\(\);/, '$1'],
    M45: [dialog, /(private void SwitchVariant\(SpecialListCondition condition\)\r?\n\s*\{\r?\n\s*condition\.ChangeVariant\(\);\r?\n\s*)onEdited\?\.Invoke\(\);/, '$1'],
    M46: [source, 'composite => add([ConditionSpecialRule.For(list, composite)])', 'composite => add([ConditionSpecialRule.For(list, new CompositeCondition())])'],
    M47: [source, 'composite => replace(rule.WithConditions([composite]))', 'composite => replace([ConditionSpecialRule.For(SpecialListKind.Protect, composite)])'],
    M49: [fileModel, '[XmlArrayItem("Condition")]', '[XmlArrayItem("Conds")]'],
    M50: [fileModel, '[XmlType("CompositeCondition")]', '[XmlType("CompositeX")]'],
    M51: [dto, '[XmlRoot("CompositeCondition")]', '[XmlRoot("CompositeX")]'],
};

if (root && (id === '--list' || id === '--ids')) {
  console.log(Object.keys(mutations).join(id === '--list' ? ' ' : '\n'));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-composite.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> [--file] | --ids | --list`);
  process.exit(2);
}

if (mode === '--file') {
  console.log(mutations[id][0]);
  process.exit(0);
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
