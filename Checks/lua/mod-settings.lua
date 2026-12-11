-- mod-settings.lua - the settings of the mod in the live game: ASMSettings holds two switches; both survive a write to disk
-- and a reload; an update without a write is dropped by the reload; the window of the settings opens on the window stack
-- of the game and closes (what the checkbox looks like is not checked: the bridge of 1.7 draws no frames). Needs no map.
--   node Checks/run-game-check.mjs --scenario mod-settings.lua
-- Specs/hidden-elements.md, the rule of storing the switch: the choice is written to the settings and read back. The file
-- keeps its values: the scenario writes the originals back, and the runner returns the game's own file byte for byte after
-- the run.
-- A missing field is an error of the bridge unless it stands left of `or` or in a comparison with nil: every optional field
-- of the bridge is read through `or "none"`.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"

-- 1. what the game holds
local first = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local a = "none"
local b = "none"
local n1 = "absent"
local n2 = "absent"
if first.result.success == true then
    local children = first.result.root.children or {}
    local c1 = children[1]
    local c2 = children[2]
    if c1 ~= nil then
        n1 = c1.name or "?"
        a = c1.value
    end
    if c2 ~= nil then
        n2 = c2.name or "?"
        b = c2.value
    end
end
local read = false
if (a == true or a == false) and (b == true or b == false) then
    read = true
end
checks = checks + 1
if first.result.success == true and first.result.topLevelSettingCount == 2 and n1 == "enableLogging" and n2 == "hideVanillaSlaughterButton" and read then
    rb.print("ok settings read: enableLogging and hideVanillaSlaughterButton, each true or false")
else
    failures = failures + 1
    rb.print("FAIL settings read: " .. n1 .. " and " .. n2 .. ", true or false " .. (read and "both" or "not both"))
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

    -- 3. the reversed values, written to the file
    local w1 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = ra, hideVanillaSlaughterButton = rb2 }, write = true, maxDepth = 2 })
    local w1children = w1.result.root.children or {}
    local w1c1 = w1children[1]
    local w1c2 = w1children[2]
    local w1v1 = "none"
    local w1v2 = "none"
    if w1c1 ~= nil then
        w1v1 = w1c1.value
    end
    if w1c2 ~= nil then
        w1v2 = w1c2.value
    end
    checks = checks + 1
    if w1.result.success == true and (w1.result.wroteSettings or false) == true and (w1.result.changed or false) == true and w1.result.updateCount == 2 and w1v1 == ra and w1v2 == rb2 then
        rb.print("ok settings write: both switches reversed and written (wroteSettings, changed, 2 updates)")
    else
        failures = failures + 1
        rb.print("FAIL settings write: " .. (w1.result.message or (w1.message or "no message")) .. ", updates " .. (w1.result.updateCount or 0) .. ", values " .. (w1v1 == true and "true" or (w1v1 == false and "false" or "?")) .. " and " .. (w1v2 == true and "true" or (w1v2 == false and "false" or "?")) .. ", expected " .. (ra and "true" or "false") .. " and " .. (rb2 and "true" or "false"))
    end

    -- 4. from the file
    local r1 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r1children = r1.result.root.children or {}
    local r1c1 = r1children[1]
    local r1c2 = r1children[2]
    local r1v1 = "none"
    local r1v2 = "none"
    if r1c1 ~= nil then
        r1v1 = r1c1.value
    end
    if r1c2 ~= nil then
        r1v2 = r1c2.value
    end
    checks = checks + 1
    if r1.result.success == true and r1v1 == ra and r1v2 == rb2 then
        rb.print("ok settings reload: the written values are read back from the file")
    else
        failures = failures + 1
        rb.print("FAIL settings reload: " .. (r1.result.message or (r1.message or "the values differ from the written ones")))
    end

    -- 5. the originals, written back
    local w2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = a, hideVanillaSlaughterButton = b }, write = true, maxDepth = 2 })
    local r2 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r2children = r2.result.root.children or {}
    local r2c1 = r2children[1]
    local r2c2 = r2children[2]
    local r2v1 = "none"
    local r2v2 = "none"
    if r2c1 ~= nil then
        r2v1 = r2c1.value
    end
    if r2c2 ~= nil then
        r2v2 = r2c2.value
    end
    checks = checks + 1
    if w2.result.success == true and r2.result.success == true and r2v1 == a and r2v2 == b then
        rb.print("ok settings restored: the original values are written and read back")
    else
        failures = failures + 1
        rb.print("FAIL settings restored: " .. (w2.result.message or (r2.result.message or "the values differ from the originals")))
    end

    -- 6. without a write: the change lives in memory until the reload
    local w3 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = ra }, write = false, maxDepth = 2 })
    local r3 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local w3children = w3.result.root.children or {}
    local w3c1 = w3children[1]
    local r3children = r3.result.root.children or {}
    local r3c1 = r3children[1]
    local r3c2 = r3children[2]
    local w3v1 = "none"
    local r3v1 = "none"
    local r3v2 = "none"
    if w3c1 ~= nil then
        w3v1 = w3c1.value
    end
    if r3c1 ~= nil then
        r3v1 = r3c1.value
    end
    if r3c2 ~= nil then
        r3v2 = r3c2.value
    end
    local w3written = true
    if w3.result.wroteSettings == false then
        w3written = false
    end
    checks = checks + 1
    if w3.result.success == true and w3written == false and w3v1 == ra and r3.result.success == true and r3v1 == a and r3v2 == b then
        rb.print("ok settings without a write: the change shows in memory, the reload drops it")
    else
        failures = failures + 1
        rb.print("FAIL settings without a write: after the update " .. (w3v1 == true and "true" or (w3v1 == false and "false" or "?")) .. ", after the reload " .. (r3v1 == true and "true" or (r3v1 == false and "false" or "?")) .. ", expected " .. (a and "true" or "false"))
    end
end

rb.print(checks .. " checks, " .. failures .. " failures")
