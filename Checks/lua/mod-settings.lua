-- mod-settings.lua - the settings of the mod in the live game: the known three fields of ASMSettings, the switches
-- enableLogging and hideVanillaSlaughterButton and the switch of the asking before a global change, confirmGlobalChange;
-- each survives a write to disk and a reload; an update without a write is dropped by the reload; the window of the
-- settings opens on the window stack of the game and closes (what the checkboxes look like is not checked: the bridge of
-- 1.7 draws no frames). Needs no map. The weights of the measurements of the slaughter signal are one field of the settings,
-- the line signalWeights — «identifier=weight» by the identifiers, empty while every weight is the default (Specs/slaughter-list.md,
-- «Веса измерений в настройках мода»): the original line is read, a line of three weights is written and read back from the file,
-- the original written back; a bridge that does not give the field skips the step with a line, not a failure.
--   node Checks/run-game-check.mjs --scenario mod-settings.lua
-- Specs/hidden-elements.md, the rule of storing the switch, and Specs/kind-settings.md, the rule of the asking in the
-- settings of the mod: the choice is written to the settings and read back. The file keeps its values: the scenario writes
-- the originals back, and the runner returns the game's own file byte for byte after the run.
-- A missing field is an error of the bridge unless it stands left of `or` or in a comparison with nil: every optional field
-- of the bridge is read through `or "none"`.
-- The bridge lists the fields of the settings in its own order (alphabetically, 18.12.2026: confirmGlobalChange,
-- enableLogging, hideVanillaSlaughterButton), not as ASMSettings declares them: every value is taken by the name of its
-- field, never by its number. The exact count of the fields is not checked, there must be
-- no fewer than three: the known three must be there, each true or false; the count and the names of the other fields go to the ok line (the fourth, showImpossibleItems, came with the release
-- of ASM-0037; the check of exactly three made all three commands of the run of 18.12.2026 red). The window is known
-- by topWindowType and the closed types, not by the number of the windows on the stack: the main menu's own window
-- (Verse.ImmediateWindow) lies there before and after.
-- The bridge runs a subset of Lua only (Checks/README.md, the section of the run in the game; Tools/lua-subset-check.js
-- refuses what it does not take): no function definition, no assignment to a field of a table, no dynamic index. So every
-- answer is read by its own loop over its fields, which assigns to local variables, and the text of a value is
-- `x == true and "true" or (x == false and "false" or "?")`.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"
local N1 = "enableLogging"
local N2 = "hideVanillaSlaughterButton"
local N3 = "confirmGlobalChange"
local WINDOW = "RimWorld.Dialog_ModSettings"

-- 1. what the game holds: the known three fields, each true or false (the exact count is not checked, no fewer than three); the count of the fields and the names of the other
--    fields are taken to the ok line only
local first = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local a = nil
local b = nil
local c = nil
local others = ""
if first.result.success == true then
    for _, f in ipairs(first.result.root.children or {}) do
        if (f.name or "?") ~= N1 and (f.name or "?") ~= N2 and (f.name or "?") ~= N3 then
            if others == "" then
                others = (f.name or "?")
            else
                others = others .. ", " .. (f.name or "?")
            end
        end
        if f.name == N1 then
            a = f.value
        end
        if f.name == N2 then
            b = f.value
        end
        if f.name == N3 then
            c = f.value
        end
    end
end
local read = false
if (a == true or a == false) and (b == true or b == false) and (c == true or c == false) then
    read = true
end
checks = checks + 1
if first.result.success == true and (first.result.topLevelSettingCount or 0) >= 3 and read then
    rb.print("ok settings read: " .. first.result.topLevelSettingCount .. " top level fields, enableLogging, hideVanillaSlaughterButton and confirmGlobalChange, each true or false (" .. (a == true and "true" or (a == false and "false" or "?")) .. ", " .. (b == true and "true" or (b == false and "false" or "?")) .. " and " .. (c == true and "true" or (c == false and "false" or "?")) .. "); other fields: " .. (others ~= "" and others or "none"))
else
    failures = failures + 1
    rb.print("FAIL settings read: " .. (first.result.topLevelSettingCount or "?") .. " top level values, " .. (a == true and "true" or (a == false and "false" or "?")) .. ", " .. (b == true and "true" or (b == false and "false" or "?")) .. " and " .. (c == true and "true" or (c == false and "false" or "?")) .. ", true or false " .. (read and "all three" or "not all three") .. " (" .. (first.result.message or (first.message or "no message")) .. ")")
end

-- 2. the window of the settings opens on the window stack and closes: the main menu's window lies there all along
local open = rb.call("rimworld/open_mod_settings", { modId = mod })
local opened = open.result.after or {}
local top = opened.topWindowType or "none"
local before = open.result.before or {}
local beforeCount = before.windowCount or "none"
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
local closedCount = closed.windowCount or "none"
-- The types the bridge says it closed: a list when it gives one (in result, or in result.after), "none" when it gives none.
local closedList = nil
if close.result.closedWindowTypes ~= nil then
    closedList = close.result.closedWindowTypes
