-- mod-settings.lua - the settings of the mod in the live game: ASMSettings holds three fields, the switches
-- enableLogging and hideVanillaSlaughterButton and the switch of the asking before a global change, confirmGlobalChange;
-- each survives a write to disk and a reload; an update without a write is dropped by the reload; the window of the
-- settings opens on the window stack of the game and closes (what the checkboxes look like is not checked: the bridge of
-- 1.7 draws no frames). Needs no map.
--   node Checks/run-game-check.mjs --scenario mod-settings.lua
-- Specs/hidden-elements.md, the rule of storing the switch, and Specs/kind-settings.md, the rule of the asking in the
-- settings of the mod: the choice is written to the settings and read back. The file keeps its values: the scenario writes
-- the originals back, and the runner returns the game's own file byte for byte after the run.
-- A missing field is an error of the bridge unless it stands left of `or` or in a comparison with nil: every optional field
-- of the bridge is read through `or "none"`.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"
local N1 = "enableLogging"
local N2 = "hideVanillaSlaughterButton"
local N3 = "confirmGlobalChange"

-- 1. what the game holds: three fields, in the order of ASMSettings
local first = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local a = "none"
local b = "none"
local c = "none"
local n1 = "absent"
local n2 = "absent"
local n3 = "absent"
if first.result.success == true then
    local children = first.result.root.children or {}
    local c1 = children[1]
    local c2 = children[2]
    local c3 = children[3]
    if c1 ~= nil then
        n1 = c1.name or "?"
        a = c1.value
    end
    if c2 ~= nil then
        n2 = c2.name or "?"
        b = c2.value
    end
    if c3 ~= nil then
        n3 = c3.name or "?"
        c = c3.value
    end
end
local read = false
if (a == true or a == false) and (b == true or b == false) and (c == true or c == false) then
    read = true
end
checks = checks + 1
if first.result.success == true and first.result.topLevelSettingCount == 3 and n1 == N1 and n2 == N2 and n3 == N3 and read then
    rb.print("ok settings read: enableLogging, hideVanillaSlaughterButton and confirmGlobalChange, each true or false")
else
    failures = failures + 1
    rb.print("FAIL settings read: " .. n1 .. ", " .. n2 .. " and " .. n3 .. ", true or false " .. (read and "all three" or "not all three"))
end
-- 2. the window of the settings opens on the window stack and closes
local open = rb.call("rimworld/open_mod_settings", { modId = mod })
local opened = open.result.after
local top = opened.topWindowType or "?"
local openedCount = opened.windowCount or 0
local kind = "?"
local handle = "?"
local firstWindow = opened.windows[1]
if firstWindow ~= nil then
    kind = firstWindow.semanticKind or "?"
    local details = firstWindow.semanticDetails or {}
    local windowMod = details.mod or {}
    handle = windowMod.handleTypeName or "?"
end
checks = checks + 1
if open.result.success == true and top == "RimWorld.Dialog_ModSettings" and openedCount == 1 and kind == "mod_settings_dialog" and handle == "ASMMod" then
    rb.print("ok settings window: Dialog_ModSettings of ASMMod is on top of the window stack")
else
    failures = failures + 1
    rb.print("FAIL settings window: top " .. top .. ", windows " .. openedCount .. ", " .. kind .. " of " .. handle)
end
local close = rb.call("rimworld/close_window", { windowType = "RimWorld.Dialog_ModSettings" })
local closedCount = close.result.after.windowCount or 0
checks = checks + 1
if close.result.success == true and closedCount == 0 then
    rb.print("ok settings window: closed, the window stack is empty")
else
    failures = failures + 1
    rb.print("FAIL settings window: after the close " .. closedCount .. " window(s) on the stack")
end

