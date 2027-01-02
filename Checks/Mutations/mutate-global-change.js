// Breaks one line of the asking before a change of a global age direction on purpose: a harness that stays green on a
// broken build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its
// file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-global-change.js <worktree> <M1..M83> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const window = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/';
const helper = window + 'Tabs/GeneralSettings/GlobalSettingsChangeHelper.cs';
const dialog = window + 'Dialog_ConfirmGlobalChange.cs';
const settings = core + 'System/ASMSettings.cs';

const mutations = {
  M1: [helper, 'pair.Value.preferenceSettings.Matches(settings.preferenceSettings, pair.Key)', '!pair.Value.preferenceSettings.Matches(settings.preferenceSettings, pair.Key)'],
  M2: [helper, 'Matches(settings.preferenceSettings, pair.Key)', 'Matches(settings.preferenceSettings, null)'],
  // Since ASM-0033 the check lives in the helper's HasBucket — Apply and the lists of the asking both ask it.
  M3: [helper, 'KindPrioritySettings.GetBuckets(def).Contains(bucket)', 'true'],
  M4: [helper, / {8}settings\.preferenceSettings\.Set\(bucket, value\);\r?\n/, ''],
  M5: [helper, / {16}kindSettings\[def\]\.preferenceSettings\.Set\(bucket, value\);\r?\n/, ''],
  M6: [helper, 'if (ASMMod.Settings.confirmGlobalChange)', 'if (!ASMMod.Settings.confirmGlobalChange)'],
  M7: [helper, 'if (settings.preferenceSettings.Get(bucket) == value)', 'if (false)'],
  M8: [helper, /apply\)\);\r?\n {12}return;\r?\n/, 'apply));\r\n'],
  M9: [dialog, 'if (dontShowAgain)', 'if (!dontShowAgain)'],
  M10: [dialog, 'ASMMod.Settings.confirmGlobalChange = false;', 'ASMMod.Settings.confirmGlobalChange = true;'],
  M11: [dialog, / {12}confirmedAct\(\);\r?\n/, ''],
  M12: [dialog, ', answer.Confirm, static delegate { }', ', null, static delegate { }'],
  M13: [settings, 'public bool confirmGlobalChange = true;', 'public bool confirmGlobalChange = false;'],
  M14: [settings, /\r?\n {8}Scribe_Values\.Look\(ref confirmGlobalChange, "confirmGlobalChange", true\);/, ''],
  M15: [settings, '"confirmGlobalChange", true)', '"confirmGlobalChanged", true)'],
  M16: [dialog, / {16}ASMMod\.Settings\.Write\(\);\r?\n/, ''],
  M17: [dialog, / {16}ASMMod\.Settings\.Write\(\);\r?\n {12}\}/, '            }\n            ASMMod.Settings.Write();'],
  // M18 and M19 broke the closing of the asking by the window that opened it — its loop in
  // Dialog_KindSlaughterSettings.PreClose; both left with that closing (ASM-0101): the scenario was unreachable —
  // while the asking is open, the map cannot be changed.
  // The row of the box over the buttons (the placing is judged by the rects the stand-ins remember):
  M20: [dialog, 'base.DoWindowContents(inRect);', 'base.DoWindowContents(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - BoxRowGap - BoxRowHeight));'],
  M21: [dialog, 'inRect.height - ButtonHeight - BoxRowGap - BoxRowHeight', 'inRect.height'],
  M22: [dialog, 'inRect.height - ButtonHeight - BoxRowGap - BoxRowHeight', 'inRect.height + BoxRowGap'],
  M23: [dialog, 'private const float BoxRowHeight = 28f;', 'private const float BoxRowHeight = 20f;'],
  M24: [dialog, 'private const float BoxRowGap = 6f;', 'private const float BoxRowGap = 36f;'],
  M25: [dialog, / {8}base\.DoWindowContents\(inRect\);\r?\n/, ''],
  M26: [dialog, / {8}Widgets\.CheckboxLabeled\([^\r\n]*\r?\n/, ''],
  M27: [dialog, 'ASMKeys.ConfirmGlobalChangeDontShowAgain.Translate(), ref answer.dontShowAgain', 'ASMKeys.SettingConfirmGlobalChange.Translate(), ref answer.dontShowAgain'],
  // Since ASM-0033 the row's place is named once (GetBoxRowTop) — the row and the lists both take it.
  M28: [dialog, 'new Rect(inRect.x, GetBoxRowTop(inRect)', 'new Rect(inRect.x, inRect.y'],
  M29: [dialog, 'inRect.width, BoxRowHeight)', 'inRect.width / 2f, BoxRowHeight)'],
  // The lists of the kinds in the asking (ASM-0033, «Списки видов в подтверждении»): whom the change reaches and
  // whom it does not, in one order, and how they are placed — one scroll view between the text and the row of the
  // box, the window growing with them up to the screen's room.
  M30: [helper, 'followers.Concat(kindsWithoutSettings).Where(def => HasBucket(def, bucket)).ToList()', 'kindSettings.Keys.Concat(kindsWithoutSettings).Where(def => HasBucket(def, bucket)).ToList()'],
  M31: [helper, 'return (GetOrdered(withBucket), GetOrdered(notReached));', 'return (GetOrdered(notReached), GetOrdered(withBucket));'],
  M32: [helper, 'var followers = GetFollowers(settings, kindSettings);', 'settings.preferenceSettings.Set(bucket, value);\n        var followers = GetFollowers(settings, kindSettings);'],
  M33: [helper, 'followers.Concat(kindsWithoutSettings).Where(def => HasBucket(def, bucket)).ToList()', 'followers.Concat(kindsWithoutSettings).ToList()'],
  M34: [helper, '[.. kinds.OrderBy(def => def.defName, StringComparer.Ordinal)]', 'kinds.ToList()'],
  M35: [dialog, / {8}Widgets\.BeginScrollView\([^\r\n]*\r?\n/, ''],
  M36: [dialog, 'Mathf.Max(answer.ListsHeight, rect.height)', 'rect.height'],
  M37: [dialog, /Mathf\.Min\(answer\.ListsHeight, UI\.screenHeight[^\r\n]*?ButtonHeight\)/, 'Mathf.Min(answer.ListsHeight, 3f * lineHeight)'],
  M38: [dialog, /Mathf\.Min\(answer\.ListsHeight, UI\.screenHeight[^\r\n]*?ButtonHeight\)/, 'answer.ListsHeight'],
  M39: [dialog, 'GetBoxRowTop(inRect) - inRect.y - answer.textHeight - 2f * ListsGap', 'inRect.height - inRect.y - answer.textHeight - 2f * ListsGap'],
  M40: [dialog, 'inRect.y + answer.textHeight + ListsGap, inRect.width', 'inRect.y, inRect.width'],
  // Moved in the fifth round of ASM-0033, with the line it breaks: the line of an empty list is gone — a list with
  // nothing to show is not drawn at all, and with neither list nothing is drawn. The guard of DrawLists gone, the
  // empty area of the lists is drawn — a scroll view with nothing in it.
  M41: [dialog, / {8}if \(!answer\.HasLists\(\)\)\r?\n {8}\{\r?\n {12}return;\r?\n {8}\}\r?\n/, ''],
  // Moved in the fifth round of ASM-0033, with the line it breaks: the title of the first list counts the kinds it
  // names and the kinds without settings of their own (GetReachedCount).
  M42: [dialog, 'ASMKeys.ConfirmGlobalChangeReached.Translate(answer.GetReachedCount())', 'ASMKeys.ConfirmGlobalChangeReached.Translate(answer.GetReachedCount() + 1)'],
  // Moved in the third round of ASM-0033, with the line it breaks: the first list's call names the number's line since then.
  M43: [dialog, 'answer.kinds.Reached, answer.GetNumberLine()) + ListsGap', 'answer.kinds.Reached, null) + ListsGap'],
  // Moved in the fifth round of ASM-0033, with the line it breaks: the second title counts the kinds it names alone.
  M44: [dialog, 'ASMKeys.ConfirmGlobalChangeNotReached.Translate(answer.kinds.NotReached.Count)', 'ASMKeys.ConfirmGlobalChangeNotReached.Translate(answer.GetReachedCount())'],
  // The kinds of the map without settings of their own (the fix round of ASM-0033): left out of the first list, of
  // the second, the map forgotten altogether, and settings made for them by the asking.
  M45: [helper, 'var withBucket = followers.Concat(kindsWithoutSettings).Where(', 'var withBucket = followers.Where('],
  // Moved in the fifth round of ASM-0033, with the line it breaks. Until then it left the kinds of the map without a
  // record out of the second list; since the lists are of the bucket's sex such a kind always has the bucket — every
  // kind of that sex has it — and is never in the second list. Now: the second list is taken from the followers
  // instead of every kind of the settings — the kind with a direction of its own is not named.
  M46: [helper, 'kindSettings.Keys.Concat(kindsWithoutSettings).Where(def => IsOfBucketsSex(def, bucket) && !withBucket.Contains(def))', 'followers.Concat(kindsWithoutSettings).Where(def => IsOfBucketsSex(def, bucket) && !withBucket.Contains(def))'],
  M47: [helper, 'var unrecorded = GetKindsWithoutSettings(kindSettings, map);', 'var unrecorded = GetKindsWithoutSettings(kindSettings, map);\n        unrecorded.ForEach(def => kindSettings[def] = new KindSettings(settings));'],
  M48: [helper, '[.. map.mapPawns.SpawnedColonyAnimals.Select(pawn => pawn.def).Where(def => !kindSettings.ContainsKey(def)).Distinct()]', '[]'],
  // The review round of ASM-0033: the kinds without settings are taken from the animals of the map, not from the
  // rows of the manager's table; the lists are drawn in the small font and the font given back; a kind's line is
  // one line with an ellipsis; the three lines the lists keep on a screen without room for them; the text is
  // measured in the small font, whatever font stands, and the font given back.
  M49: [helper, 'map.mapPawns.SpawnedColonyAnimals.Select(pawn => pawn.def)', 'map.autoSlaughterManager.configs.Select(config => config.animal)'],
  M50: [dialog, / {8}Text\.Font = GameFont\.Small;\r?\n(?= {8}DrawLists\()/, ''],
  M51: [dialog, /(?<=DrawLists\(new Rect\([^\r\n]*\);\r?\n) {8}Text\.Font = font;\r?\n/, ''],
  M52: [dialog, 'Widgets.LabelEllipses(line, kind.LabelCap.ToString())', 'Widgets.Label(line, kind.LabelCap.ToString())'],
  M53: [dialog, 'private const float ListsLeastLines = 3f;', 'private const float ListsLeastLines = 0f;'],
  // The floor of the three lines gone from InitialSize (the Max stays, but over zero): a screen without room for the
  // lists would give them less than three lines. (Max with one argument is not taken: it binds to the game's
  // `Max(params float[])`, which the stand-in has not — a fall of the harness, not a proof.)
  M54: [dialog, 'Mathf.Max(ListsLeastLines * lineHeight, Mathf.Min(', 'Mathf.Max(0f, Mathf.Min('],
  M55: [dialog, / {8}Text\.Font = GameFont\.Small;\r?\n {8}lineHeight = /, '        lineHeight = '],
  M56: [dialog, /(?<=answer\.Measure\([^\r\n]*\);\r?\n) {8}Text\.Font = font;\r?\n/, ''],
  // The third round of ASM-0033 (the owner's remark in the issue): the first list ends with the number of the kinds
  // without settings of their own that the change reaches and no line names (counted by the rows of the map's
  // slaughter manager), and the lists take ten lines at most, whatever the number of the kinds. M41 and M43 moved
  // with the line they break: the empty list's line stands only without the number's line, and the first list's
  // call names the number's line.
  // Moved in the fifth round of ASM-0033, with the line it breaks: the ceiling is GetListsMostHeight — the air between
  // the lists is added to the ten lines only when both are drawn.
  M57: [dialog, 'answer.GetListsMostHeight(lineHeight)', 'float.MaxValue'],
  M58: [dialog, 'private const float ListsMostLines = 10f;', 'private const float ListsMostLines = 11f;'],
  M59: [helper, 'map.autoSlaughterManager.configs.Select(config => config.animal)', 'map.mapPawns.SpawnedColonyAnimals.Select(pawn => pawn.def)'],
  M60: [helper, '!named.Contains(def) && HasBucket(def, bucket)).Distinct().Count()', '!named.Contains(def)).Distinct().Count()'],
  M61: [helper, 'def != null && !kindSettings.ContainsKey(def) && !named.Contains(def)', 'def != null && !named.Contains(def)'],
  M62: [helper, '!kindSettings.ContainsKey(def) && !named.Contains(def)', '!kindSettings.ContainsKey(def)'],
  // Moved in the fifth round of ASM-0033, with the line it breaks: the first list's call of GetLineCount names the
  // number's line.
  M63: [dialog, 'GetLineCount(HasFirstList(), kinds.Reached, kindsWithoutSettings > 0)', 'GetLineCount(HasFirstList(), kinds.Reached, false)'],
  M64: [dialog, / {8}if \(number != null\)\r?\n {8}\{\r?\n {12}Widgets\.Label\(line, number\);\r?\n {12}line\.y \+= lineHeight;\r?\n {8}\}\r?\n/, ''],
  M65: [dialog, 'kindsWithoutSettings > 0 ? ASMKeys.ConfirmGlobalChangeKindsWithoutSettings', 'true ? ASMKeys.ConfirmGlobalChangeKindsWithoutSettings'],
  // Moved in the fifth round of ASM-0033, with the line it breaks: the first list is drawn while it has a kind to name
  // or a number to tell — the number alone forgotten, the list of the number alone is not drawn.
  M66: [dialog, 'public bool HasFirstList() => kinds.Reached.Count > 0 || kindsWithoutSettings > 0;', 'public bool HasFirstList() => kinds.Reached.Count > 0;'],
  // Moved in the fifth round of ASM-0033, with the lines it breaks: the two calls stand each in the guard of its list.
  M67: [dialog, /, answer\.kinds\.Reached, answer\.GetNumberLine\(\)\) \+ ListsGap;\r?\n {8}\}\r?\n\r?\n {8}if \(answer\.HasSecondList\(\)\)\r?\n {8}\{\r?\n {12}DrawList\(view, y, ASMKeys\.ConfirmGlobalChangeNotReached\.Translate\(answer\.kinds\.NotReached\.Count\), answer\.kinds\.NotReached\);\r?\n/, ', answer.kinds.Reached, null) + ListsGap;\n        }\n\n        if (answer.HasSecondList())\n        {\n            DrawList(view, y, ASMKeys.ConfirmGlobalChangeNotReached.Translate(answer.kinds.NotReached.Count), answer.kinds.NotReached, answer.GetNumberLine());\n'],
  M68: [dialog, 'ASMKeys.ConfirmGlobalChangeKindsWithoutSettings.Translate(kindsWithoutSettings)', 'ASMKeys.ConfirmGlobalChangeNotReached.Translate(kindsWithoutSettings)'],
  // Moved in the fifth round of ASM-0033 and turned around, with the line it breaks: the title of the first list
  // counts the kinds it names and the kinds without settings of their own since then — the mutation leaves them out.
  M69: [dialog, 'public int GetReachedCount() => kinds.Reached.Count + kindsWithoutSettings;', 'public int GetReachedCount() => kinds.Reached.Count;'],
  M70: [helper, '!named.Contains(def) && HasBucket(def, bucket)).Distinct().Count()', '!named.Contains(def) && HasBucket(def, bucket)).Count()'],
  // The promises of the spec's line without a mutation since the first round (the second review's «На ваше внимание», 5):
  // a kind is named by its def's label, and the lines stop short of the scroll bar.
  M71: [dialog, 'Widgets.LabelEllipses(line, kind.LabelCap.ToString())', 'Widgets.LabelEllipses(line, kind.defName)'],
  M72: [dialog, 'new Rect(0f, 0f, rect.width - UIConstants.ScrollbarWidth,', 'new Rect(0f, 0f, rect.width,'],
  // The two promises of round 3 the second repeated review named as having no mutation («На ваше внимание», 5): the
  // number's line after the named kinds — not before them (M74); the line of an empty list in the measure (M73) moved
  // in the fifth round with the line it breaks — a list that is not drawn is measured no line.
  M73: [dialog, 'drawn ? 1 + kinds.Count + (hasNumber ? 1 : 0) : 0', 'drawn ? 1 + kinds.Count + (hasNumber ? 1 : 0) : 1'],
  M74: [dialog, /foreach \(var kind in kinds\)[\s\S]*?line\.y \+= lineHeight;\r?\n\s+\}\r?\n\r?\n\s+if \(number != null\)\r?\n\s+\{\r?\n\s+Widgets\.Label\(line, number\);\r?\n\s+line\.y \+= lineHeight;\r?\n\s+\}\r?\n/,
    '        if (number != null)\n        {\n            Widgets.Label(line, number);\n            line.y += lineHeight;\n        }\n\n        foreach (var kind in kinds)\n        {\n            Widgets.LabelEllipses(line, kind.LabelCap.ToString());\n            line.y += lineHeight;\n        }\n'],
  // The fifth round of ASM-0033 (the owner's remark in the issue): the lists are of the bucket's sex alone — a kind of
  // the other sex is named by neither list; the title of the first list counts the kinds it names and the kinds
  // without settings of their own, the title of the second — the kinds it names alone; a list with nothing to show is
  // not drawn — neither its title nor a line — and takes no line; with neither list the lists take no line and the
  // floor of three lines does not hold the window; the ceiling counts the air between the lists only when both are
  // drawn. (The air's condition stands twice in the file — in the measure and in the ceiling: each is named by the
  // text before it.)
  M75: [dialog, 'ASMKeys.ConfirmGlobalChangeNotReached.Translate(answer.kinds.NotReached.Count)', 'ASMKeys.ConfirmGlobalChangeNotReached.Translate(answer.kinds.NotReached.Count + answer.kindsWithoutSettings)'],
  M76: [dialog, 'if (answer.HasFirstList())', 'if (true)'],
  M77: [dialog, 'if (answer.HasSecondList())', 'if (true)'],
  M78: [dialog, /(?<=kinds\.NotReached, false\)\) \* lineHeight \+ )\(HasFirstList\(\) && HasSecondList\(\) \? ListsGap : 0f\)/, 'ListsGap'],
  M79: [dialog, '(answer.HasLists() ? Mathf.Max(', '(true ? Mathf.Max('],
  M80: [dialog, 'drawn ? 1 + kinds.Count + (hasNumber ? 1 : 0) : 0', 'drawn ? kinds.Count + (hasNumber ? 1 : 0) : 0'],
  M81: [helper, 'Where(def => IsOfBucketsSex(def, bucket) && !withBucket.Contains(def))', 'Where(def => !withBucket.Contains(def))'],
  M82: [helper, 'KindSexHelper.IsSexless(def) == RuleBuckets.IsSexless(bucket)', 'KindSexHelper.IsSexless(def) != RuleBuckets.IsSexless(bucket)'],
  M83: [dialog, /(?<=ListsMostLines \* lineHeight \+ )\(HasFirstList\(\) && HasSecondList\(\) \? ListsGap : 0f\)/, 'ListsGap'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-global-change.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
