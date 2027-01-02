// Breaks one line of the pregnant flag against the vanilla window on purpose: a harness that stays green on a broken
// build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its file,
// or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-pregnant.js <worktree> <M1..M50> | --list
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
const rowHelper = `${S}/AnimalsTab/SlaughterManager/Elements/SlaughterRowHelper.cs`;
const slaughterTable = `${S}/AnimalsTab/SlaughterManager/Elements/SlaughterTable.cs`;
const listBuilder = `${S}/Slaughter/SlaughterListBuilder.cs`;
const rowTable = `${S}/AnimalsTab/SlaughterManager/Elements/SlaughterTableRow.cs`;
const grouping = `${S}/AnimalsTab/SlaughterManager/Elements/SlaughterGroupingHelper.cs`;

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
  // The row of the manager's table (ASM-0046, Specs/slaughter-manager-window.md): the order of the rows, the indicator of the
  // name, a count over its limit, the kind away from the map and the egg are counted by SlaughterRowHelper and SlaughterTable;
  // the kind set up by priorities — by SlaughterSettings; the two protection counts — by SlaughterListBuilder.
  // GetOrderedConfigs: the kinds on the map are not put first — one group is sorted by name («Строки»).
  M21: [slaughterTable, 'CountTotal(map, c.animal) > 0 ? 0 : 1', 'CountTotal(map, c.animal) > 0 ? 0 : 0'],
  // GetOrderedConfigs: the kinds inside a group are not sorted by name — they stay as the list brings them.
  M22: [slaughterTable, '.ThenBy(c => c.animal.LabelCap.ToString())', ''],
  // GetOrderedConfigs: a config without an animal is not skipped — the table falls on it.
  M23: [slaughterTable, /            \.Where\(c => c\?\.animal != null\)\r?\n/, ''],
  // IsOverLimit: no limit (-1) is taken for a limit — every animal is over it («Подсветка»).
  M24: [rowHelper, 'limit != -1 && count > limit', 'count > limit'],
  // IsOverLimit: a count equal to its limit is painted red too.
  M25: [rowHelper, 'count > limit', 'count >= limit'],
  // IsAbsent: no kind is taken as away from the map — zero counts and names are never gray («Вида нет на карте»).
  M26: [rowHelper, 'total == 0', 'false'],
  // GetRank: the force-cull outranks the protection — a kind set up in both shows the arrow («Один индикатор на имя»).
  M27: [rowHelper, 'hasProtection ? 3 : hasForceCull ? 2 :', 'hasForceCull ? 2 : hasProtection ? 3 :'],
  // GetIndicatorTipLines: the protection is not named in the tip of the kind's name.
  M28: [rowHelper, 'if (hasProtection)', 'if (false)'],
  // GetIndicatorColor: a protected kind's name is cyan, as one set up by priorities («Индикатор»).
  M29: [rowHelper, '3 => Color.green', '3 => Color.cyan'],
  // GetEggDef: the unfertilized egg is taken where the kind has the fertilized one («Яйцекладущие»).
  M30: [rowHelper, 'eggProps.eggFertilizedDef ?? eggProps.eggUnfertilizedDef', 'eggProps.eggUnfertilizedDef'],
  // KindHasCustomPreferenceSettings: a rule of the priority lists alone does not make the kind set up by priorities
  // («Индикатор приоритетов»).
  M31: [rootSettings, ' || ks.prioritySettings.HasRules', ''],
  // KindHasCustomPreferenceSettings: age settings equal to the globals count as the kind's own, and its own as none.
  M32: [rootSettings, '!ks.preferenceSettings.Matches(', 'ks.preferenceSettings.Matches('],
  // CountProtectedByRules: no animal is counted as kept by the rules («Числа защиты»).
  M33: [listBuilder, 'return GetProtectedPawns(pawns, settings, def, kindSettings).Count;', 'return 0;'],
  // CountIndividuallyProtected: an animal marked in the game is not counted.
  M34: [listBuilder, '(protection?.IsProtected(pa) ?? false)', 'false'],
  // HasProtectionRules: a kind without a rule of protection is taken as protected — every name gets the star.
  M35: [rowHelper, 'ks.specialRules.protectRules.HasRules', 'true'],
  // HasForceCullRules: a kind without a rule of force-cull is taken as forced to cull.
  M36: [rowHelper, 'ks.specialRules.forceCullRules.HasRules', 'true'],
  // HasPrioritySettings: a kind with settings of its own counts as set up by priorities, the globals' directions included.
  M37: [rowHelper, ' && settings.KindHasCustomPreferenceSettings(def)', ''],
  // SlaughterTableRow.Draw: the dash of a kind without sexes gets the key itself, not the translated text («Подсказка прочерка»).
  M38: [rowTable, 'SlaughterColumns.XYMC, ASMKeys.SexlessColumnsTip.Translate());', 'SlaughterColumns.XYMC, ASMKeys.SexlessColumnsTip);'],
  // SlaughterTableRow.Draw: the dash of the pregnant group of a kind that cannot get pregnant gets the key itself.
  M39: [rowTable, 'ASMKeys.PregnancyImpossibleTip.Translate());', 'ASMKeys.PregnancyImpossibleTip);'],
  // Grouping of the manager's table (ASM-0144, Specs/slaughter-manager-window.md, spec 10): SlaughterGroupingHelper.
  // IsDragon: case-sensitive package id comparison misses uppercase DD package id.
  M40: [grouping, 'DragonPackageIds.Contains(id, StringComparer.OrdinalIgnoreCase)', 'DragonPackageIds.Contains(id, StringComparer.Ordinal)'],
  // GetGroup (ByType): dragon branch removed — dragon falls into another category.
  M41: [grouping, 'if (IsDragon(def)) return ASMKeys.GroupDragons.Translate();', ''],
  // GetGroup (ByType): insect check disabled — megascarab falls into Other.
  M42: [grouping, 'def.race != null && def.race.Insect', 'false'],
  // IsBird: inverted comparison — chicken is no longer a bird.
  M43: [grouping, 'def.race.body == DefDatabase<BodyDef>.GetNamedSilentFail("Bird")', 'def.race.body != DefDatabase<BodyDef>.GetNamedSilentFail("Bird")'],
  // HasGatherableResource: egg layer dropped — cobra is not a gatherable resource.
  M44: [grouping, '|| def.GetCompProperties<CompProperties_EggLayer>() != null;', ';'],
  // IsTrainable: None check dropped — cat becomes trainable.
  M45: [grouping, '&& trainability != TrainabilityDefOf.None', ''],
  // GetGroup (ByResource): milkable branch removed — cow falls into Other body resources.
  M46: [grouping, 'if (def.GetCompProperties<CompProperties_Milkable>() != null) return ASMKeys.GroupMilk.Translate();', ''],
  // HasBodyResourceComp: inheritors of CompHasGatherableBodyResource ignored — ScaleComp falls into Other.
  M47: [grouping, 'typeof(CompHasGatherableBodyResource).IsAssignableFrom(c.compClass)', 'false'],
  // GetGroups (ByMod): mod order lookup replaced by 0 — groups follow first-seen order instead of runningMods.
  M48: [grouping, 'int index = runningMods.IndexOf(pack);', 'int index = 0;'],
  // GetContentHeight: group headers omitted from height — last row clipped.
  M49: [grouping, 'groups * (SlaughterColumns.GroupHeaderH + SlaughterColumns.RowGap)', '0f'],
  // SetMode: settings file not written immediately on change.
  M50: [grouping, 'ASMMod.Settings.Write();', ''],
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