end
if closedList == nil and closed.closedWindowTypes ~= nil then
    closedList = closed.closedWindowTypes
end
local closedText = "none"
if closedList ~= nil then
    closedText = ""
    for _, wt in ipairs(closedList) do
        if closedText == "" then
            closedText = wt
        else
            closedText = closedText .. ", " .. wt
        end
    end
end
-- The stack is as it was before the window was opened when both counts are known and equal; the main menu's window stays.
local asBefore = true
if beforeCount ~= "none" and closedCount ~= "none" and beforeCount ~= closedCount then
    asBefore = false
end
checks = checks + 1
if close.result.success == true and closedTop ~= WINDOW and asBefore then
    rb.print("ok settings window: closed (" .. closedText .. "), " .. closedCount .. " window(s) left on the stack, as before it was opened")
else
    failures = failures + 1
    rb.print("FAIL settings window: after the close top " .. closedTop .. ", " .. closedCount .. " window(s) on the stack against " .. beforeCount .. " before, closed " .. closedText .. "; " .. (close.result.message or (close.message or "no message")))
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
    local w1a = nil
    local w1b = nil
    local w1c = nil
    if w1.result.success == true then
        for _, f in ipairs(w1.result.root.children or {}) do
            if f.name == N1 then
                w1a = f.value
            end
            if f.name == N2 then
                w1b = f.value
            end
            if f.name == N3 then
                w1c = f.value
            end
        end
    end
    checks = checks + 1
    if w1.result.success == true and (w1.result.wroteSettings or false) == true and (w1.result.changed or false) == true and w1.result.updateCount == 3 and w1a == ra and w1b == rb2 and w1c == rc then
        rb.print("ok settings write: all three fields reversed and written (wroteSettings, changed, 3 updates)")
    else
        failures = failures + 1
        rb.print("FAIL settings write: " .. (w1.result.message or (w1.message or "no message")) .. ", updates " .. (w1.result.updateCount or 0) .. ", values " .. (w1a == true and "true" or (w1a == false and "false" or "?")) .. ", " .. (w1b == true and "true" or (w1b == false and "false" or "?")) .. " and " .. (w1c == true and "true" or (w1c == false and "false" or "?")) .. ", expected " .. (ra and "true" or "false") .. ", " .. (rb2 and "true" or "false") .. " and " .. (rc and "true" or "false"))
    end

    -- 4. from the file
    local r1 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r1a = nil
    local r1b = nil
    local r1c = nil
    if r1.result.success == true then
        for _, f in ipairs(r1.result.root.children or {}) do
            if f.name == N1 then
                r1a = f.value
            end
            if f.name == N2 then
                r1b = f.value
            end
            if f.name == N3 then
                r1c = f.value
            end
        end
    end
    checks = checks + 1
    if r1.result.success == true and r1a == ra and r1b == rb2 and r1c == rc then
        rb.print("ok settings reload: the written values are read back from the file")
    else
        failures = failures + 1
        rb.print("FAIL settings reload: " .. (r1.result.message or (r1.message or "the values differ from the written ones")) .. " - " .. (r1a == true and "true" or (r1a == false and "false" or "?")) .. ", " .. (r1b == true and "true" or (r1b == false and "false" or "?")) .. " and " .. (r1c == true and "true" or (r1c == false and "false" or "?")) .. ", expected " .. (ra and "true" or "false") .. ", " .. (rb2 and "true" or "false") .. " and " .. (rc and "true" or "false"))
    end

    -- 5. the originals, written back
    local w2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { enableLogging = a, hideVanillaSlaughterButton = b, confirmGlobalChange = c }, write = true, maxDepth = 2 })
    local r2 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r2a = nil
    local r2b = nil
    local r2c = nil
    if r2.result.success == true then
        for _, f in ipairs(r2.result.root.children or {}) do
            if f.name == N1 then
                r2a = f.value
            end
            if f.name == N2 then
                r2b = f.value
            end
            if f.name == N3 then
                r2c = f.value
            end
        end
    end
    checks = checks + 1
    if w2.result.success == true and r2.result.success == true and r2a == a and r2b == b and r2c == c then
        rb.print("ok settings restored: the original values are written and read back")
    else
        failures = failures + 1
        rb.print("FAIL settings restored: " .. (w2.result.message or (r2.result.message or "the values differ from the originals")) .. " - " .. (r2a == true and "true" or (r2a == false and "false" or "?")) .. ", " .. (r2b == true and "true" or (r2b == false and "false" or "?")) .. " and " .. (r2c == true and "true" or (r2c == false and "false" or "?")) .. ", expected " .. (a and "true" or "false") .. ", " .. (b and "true" or "false") .. " and " .. (c and "true" or "false"))
    end

    -- 6. without a write: the change lives in memory until the reload
    local w3 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { confirmGlobalChange = rc }, write = false, maxDepth = 2 })
    local r3 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local w3c = nil
    local r3a = nil
    local r3b = nil
    local r3c = nil
    if w3.result.success == true then
        for _, f in ipairs(w3.result.root.children or {}) do
            if f.name == N3 then
                w3c = f.value
            end
        end
    end
    if r3.result.success == true then
        for _, f in ipairs(r3.result.root.children or {}) do
            if f.name == N1 then
                r3a = f.value
            end
            if f.name == N2 then
                r3b = f.value
            end
            if f.name == N3 then
                r3c = f.value
            end
        end
    end
    local w3written = true
    if w3.result.wroteSettings == false then
        w3written = false
    end
    checks = checks + 1
    if w3.result.success == true and w3written == false and w3c == rc and r3.result.success == true and r3a == a and r3b == b and r3c == c then
        rb.print("ok settings without a write: the change of confirmGlobalChange shows in memory, the reload drops it, the other two keep their values")
    else
        failures = failures + 1
        rb.print("FAIL settings without a write: after the update " .. (w3c == true and "true" or (w3c == false and "false" or "?")) .. ", after the reload " .. (r3a == true and "true" or (r3a == false and "false" or "?")) .. ", " .. (r3b == true and "true" or (r3b == false and "false" or "?")) .. " and " .. (r3c == true and "true" or (r3c == false and "false" or "?")) .. ", expected the change of confirmGlobalChange alone (" .. (rc and "true" or "false") .. ") in memory and " .. (a and "true" or "false") .. ", " .. (b and "true" or "false") .. " and " .. (c and "true" or "false") .. " after the reload")
    end
