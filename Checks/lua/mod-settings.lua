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
-- The bridge lists the fields of the settings in its own order (alphabetically, 18.12.2026: confirmGlobalChange,
-- enableLogging, hideVanillaSlaughterButton), not as ASMSettings declares them: every value is taken by the name of its
-- field, never by its number. The window is known by topWindowType and the closed types, not by the number of the windows
-- on the stack: the main menu's own window (Verse.ImmediateWindow) lies there before and after.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"
local N1 = "enableLogging"
local N2 = "hideVanillaSlaughterButton"
local N3 = "confirmGlobalChange"
local WINDOW = "RimWorld.Dialog_ModSettings"

-- The fields of an answer by name: { [name] = value }; a field the answer lacks is absent from the table.
local function byName(children)
    local t = {}
    for _, c in ipairs(children or {}) do
        if c ~= nil and c.name ~= nil then
            t[c.name] = c.value
        end
    end
    return t
end

-- «true, false and true» of the three fields by name; «?» where a field is absent or is not a Boolean.
local function tri(t)
    local function one(n)
        local v = t[n]
        if v == true then
            return "true"
        end
        if v == false then
            return "false"
        end
        return "?"
    end
    return one(N1) .. ", " .. one(N2) .. " and " .. one(N3)
end

local function booleans(t)
    local function one(n)
        local v = t[n]
        return v == true or v == false
    end
    return one(N1) and one(N2) and one(N3)
end

-- 1. what the game holds: three fields, each true or false
local first = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local f = {}
if first.result.success == true then
    f = byName(first.result.root.children)
end
local a = f[N1]
local b = f[N2]
local c = f[N3]
local read = booleans(f)
checks = checks + 1
if first.result.success == true and first.result.topLevelSettingCount == 3 and read then
    rb.print("ok settings read: enableLogging, hideVanillaSlaughterButton and confirmGlobalChange, each true or false (" .. tri(f) .. ")")
else
    failures = failures + 1
    rb.print("FAIL settings read: " .. (first.result.topLevelSettingCount or "?") .. " top level values, " .. tri(f) .. ", true or false " .. (read and "all three" or "not all three") .. " (" .. (first.result.message or (first.message or "no message")) .. ")")
end

-- 2. the window of the settings opens on the window stack and closes: the main menu's window lies there all along
local open = rb.call("rimworld/open_mod_settings", { modId = mod })
local opened = open.result.after or {}
local top = opened.topWindowType or "none"
local beforeCount = (open.result.before or {}).windowCount or "none"
checks = checks + 1
if open.result.success == true and top == WINDOW then
    rb.print("ok settings window: Dialog_ModSettings of the mod is on top of the window stack (" .. (opened.windowCount or "?") .. " windows on the stack, " .. beforeCount .. " before it was opened)")
else
    failures = failures + 1
    rb.print("FAIL settings window: top " .. top .. ", " .. (opened.windowCount or "?") .. " window(s) on the stack, " .. beforeCount .. " before; " .. (open.result.message or (open.message or "no message")))
end
local close = rb.call("rimworld/close_window", { windowType = WINDOW })
local closed = close.result.after or {}
local closedTop = closed.topWindowType or "none"
local closedTypes = close.result.closedWindowTypes or closed.closedWindowTypes or "none"
-- The stack is as it was before the window was opened when both counts are known; the main menu's window stays.
local asBefore = true
if type(beforeCount) == "number" and type(closed.windowCount) == "number" and beforeCount ~= closed.windowCount then
    asBefore = false
end
checks = checks + 1
if close.result.success == true and closedTop ~= WINDOW and asBefore then
    rb.print("ok settings window: closed (" .. tostring(closedTypes) .. "), " .. (closed.windowCount or "?") .. " window(s) left on the stack, as before it was opened")
else
    failures = failures + 1
    rb.print("FAIL settings window: after the close top " .. closedTop .. ", " .. (closed.windowCount or "?") .. " window(s) on the stack against " .. beforeCount .. " before, closed " .. tostring(closedTypes) .. "; " .. (close.result.message or (close.message or "no message")))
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
    local w = {}
    if w1.result.success == true then
        w = byName(w1.result.root.children)
    end
    checks = checks + 1
    if w1.result.success == true and (w1.result.wroteSettings or false) == true and (w1.result.changed or false) == true and w1.result.updateCount == 3 and w[N1] == ra and w[N2] == rb2 and w[N3] == rc then
        rb.print("ok settings write: all three fields reversed and written (wroteSettings, changed, 3 updates)")
    else
        failures = failures + 1
        rb.print("FAIL settings write: " .. (w1.result.message or (w1.message or "no message")) .. ", updates " .. (w1.result.updateCount or 0) .. ", values " .. tri(w) .. ", expected " .. (ra and "true" or "false") .. ", " .. (rb2 and "true" or "false") .. " and " .. (rc and "true" or "false"))
    end

    -- 4. from the file
    local r1 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r = {}
    if r1.result.success == true then
        r = byName(r1.result.root.children)
    end
    checks = checks + 1
    if r1.result.success == true and r[N1] == ra and r[N2] == rb2 and r[N3] == rc then
        rb.print("ok settings reload: the written values are read back from the file")
    else
        failures = failures + 1
        rb.print("FAIL settings reload: " .. (r1.result.message or (r1.message or "the values differ from the written ones")) .. " — " .. tri(r) .. ", expected " .. (ra and "true" or "false") .. ", " .. (rb2 and "true" or "false") .. " and " .. (rc and "true" or "false"))
    end

    -- 5. the originals, written back
    local w2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = a, hideVanillaSlaughterButton = b, confirmGlobalChange = c }, write = true, maxDepth = 2 })
    local r2 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r2v = {}
    if r2.result.success == true then
        r2v = byName(r2.result.root.children)
    end
    checks = checks + 1
    if w2.result.success == true and r2.result.success == true and r2v[N1] == a and r2v[N2] == b and r2v[N3] == c then
        rb.print("ok settings restored: the original values are written and read back")
    else
        failures = failures + 1
        rb.print("FAIL settings restored: " .. (w2.result.message or (r2.result.message or "the values differ from the originals")) .. " — " .. tri(r2v) .. ", expected " .. (a and "true" or "false") .. ", " .. (b and "true" or "false") .. " and " .. (c and "true" or "false"))
    end

    -- 6. without a write: the change lives in memory until the reload
    local w3 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { confirmGlobalChange = rc }, write = false, maxDepth = 2 })
    local r3 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local w3v = {}
    local r3v = {}
    if w3.result.success == true then
        w3v = byName(w3.result.root.children)
    end
    if r3.result.success == true then
        r3v = byName(r3.result.root.children)
    end
    local w3written = true
    if w3.result.wroteSettings == false then
        w3written = false
    end
    checks = checks + 1
    if w3.result.success == true and w3written == false and w3v[N3] == rc and r3.result.success == true and r3v[N1] == a and r3v[N2] == b and r3v[N3] == c then
        rb.print("ok settings without a write: the change of confirmGlobalChange shows in memory, the reload drops it, the other two keep their values")
    else
        failures = failures + 1
        rb.print("FAIL settings without a write: after the update " .. tri(w3v) .. ", after the reload " .. tri(r3v) .. ", expected the change of confirmGlobalChange alone (" .. (rc and "true" or "false") .. ") in memory and " .. (a and "true" or "false") .. ", " .. (b and "true" or "false") .. " and " .. (c and "true" or "false") .. " after the reload")
    end
end

rb.print(checks .. " checks, " .. failures .. " failures")
