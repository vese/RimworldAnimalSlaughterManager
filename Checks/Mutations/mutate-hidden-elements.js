// Breaks one line of the hidden vanilla button against its spec on purpose: a harness that stays green on a broken
// build is no check (Specs/hidden-elements.md, hidden-elements-check). The caller backs the files up and restores
// them. A mutation is a literal found once in its file, or a regular expression (it may then span lines; the tree is
// CRLF).
//   node mutate-hidden-elements.js <worktree> <M1..M15> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const S = 'Source/AnimalSlaughterManager';
const patch = `${S}/AnimalsTab/Buttons/SlaughterManager/Patch_AnimalsTab_Button.cs`;
const settings = `${S}/System/ASMSettings.cs`;
const mod = `${S}/System/ASMMod.cs`;

const mutations = {
  // SkipHiddenVanillaButton: the rect is compared the wrong way round — the vanilla call is skipped in any other rect, and not in its own.
  M1: [patch, 'vanillaButtonRect != rect', 'vanillaButtonRect == rect'],
  // SkipHiddenVanillaButton: the label is not asked — any button drawn in the vanilla rect while the tab draws is skipped.
  M2: [patch, /\r?\n[ \t]*\|\| label != VanillaButtonLabelKey\.Translate\(\)\.Resolve\(\)/, ''],
  // SkipHiddenVanillaButton: the setting is read the wrong way round — the vanilla button is hidden when it is to be shown, and shown when hidden.
  M3: [patch, '|| !ASMMod.Settings.hideVanillaSlaughterButton', '|| ASMMod.Settings.hideVanillaSlaughterButton'],
  // Postfix: the manager's button takes the vanilla rect while the vanilla button is shown, and stands aside while it is hidden.
  M4: [patch, 'if (!ASMMod.Settings.hideVanillaSlaughterButton)', 'if (ASMMod.Settings.hideVanillaSlaughterButton)'],
  // Postfix: the manager's button stands right against the vanilla one, without the gap.
  M5: [patch, '+ UIConstants.GapY', ''],
  // GetVanillaButtonRect: the vanilla rect is not limited to the vanilla button's width — on a wide tab both buttons take
  // the whole width of the tab (on a narrow one the mutant changes nothing: its 200 is under 260 anyway).
  M6: [patch, 'Mathf.Min(rect.width, VanillaButtonWidth)', 'rect.width'],
  // GetVanillaButtonRect: the tab's x and y are swapped — the buttons are not at the top left of the tab.
  M7: [patch, 'new Rect(rect.x, rect.y,', 'new Rect(rect.y, rect.x,'],
  // Finalizer: the vanilla rect is not forgotten by the finalizer — it stays set after the finalizer's call, and the vanilla call
  // in that rect is still skipped; the harness calls the finalizer directly, without an exception.
  M8: [patch, /public static Exception\? Finalizer\(\)\s*\{\s*vanillaButtonRect = null;\s*/, 'public static Exception? Finalizer()\r\n    {\r\n        '],
  // ExposeData: the setting is written under another name — what was written before is not read back.
  M9: [settings, '"hideVanillaSlaughterButton", false', '"hideVanillaSlaughterButtonX", false'],
  // The setting is on by default — the vanilla button is hidden before the player asks for it.
  M10: [settings, 'public bool hideVanillaSlaughterButton = false;', 'public bool hideVanillaSlaughterButton = true;'],
  // ExposeData: the default of the scribe is "hidden" — the value by default is written to the file.
  M11: [settings, '"hideVanillaSlaughterButton", false)', '"hideVanillaSlaughterButton", true)'],
  // DoSettingsWindowContents: the checkbox is bound to another setting — its click does not hide the vanilla button.
  M12: [mod, 'ref Settings.hideVanillaSlaughterButton,', 'ref Settings.confirmGlobalChange,'],
  // DoSettingsWindowContents: the checkbox has no tooltip.
  M13: [mod, 'ASMKeys.SettingHideVanillaSlaughterButtonDesc.Translate()', '(string?)null'],
  // Postfix: a click on the manager's button opens nothing — the button is drawn and pressed for nothing.
  M14: [patch, 'Find.WindowStack.Add(new Dialog_SlaughterManager(map.GetComponent<ASM_MapComp>()));', ''],
  // Postfix: the vanilla rect is not forgotten in the postfix — it stays set after the tab's frame, and the vanilla call in that
  // rect is still skipped; seen by the harness, which ends the frame without the finalizer (in the game a finalizer runs after every call).
  M15: [patch, /\r?\n[ \t]*vanillaButtonRect = null;(?=\r?\n\s*var buttonRect = GetVanillaButtonRect\(rect\);)/, ''],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-hidden-elements.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