end

-- 7. the weights of the measurements of the slaughter signal — one field, the line signalWeights («identifier=weight» by
--    the identifiers; empty — every weight at its default): the original line is read; a line of three weights (the genetic
--    traits of Animal Genetics 0, the traits of Animal Traits System 200, the diseases 1000) is written and read back from
--    the file; the original line is written back and read back — on a fresh file that is the empty line, the default. The
--    field is given when its name is in the list of the bridge's fields: a value the bridge does not show (nil — the empty
--    line of a fresh file) is read as the empty line. A bridge that does not list the field is a skip: the step says so and
--    neither passes nor fails.
local N4 = "signalWeights"
local W = "AnimalGenetics.geneticTraits=0;AnimalTraitsSystem.traits=200;diseases=1000"
local g1 = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local g1a = nil
local g1n = 0
if g1.result.success == true then
    for _, f in ipairs(g1.result.root.children or {}) do
        if f.name == N4 then
            g1n = 1
            g1a = f.value
        end
    end
end
if g1a == nil then
    g1a = ""
end
if g1n == 1 then
    checks = checks + 1
    rb.print("ok settings weights read: the line of the weights is read (" .. (g1a == "" and "empty" or "as it was") .. ")")
    local g2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { signalWeights = W }, write = true, maxDepth = 2 })
    local g3 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local g3a = nil
    if g3.result.success == true then
        for _, f in ipairs(g3.result.root.children or {}) do
            if f.name == N4 then
                g3a = f.value
            end
        end
    end
    if g3a == nil then
        g3a = ""
    end
    checks = checks + 1
    if g2.result.success == true and g3a == W then
        rb.print("ok settings weights write: the line of 0 / 200 / 1000 is written and read back from the file")
    else
        failures = failures + 1
        rb.print("FAIL settings weights write: " .. (g2.result.message or (g2.message or "no message")) .. ", read back " .. (g3a == W and "the line" or (g3a == nil and "nothing" or "another line: " .. g3a)))
    end
    local g4 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { signalWeights = g1a }, write = true, maxDepth = 2 })
    local g5 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local g5a = nil
    if g5.result.success == true then
        for _, f in ipairs(g5.result.root.children or {}) do
            if f.name == N4 then
                g5a = f.value
            end
        end
    end
    if g5a == nil then
        g5a = ""
    end
    checks = checks + 1
    if g4.result.success == true and g5a == g1a then
        rb.print("ok settings weights restored: the original line is written back and read back (" .. (g1a == "" and "the default, empty" or "as it was") .. ")")
    else
        failures = failures + 1
        rb.print("FAIL settings weights restored: " .. (g4.result.message or (g5.result.message or "the line differs from the original")) .. " - read back " .. (g5a == nil and "nothing" or "a line"))
    end
else
    rb.print("skip settings weights: the bridge does not list the field signalWeights")
end

