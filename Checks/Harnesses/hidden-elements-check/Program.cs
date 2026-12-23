// The vanilla "Manage auto-slaughter" button hidden from the Animals tab — Specs/hidden-elements.md — on the real
// assembly outside the game: the checkbox of the mod's settings window («Чекбокс») and the setting in the file of the
// mod's settings («Хранение»), the manager's button in the place of the vanilla one («Скрытая кнопка») and beside it
// («Видимая кнопка»), and what the hiding does not touch (the invariants). The game's assemblies are stand-ins: the
// settings window is drawn through the mod's entry class and the game's Listing_Standard, and the tab is drawn as
// Harmony runs it — the patch's prefix, the vanilla call of Widgets.ButtonText, the patch's postfix. Nothing is
// drawn: the stand-ins remember the calls the game would get and their arguments, and answer the clicks queued on
// the labels. The look of the checkbox, of its tooltip and of the two buttons is the game's.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using ASM;
using UnityEngine;
using Verse;

var failures = 0;
var checks = 0;

void Check(string name, bool actual, bool expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {(actual ? "yes" : "no")}{(actual == expected ? "" : $", expected {(expected ? "yes" : "no")}")}");
}

void Same(string name, string actual, string expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {actual}{(actual == expected ? "" : $", expected {expected}")}");
}

void Count(string name, int actual, int expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {actual}{(actual == expected ? "" : $", expected {expected}")}");
}

// The labels the buttons and the checkbox go by: the stand-in's Translate gives the key back.
var vanillaLabel = "ManageAutoSlaughter";
var managerLabel = ASMKeys.Manage;
var boxLabel = ASMKeys.SettingHideVanillaSlaughterButton;
var boxTip = ASMKeys.SettingHideVanillaSlaughterButtonDesc;

Console.WriteLine("Чекбокс: the checkbox of the mod's settings window");
// The mod's entry class as the game builds it: its constructor asks the game for the settings (a fresh object here).
var mod = new ASMMod(null!);
ASMMod.Settings = new ASMSettings();
Check("by default the vanilla button is not hidden", new ASMSettings().hideVanillaSlaughterButton, false);

// The window of the mod's settings, drawn as the game draws it — one frame of its listing.
void DrawSettings()
{
    Listing_Standard.Clicks.Clear();
    mod.DoSettingsWindowContents(new Rect(0f, 0f, 400f, 600f));
}

DrawSettings();
Check("the window shows its checkbox under the label of the setting, off", Listing_Standard.Boxes.Any(box => box.Label == boxLabel && !box.Ticked), true);
Check("…with the description of the rule as its tooltip", Listing_Standard.Tips.Any(tip => tip.Label == boxLabel && tip.Tooltip == boxTip), true);
ASMMod.Settings.hideVanillaSlaughterButton = true;
DrawSettings();
Check("…and shown on once the setting is on", Listing_Standard.Boxes.Any(box => box.Label == boxLabel && box.Ticked), true);

Console.WriteLine("Хранение: the setting in the file of the mod's settings");
ASMMod.Settings = new ASMSettings();
Listing_Standard.Clicks.Add(boxLabel);
mod.DoSettingsWindowContents(new Rect(0f, 0f, 400f, 600f));
Check("a click on the checkbox turns the setting on", ASMMod.Settings.hideVanillaSlaughterButton, true);
var settings = new ASMSettings();
var saved = Scribe_Values.Save(settings.ExposeData);
Check("the value by default is not written to the file", saved.ContainsKey("hideVanillaSlaughterButton"), false);
settings.hideVanillaSlaughterButton = true;
saved = Scribe_Values.Save(settings.ExposeData);
Check("turned on, it is written under its name", saved.TryGetValue("hideVanillaSlaughterButton", out var written) && written is true, true);
var loaded = new ASMSettings();
Scribe_Values.Load(saved, loaded.ExposeData);
Check("and read back after a restart of the game", loaded.hideVanillaSlaughterButton, true);
var before = new ASMSettings();
Scribe_Values.Load(new Dictionary<string, object?> { ["enableLogging"] = true }, before.ExposeData);
Check("a file from before the setting is read without an error — the button is not hidden", before.hideVanillaSlaughterButton, false);
var hidden = new ASMSettings { hideVanillaSlaughterButton = true };
Scribe_Values.Load(new Dictionary<string, object?> { ["hideVanillaSlaughterButton"] = false }, hidden.ExposeData);
Check("…and an explicit off in the file turns a hidden button back to shown", hidden.hideVanillaSlaughterButton, false);

// The rect of the tab as the game gives it to its window, and the vanilla button in it (MainTabWindow_Animals:
// min(width, 260) wide, 32 high). The narrow tab is too narrow for both buttons.
var tab = new Rect(10f, 20f, 1000f, 600f);
var vanilla = new Rect(10f, 20f, 260f, 32f);
var narrow = new Rect(10f, 20f, 200f, 600f);
var vanillaNarrow = new Rect(10f, 20f, 200f, 32f);

