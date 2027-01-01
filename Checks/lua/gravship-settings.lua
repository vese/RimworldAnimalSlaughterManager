-- gravship-settings.lua - the mode of a gravship flight in the live game (Specs/gravship-settings.md; ASM-0095).
-- A scenario by hand: the bridge has no call for a takeoff or a landing, so the player flies the ship between the phases
-- and reads the landing map's settings with their own eyes; the scenario reads the mode from the mod's settings, opens
-- the window of the mod's settings, names the maps and prints the list of what is to be seen at each step.
--   node Checks/run-game-check.mjs --scenario gravship-settings.lua --manual
--   (--version 1.6 for the 1.6 assemblies; the game in English)
-- The phases, each ending with its own "N checks, M failures" (the runner sums them):
--   mode    (3)  the mod's settings are read and hold the field gravshipSettingsMode with one of its three values - or no
--                field at all, which is B (the game writes no value equal to the default); the
--                window of the mod's settings opens on the stack with the row of the mode (its look is for the eye) and
--                closes; the running mods are listed - whether Odyssey is among them is printed;
--   before  (1)  on the launch map, before the takeoff: the mode and the map summary are printed; by hand - give the map
--                settings the stock is to carry (a priority rule, a special rule, another age direction, a "Pregnant" mode
--                of a kind) and note them;
--   flight  (1)  in flight (the takeoff is the player's): the mode is printed; by hand - save and load here, switch the
--                mode in the window of the mod's settings if the switching in flight is what is checked;
--   after   (1)  after the landing (the player's): the mode and the map summary are printed; by hand - open the landing
--                map's settings and compare with the notes of "before" by the list the phase prints (mode A - replaced
--                on any map; B - the map's own stay; C - replaced on a new map alone).
-- The bridge runs a subset of Lua only (Checks/README.md; Tools/lua-subset-check.js): no function definition, no
-- assignment to a field, no length operator - so every answer is read by its own loop over its fields.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"
local FIELD = "gravshipSettingsMode"
local WINDOW = "RimWorld.Dialog_ModSettings"

-- @phase mode
-- 1. the mod's settings hold the field of the mode, with one of its three values - or no field, which is B.
local settings = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local mode = "?"
if settings.result.success == true then
    for _, f in ipairs(settings.result.root.children or {}) do
        if f.name == FIELD then
            if f.value == "StayWithMap" or f.value == "Carry" or f.value == "CarryToNewMap" then
                mode = f.value
            end
        end
    end
end
local fieldName = "none"
if settings.result.success == true then
    for _, f in ipairs(settings.result.root.children or {}) do
        if f.name == FIELD then
            fieldName = FIELD
        end
    end
end
if settings.result.success == true and fieldName == "none" then
    mode = "StayWithMap"
end
checks = checks + 1
if settings.result.success == true and (fieldName == FIELD or mode == "StayWithMap") and mode ~= "?" then
    rb.print("ok mode read: " .. FIELD .. " = " .. mode .. (fieldName == "none" and " (no field in the file: B)" or "") .. " (StayWithMap is B, Carry is A, CarryToNewMap is C)")
else
    failures = failures + 1
    rb.print("FAIL mode read: field " .. fieldName .. ", value " .. mode .. "; " .. (settings.result.message or (settings.message or "no message")))
end

-- 2. the window of the mod's settings opens on the stack and closes: the row of the mode is to be seen under the six
--    checkboxes and above the reset button - by hand.
local open = rb.call("rimworld/open_mod_settings", { modId = mod })
local opened = open.result.after or {}
local top = opened.topWindowType or "none"
checks = checks + 1
if open.result.success == true and top == WINDOW then
    rb.print("ok settings window: Dialog_ModSettings of the mod is on top of the stack - see the row under the checkboxes: the label, the dropdown of the three modes, its tooltip")
else
    failures = failures + 1
    rb.print("FAIL settings window: top " .. top .. "; " .. (open.result.message or (open.message or "no message")))
end
local close = rb.call("rimworld/close_window", { windowType = WINDOW })
local closed = close.result.after or {}
local closedTop = closed.topWindowType or "none"
checks = checks + 1
if close.result.success == true and closedTop ~= WINDOW then
    rb.print("ok settings window: closed")
else
    failures = failures + 1
    rb.print("FAIL settings window: after the close top " .. closedTop)
end

-- 3. the running mods: whether Odyssey is among them is printed (without it no ship flies and the modes do nothing).
local mods = rb.call("rimworld/list_mods", { includeInactive = false })
local odyssey = "not running"
if mods.result.success == true then
    for _, m in ipairs(mods.result.mods or {}) do
        if (m.id or m.packageId or "?") == "ludeon.rimworld.odyssey" then
            odyssey = "running"
        end
    end
end
rb.print("note Odyssey: " .. odyssey .. " - without it the modes do nothing: the row stays in the window")
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase before
-- On the launch map, before the takeoff: the mode and the map. By hand: give this map's settings what the stock is to
-- carry - a priority rule of a kind, a special rule, another age direction of a kind, a "Pregnant" mode of a kind - and
-- note them; take off with the gravship (a gravengine on substructure, "Start gravship launch").
local settingsB = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local modeB = "?"
local foundB = false
if settingsB.result.success == true then
    for _, f in ipairs(settingsB.result.root.children or {}) do
        if f.name == FIELD then
            foundB = true

            if f.value == "StayWithMap" or f.value == "Carry" or f.value == "CarryToNewMap" then
                modeB = f.value
            end
        end
    end
end

if settingsB.result.success == true and not foundB then
    modeB = "StayWithMap"
end
local summaryB = rb.call("rimworld/get_map_summary", {})
local mapsB = summaryB.result.mapCount or "?"
checks = checks + 1
if settingsB.result.success == true and modeB ~= "?" then
    rb.print("ok before the takeoff: mode " .. modeB .. (foundB and "" or " (no field in the file: B)") .. ", maps " .. mapsB)
else
    failures = failures + 1
    rb.print("FAIL before the takeoff: mode " .. modeB)
end
rb.print("by hand before the launch: set a priority rule, a special rule, another age direction and a Pregnant mode of a kind on this map; note them; launch the ship")
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase flight
-- In flight: the mode may be switched - by hand, in the window of the mod's settings; the stock was taken at the launch
-- whatever the mode was. By hand: save and load here (the stock is to survive the load: the landing map still gets it).
local settingsF = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local modeF = "?"
local foundF = false
if settingsF.result.success == true then
    for _, f in ipairs(settingsF.result.root.children or {}) do
        if f.name == FIELD then
            foundF = true

            if f.value == "StayWithMap" or f.value == "Carry" or f.value == "CarryToNewMap" then
                modeF = f.value
            end
        end
    end
end

if settingsF.result.success == true and not foundF then
    modeF = "StayWithMap"
end
checks = checks + 1
if settingsF.result.success == true and modeF ~= "?" then
    rb.print("ok in flight: mode " .. modeF .. (foundF and "" or " (no field in the file: B)") .. " - the landing goes by the mode at the landing")
else
    failures = failures + 1
    rb.print("FAIL in flight: mode " .. modeF)
end
rb.print("by hand in flight: save and load; switch the mode in the window of the mod's settings if the switching is what is checked; land")
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase after
-- After the landing: compare the landing map's settings with the notes of "before". Mode A (Carry): replaced on any map.
-- Mode B (StayWithMap): the landing map's own settings stay. Mode C (CarryToNewMap): replaced on a new map alone.
local settingsA = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local modeA = "?"
local foundA = false
if settingsA.result.success == true then
    for _, f in ipairs(settingsA.result.root.children or {}) do
        if f.name == FIELD then
            foundA = true

            if f.value == "StayWithMap" or f.value == "Carry" or f.value == "CarryToNewMap" then
                modeA = f.value
            end
        end
    end
end

if settingsA.result.success == true and not foundA then
    modeA = "StayWithMap"
end
local summaryA = rb.call("rimworld/get_map_summary", {})
local mapsA = summaryA.result.mapCount or "?"
checks = checks + 1
if settingsA.result.success == true and modeA ~= "?" then
    rb.print("ok after the landing: mode " .. modeA .. (foundA and "" or " (no field in the file: B)") .. ", maps " .. mapsA)
else
    failures = failures + 1
    rb.print("FAIL after the landing: mode " .. modeA)
end
rb.print("by hand after the landing: open the landing map's kind settings and the manager window")
rb.print("  - A (Carry): the notes of before are here - rules, special rules, age directions, Pregnant modes; the map's own settings are gone")
rb.print("  - B (StayWithMap): the landing map's settings are its own, nothing of the notes came")
rb.print("  - C (CarryToNewMap): on a new map as A, on an existing map as B")
rb.print("  - the launch map keeps its settings; the vanilla limits came with the ship in every mode")
rb.print("  - the slaughter list follows at once; no error in the log")
rb.print(checks .. " checks, " .. failures .. " failures")