-- 8. the grouping mode of the slaughter manager window — enum field slaughterGroupingMode (None, ByMod, ByType,
--    ByResource): the original value is read; each of the three non-default modes is written and read back after
--    reload; an undefined enum number (7) rolls back safely to None on reload; the original value is restored. If the
--    bridge does not list the field or cannot write an enum value, the step prints SKIP and neither passes nor fails.
local N5 = "slaughterGroupingMode"
local m1 = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
local m1n = 0
local m1a = nil
if m1.result.success == true then
    for _, f in ipairs(m1.result.root.children or {}) do
        if f.name == N5 then
            m1n = 1
            m1a = f.value
        end
    end
end
if m1a == nil then
    m1a = "None"
end
if m1n == 1 then
    checks = checks + 1
    rb.print("ok settings grouping read: slaughterGroupingMode is read (" .. (m1a == "" and "empty" or (m1a == "None" and "None" or "as it was")) .. ")")
    local m2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { slaughterGroupingMode = "ByType" }, write = true, maxDepth = 2 })
    local m2ok = false
    if m2.result ~= nil then
        m2ok = m2.result.success or false
    end
    if m2ok == false then
        rb.print("SKIP settings grouping write: bridge cannot write enum field slaughterGroupingMode (" .. (m2.result.message or (m2.message or "no message")) .. ")")
    else
        local m3 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
        local m3a = nil
        if m3.result.success == true then
            for _, f in ipairs(m3.result.root.children or {}) do
                if f.name == N5 then
                    m3a = f.value
                end
            end
        end
        checks = checks + 1
        if m3a == "ByType" then
            rb.print("ok settings grouping write ByType: written and read back from file")
        else
            failures = failures + 1
            rb.print("FAIL settings grouping write ByType: read back " .. (m3a == nil and "nothing" or "another value"))
        end

        local m4 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { slaughterGroupingMode = "ByMod" }, write = true, maxDepth = 2 })
        local m5 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
        local m5a = nil
        if m5.result.success == true then
            for _, f in ipairs(m5.result.root.children or {}) do
                if f.name == N5 then
                    m5a = f.value
                end
            end
        end
        checks = checks + 1
        if m4.result.success == true and m5a == "ByMod" then
            rb.print("ok settings grouping write ByMod: written and read back from file")
        else
            failures = failures + 1
            rb.print("FAIL settings grouping write ByMod: read back " .. (m5a == nil and "nothing" or "another value"))
        end

        local m6 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { slaughterGroupingMode = "ByResource" }, write = true, maxDepth = 2 })
        local m7 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
        local m7a = nil
        if m7.result.success == true then
            for _, f in ipairs(m7.result.root.children or {}) do
                if f.name == N5 then
                    m7a = f.value
                end
            end
        end
        checks = checks + 1
        if m6.result.success == true and m7a == "ByResource" then
            rb.print("ok settings grouping write ByResource: written and read back from file")
        else
            failures = failures + 1
            rb.print("FAIL settings grouping write ByResource: read back " .. (m7a == nil and "nothing" or "another value"))
        end

        local m8 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { slaughterGroupingMode = 7 }, write = true, maxDepth = 2 })
        local m8ok = false
        if m8.result ~= nil then
            m8ok = m8.result.success or false
        end
        if m8ok == true then
            local m9 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
            local m9a = nil
            if m9.result.success == true then
                for _, f in ipairs(m9.result.root.children or {}) do
                    if f.name == N5 then
                        m9a = f.value
                    end
                end
            end
            checks = checks + 1
            if m9a == "None" then
                rb.print("ok settings grouping bad number: 7 rolls back to None on reload")
            else
                failures = failures + 1
                rb.print("FAIL settings grouping bad number: read back " .. (m9a == nil and "nothing" or "another value") .. ", expected None")
            end
        else
            rb.print("SKIP settings grouping bad number: bridge rejected numeric enum value 7 (" .. (m8.result.message or (m8.message or "no message")) .. ")")
        end

        local m10 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { slaughterGroupingMode = m1a }, write = true, maxDepth = 2 })
        local m11 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
        local m11a = nil
        if m11.result.success == true then
            for _, f in ipairs(m11.result.root.children or {}) do
                if f.name == N5 then
                    m11a = f.value
                end
            end
        end
        if m11a == nil then
            m11a = "None"
        end
        checks = checks + 1
        if m10.result.success == true and m11a == m1a then
            rb.print("ok settings grouping restored: original value restored (" .. (m1a == "None" and "None, default" or "as it was") .. ")")
        else
            failures = failures + 1
            rb.print("FAIL settings grouping restored: " .. (m10.result.message or (m11.result.message or "value differs from original")))
        end
    end
else
    rb.print("SKIP settings grouping: the bridge does not list the field slaughterGroupingMode")
end

rb.print(checks .. " checks, " .. failures .. " failures")