if read then
    local ra = true
    if a == true then
        ra = false
    end
    local rb2 = true
    if b == true then
        rb2 = false
    end
    local rc = true
    if c == true then
        rc = false
    end

    -- 3. the reversed values, written to the file
    local w1 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = ra, hideVanillaSlaughterButton = rb2, confirmGlobalChange = rc }, write = true, maxDepth = 2 })
    local w1children = w1.result.root.children or {}
    local w1v1 = "none"
    local w1v2 = "none"
    local w1v3 = "none"
    if w1children[1] ~= nil then
        w1v1 = w1children[1].value
    end
    if w1children[2] ~= nil then
        w1v2 = w1children[2].value
    end
    if w1children[3] ~= nil then
        w1v3 = w1children[3].value
    end
    checks = checks + 1
    if w1.result.success == true and (w1.result.wroteSettings or false) == true and (w1.result.changed or false) == true and w1.result.updateCount == 3 and w1v1 == ra and w1v2 == rb2 and w1v3 == rc then
        rb.print("ok settings write: all three fields reversed and written (wroteSettings, changed, 3 updates)")
    else
        failures = failures + 1
        rb.print("FAIL settings write: " .. (w1.result.message or (w1.message or "no message")) .. ", updates " .. (w1.result.updateCount or 0) .. ", values " .. (w1v1 == true and "true" or (w1v1 == false and "false" or "?")) .. ", " .. (w1v2 == true and "true" or (w1v2 == false and "false" or "?")) .. " and " .. (w1v3 == true and "true" or (w1v3 == false and "false" or "?")) .. ", expected " .. (ra and "true" or "false") .. ", " .. (rb2 and "true" or "false") .. " and " .. (rc and "true" or "false"))
    end

    -- 4. from the file
    local r1 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r1children = r1.result.root.children or {}
    local r1v1 = "none"
    local r1v2 = "none"
    local r1v3 = "none"
    if r1children[1] ~= nil then
        r1v1 = r1children[1].value
    end
    if r1children[2] ~= nil then
        r1v2 = r1children[2].value
    end
    if r1children[3] ~= nil then
        r1v3 = r1children[3].value
    end
    checks = checks + 1
    if r1.result.success == true and r1v1 == ra and r1v2 == rb2 and r1v3 == rc then
        rb.print("ok settings reload: the written values are read back from the file")
    else
        failures = failures + 1
        rb.print("FAIL settings reload: " .. (r1.result.message or (r1.message or "the values differ from the written ones")))
    end

    -- 5. the originals, written back
    local w2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = a, hideVanillaSlaughterButton = b, confirmGlobalChange = c }, write = true, maxDepth = 2 })
    local r2 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r2children = r2.result.root.children or {}
    local r2v1 = "none"
    local r2v2 = "none"
    local r2v3 = "none"
    if r2children[1] ~= nil then
        r2v1 = r2children[1].value
    end
    if r2children[2] ~= nil then
        r2v2 = r2children[2].value
    end
    if r2children[3] ~= nil then
        r2v3 = r2children[3].value
    end
    checks = checks + 1
    if w2.result.success == true and r2.result.success == true and r2v1 == a and r2v2 == b and r2v3 == c then
        rb.print("ok settings restored: the original values are written and read back")
    else
        failures = failures + 1
        rb.print("FAIL settings restored: " .. (w2.result.message or (r2.result.message or "the values differ from the originals")))
    end

    -- 6. without a write: the change lives in memory until the reload
    local w3 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { confirmGlobalChange = rc }, write = false, maxDepth = 2 })
    local r3 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local w3children = w3.result.root.children or {}
    local r3children = r3.result.root.children or {}
    local w3v3 = "none"
    local r3v1 = "none"
    local r3v2 = "none"
    local r3v3 = "none"
    if w3children[3] ~= nil then
        w3v3 = w3children[3].value
    end
    if r3children[1] ~= nil then
        r3v1 = r3children[1].value
    end
    if r3children[2] ~= nil then
        r3v2 = r3children[2].value
    end
    if r3children[3] ~= nil then
        r3v3 = r3children[3].value
    end
    local w3written = true
    if w3.result.wroteSettings == false then
        w3written = false
    end
    checks = checks + 1
    if w3.result.success == true and w3written == false and w3v3 == rc and r3.result.success == true and r3v1 == a and r3v2 == b and r3v3 == c then
        rb.print("ok settings without a write: the change of confirmGlobalChange shows in memory, the reload drops it, the other two keep their values")
    else
        failures = failures + 1
        rb.print("FAIL settings without a write: after the update " .. (w3v3 == true and "true" or (w3v3 == false and "false" or "?")) .. ", after the reload " .. (r3v1 == true and "true" or (r3v1 == false and "false" or "?")) .. ", " .. (r3v2 == true and "true" or (r3v2 == false and "false" or "?")) .. " and " .. (r3v3 == true and "true" or (r3v3 == false and "false" or "?")) .. ", expected " .. (a and "true" or "false") .. ", " .. (b and "true" or "false") .. " and " .. (c and "true" or "false"))
    end
end

rb.print(checks .. " checks, " .. failures .. " failures")