// What the tab's frame left with the stand-in's Widget: the buttons drawn since the last clearing.
string GetDrawn() => Widgets.Buttons.Count == 1 ? $"{Widgets.Buttons[0].Rect} '{Widgets.Buttons[0].Label}'" : $"{Widgets.Buttons.Count} buttons";

Find.WindowStack.Windows.Clear();
Widgets.Clicks.Clear();

Console.WriteLine("Скрытая кнопка: the vanilla button hidden, the manager's in its place");
ASMMod.Settings.hideVanillaSlaughterButton = true;

// The frame as Harmony runs it: the patch's prefix, the tab's own call of the vanilla button — it asks the patch's
// second prefix whether it runs —, the patch's postfix.
Widgets.Buttons.Clear();
Patch_AnimalsTab_Button.Prefix(tab);
Check("while the setting is on, the tab's call of the vanilla button is skipped — it is neither drawn nor pressed", Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanilla, vanillaLabel), false);
Patch_AnimalsTab_Button.Postfix(tab);
Same("…and the manager's button is drawn once, on the rect of the vanilla one — the top left of the tab", GetDrawn(), $"{vanilla} '{managerLabel}'");

Widgets.Buttons.Clear();
Patch_AnimalsTab_Button.Prefix(narrow);
Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanillaNarrow, vanillaLabel);
Patch_AnimalsTab_Button.Postfix(narrow);
Same("…on a narrow tab as wide as the tab, as the vanilla button is", GetDrawn(), $"{vanillaNarrow} '{managerLabel}'");

Console.WriteLine("Видимая кнопка: the vanilla button shown, the manager's beside it");
ASMMod.Settings.hideVanillaSlaughterButton = false;
Widgets.Buttons.Clear();
Patch_AnimalsTab_Button.Prefix(tab);
Check("while the setting is off, the tab's call of the vanilla button is not skipped — the button is drawn", Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanilla, vanillaLabel), true);
Patch_AnimalsTab_Button.Postfix(tab);
Same("…and the manager's button stands to the right of it, a gap after", GetDrawn(), $"{new Rect(tab.x + vanilla.width + UIConstants.GapY, tab.y, vanilla.width, vanilla.height)} '{managerLabel}'");

Widgets.Buttons.Clear();
Patch_AnimalsTab_Button.Prefix(narrow);
Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanillaNarrow, vanillaLabel);
Patch_AnimalsTab_Button.Postfix(narrow);
Count("…on a tab too narrow for both buttons the manager's button is not drawn", Widgets.Buttons.Count, 0);

Console.WriteLine("Инварианты: only that one call and only while the tab itself draws — the manager's button works either way");
ASMMod.Settings.hideVanillaSlaughterButton = true;
Patch_AnimalsTab_Button.Prefix(tab);
Check("a button with another label in the same rect is not skipped", Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanilla, managerLabel), true);
Patch_AnimalsTab_Button.Prefix(tab);
Check("…nor the vanilla label in another rect", Patch_AnimalsTab_Button.SkipHiddenVanillaButton(new Rect(300f, 20f, 260f, 32f), vanillaLabel), true);
Patch_AnimalsTab_Button.Prefix(tab);
Patch_AnimalsTab_Button.Finalizer();
Check("…nor the vanilla call once the tab's own code has thrown: the finalizer forgets the rect", Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanilla, vanillaLabel), true);
Widgets.Buttons.Clear();
Patch_AnimalsTab_Button.Prefix(tab);
Patch_AnimalsTab_Button.Postfix(tab);
Check("…nor after the tab's frame: the postfix forgets the rect", Patch_AnimalsTab_Button.SkipHiddenVanillaButton(vanilla, vanillaLabel), true);

// The manager's window needs a map with the mod's component on it (as mapwindow-check builds it).
var map = new Map();
map.components.Add(new ASM_MapComp(map));

// The tab's frame with a click queued on the manager's button.
void ClickManager()
{
    Find.WindowStack.Windows.Clear();
    Find.CurrentMap = map;
    Widgets.Buttons.Clear();
    Widgets.Clicks.Clear();
    Widgets.Clicks.Add(managerLabel);
    Patch_AnimalsTab_Button.Prefix(tab);
    Patch_AnimalsTab_Button.Postfix(tab);
}

ClickManager();
Count("a click on the manager's button opens the manager's window with the vanilla button hidden", Find.WindowStack.Windows.OfType<Dialog_SlaughterManager>().Count(), 1);
ASMMod.Settings.hideVanillaSlaughterButton = false;
ClickManager();
Count("…and with the vanilla button shown", Find.WindowStack.Windows.OfType<Dialog_SlaughterManager>().Count(), 1);
Find.WindowStack.Windows.Clear();
Widgets.Clicks.Clear();
Patch_AnimalsTab_Button.Prefix(tab);
Patch_AnimalsTab_Button.Postfix(tab);
Count("…while without a click no window opens", Find.WindowStack.Windows.Count, 0);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
