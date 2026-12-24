-- alert-click.lua - the alert on the rule problems of the kinds and the click on it (Specs/kind-settings.md: the alert on the
-- conflicts, the setting of the alert, the closing of a kind's settings window by the click; Specs/validation-rules.md: the
-- alert; Specs/hidden-elements.md: how the setting is stored). It checks the state of the game, not the look of the windows:
-- the bridge draws no frames. The state is read through the developer actions of the mod ("Rule problems alert check: ..."),
-- which also make what the bridge cannot: the problems in the settings of a map, the window of a kind, the click.
--   node Checks/run-game-check.mjs --version 1.6 --scenario alert-click.lua          the run: 16 phases, 44 checks
-- (--version 1.7 for the 1.7 assemblies; no parameters and no other mods; any language of the game - the lines of the mod
-- are English). In the default run of the runner the scenario goes third, after smoke.lua; alone - with --scenario.
-- What it checks, phase by phase (every phase ends with its own "N checks, M failures"; the runner sums them). The maps are
-- numbered as the game holds them: 0 the map of the debug game, 1 the second one; "line k" is the place (from 1) of a kind
-- in the alert's list over all the maps:
--   start (1)        the debug game starts playable and is paused at once;
--   maps (2)         the storyteller is off and god mode on; a debug action of the game ("Actions\Show more actions\Generate Map")
--                    makes a second map (mapCount 2). Which map is current is asked of the game: still map 0 - the mod's
--                    "switch map" (the game's own switch, the one the click makes) makes map 1 current;
--   state (2)        the mod's "switch map" goes to map 0: no window, no report, no presets, the alert inactive, no live message;
--   seed-first (2)   "seed" puts two alike rules into the first list of the cow and of the chicken of map 0 - a duplicate, a
--                    problem on both of the pair, two lines of the ring on the map; read back through the count the alert's
--                    list is made by; the other kinds untouched; the alert is active;
--   clean-map (3)    on map 1, without problems and without a window: the click ("click" - the alert's own step) goes to map 0
--                    and opens the first line of the list, without a message;
--   ring-first (4)   with the window the click opened: the click closes it without a message and a report window and opens
--                    the next line of the map; behind the last line of the list - the first again (2 -> 1);
--   seed-second (3)  the window goes with the switch of the map (map 1, no window, no message); "seed" on map 1;
--   ring-maps (6)    the list holds four lines now (1, 2 on map 0; 3, 4 on map 1): the click without a window opens the first
--                    line of the current map (3); then 4, then 1 - behind the last line the ring goes over to the other map;
--   ring-back (4)    1 -> 2 -> 3: the ring comes back to the other map, the window shows the settings of its map;
--   manager (3)      the window opened as the row of the manager opens it ("open kind window": the last line of the current
--                    map, 2 on map 0): the click closes it the same way - without a message and a report window - and opens
--                    line 3;
--   presets (3)      "open kind presets" puts the window of the kind's presets on the stack; the window of the kind is
--                    closed as the player closes it (close_window): the presets go with it, the message and the report
--                    window come;
--   report-close (1) the report window is closed (close_window) - it takes the input the steps after it need;
--   first-again (1)  after the player's closing the next click opens the first line of the current map again (3, not 4);
--   setting-off (3)  showRuleProblemsAlert is false in memory (write = false): the report of the alert is inactive and the
--                    window stays; the player's closing gives the message and the report window as before; the report is closed;
--   setting-file (4) the value is in the file of the settings after the window of the mod's settings was closed (the game
--                    writes the file then only); the original value is written back and read again;
--   restore (2)      "restore" puts the lists back on both maps: no problems left, the alert inactive.
-- Every phase after start begins with reading the state and comparing it with the line the phase before left: another line -
-- one line "FAIL run: <phase> needs <line>, got <line>" and "1 checks, 1 failures", nothing else in the phase.
-- The state is two lines of the log, written by "Log rule problems state" and read back through effects.logs - the bridge
-- lists the lines of one call newest first: the messages line is the first entry, the state line the second:
--   "[ASM] alert-check: map <i> | window <none | line k on map m> | report <0|1> | presets <n> | alert <active|inactive>"
--   "[ASM] alert-check: messages: <n>" - the number of the messages the game holds live. Compared exactly until the
--   player's first closing (0 or 1) and at the closing of setting-off (1 or 2: the first message lives about 13 s and
--   may still be up); in the other places after the first closing the number goes to the ok line as a fact.
-- What it does not check (by hand): the alert at the edge of the screen and its text; the click of the mouse on the alert
-- ("click" calls the alert's own step); the sounds of the switch and of the closing; the look of the message and of the
-- report window; the checkbox of the setting - its label, its tip, its place among the others.
-- Every answer of the bridge is read only after its success is seen: a call that failed prints "FAIL ...: <the bridge's
-- message>" and the phase goes on to its total.
-- The bridge runs a subset of Lua only (Checks/README.md, Tools/lua-subset-check.js): no functions, so every answer is read
-- by its own loop. A missing field is an error of the bridge unless it stands left of `or`.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"
local FIELD = "showRuleProblemsAlert"
local STATE = "Actions\\Log rule problems state"
local SEED = "Actions\\Rule problems alert check: seed"
local SWITCH = "Actions\\Rule problems alert check: switch map"
local CLICK = "Actions\\Rule problems alert check: click"
local OPEN = "Actions\\Rule problems alert check: open kind window"
local PRESETS = "Actions\\Rule problems alert check: open kind presets"
local RESTORE = "Actions\\Rule problems alert check: restore"
local KIND_WINDOW = "ASM.Dialog_KindSlaughterSettings"
local REPORT_WINDOW = "Verse.Dialog_MessageBox"
local SETTINGS_WINDOW = "RimWorld.Dialog_ModSettings"
local P = "[ASM] alert-check: "
local NI = "| window none | report 0 | presets 0 | alert inactive"
local NA = "| window none | report 0 | presets 0 | alert active"
local L10 = "| window line 1 on map 0 | report 0 | presets 0 | alert active"
local L20 = "| window line 2 on map 0 | report 0 | presets 0 | alert active"
local L31 = "| window line 3 on map 1 | report 0 | presets 0 | alert active"
local L41 = "| window line 4 on map 1 | report 0 | presets 0 | alert active"
local L31I = "| window line 3 on map 1 | report 0 | presets 0 | alert inactive"
local RA = "| window none | report 1 | presets 0 | alert active"
local RI = "| window none | report 1 | presets 0 | alert inactive"
local M0 = "[ASM] alert-check: messages: 0"
local M1 = "[ASM] alert-check: messages: 1"
local M2 = "[ASM] alert-check: messages: 2"
local SEED0 = "[ASM] alert-check: seed: map 0 | ring Cow 2, Chicken 2 | other 0"
local SEED1 = "[ASM] alert-check: seed: map 1 | ring Cow 2, Chicken 2 | other 0"
local PRESETS1 = "[ASM] alert-check: presets: 1 on the stack"
local RESTORED = "[ASM] alert-check: restore: state restored | map 0 | map 1"

-- @phase start
-- 1. the debug game starts (28 to 59 s on this machine): the phase holds the start and the pause only.
local start = rb.call("rimworld/start_debug_game_ready", { readiness = "playable", pauseIfNeeded = true })
local started = start.result.success or false
local playable = false
if started == true then
    playable = start.result.state.playable or false
end
local pause = rb.call("rimworld/pause_game", {})
local paused = pause.result.paused or false
if paused == false then
    pause = rb.call("rimworld/pause_game", {})
    paused = pause.result.paused or false
end
local why = ""
if started == false then
    why = "; the debug game did not start: " .. (start.result.message or "no message")
end
checks = checks + 1
if playable == true and paused == true then
    rb.print("ok map: debug game playable, paused")
else
    failures = failures + 1
    rb.print("FAIL map: playable " .. (playable and "true" or "false") .. ", paused " .. (paused and "true" or "false") .. why)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase maps
-- 2. a second map: a debug action of the game makes it (a player settlement without colonists); which map is current is asked
--    of the game - when it is still map 0, the mod's "switch map" makes map 1 current.
local st = rb.call("rimworld/set_debug_setting", { path = "Settings\\Enable Storyteller", enabled = false })
local gm = rb.call("rimworld/set_god_mode", { enabled = true })
local gen = rb.call("rimworld/execute_debug_action", { path = "Actions\\Show more actions\\Generate Map" })
local genOk = false
local genWhy = "-"
local mapCount = "not asked"
local genReady = false
if gen.result ~= nil then
    genOk = gen.result.success or false
    genWhy = gen.result.message or "-"
end
if genOk == true then
    mapCount = gen.result.stateAfter.mapCount or "no mapCount"
    genReady = gen.result.stateAfter.mapDataReady or false
end
checks = checks + 1
if genOk == true then
    rb.print("ok second map: made by the debug action of the game")
else
    failures = failures + 1
    rb.print("FAIL second map: generate map - " .. genWhy)
end
checks = checks + 1
if genOk == true and mapCount == 2 and genReady == true then
    rb.print("ok second map: the game holds 2 maps")
else
    failures = failures + 1
    rb.print("FAIL second map: mapCount " .. mapCount .. ", mapDataReady " .. (genReady and "true" or "false") .. ", expected 2 and true")
end
if genOk == true and mapCount == 2 and genReady == true then
    local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s1Ok = false
    local s1L1 = "no line"
    if s1.result ~= nil then
        s1Ok = s1.result.success or false
    end
    if s1Ok == true then
        for i, e in ipairs(s1.result.effects.logs or {}) do
            if i == 2 then
                s1L1 = e.message or "no message"
            end
        end
    end
    if s1L1 == P .. "map 0 " .. NI then
        rb.call("rimworld/execute_debug_action", { path = SWITCH })
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase state
-- 3. map 0, as the game is before anything is seeded: no window, no report window, no presets, the alert inactive, no live
--    message.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. NI then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: state needs " .. P .. "map 1 " .. NI .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local sw = rb.call("rimworld/execute_debug_action", { path = SWITCH })
    local swOk = false
    local swWhy = "-"
    if sw.result ~= nil then
        swOk = sw.result.success or false
        swWhy = sw.result.message or "-"
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if swOk == true and s2Ok == true and s2L1 == P .. "map 0 " .. NI then
        rb.print("ok state: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL state: " .. s2L1 .. " (bridge: " .. s2Why .. "; switch: " .. swWhy .. "), expected " .. P .. "map 0 " .. NI)
    end
    checks = checks + 1
    if s2Ok == true and s2L2 == M0 then
        rb.print("ok messages: " .. s2L2)
    else
        failures = failures + 1
        rb.print("FAIL messages: " .. s2L2 .. ", expected " .. M0)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase seed-first
-- 4. the problems of map 0: two alike rules in the first list of the cow and in the first list of the chicken.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 0 " .. NI then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: seed-first needs " .. P .. "map 0 " .. NI .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local sd = rb.call("rimworld/execute_debug_action", { path = SEED })
    local sdOk = false
    local sdWhy = "-"
    local sdLine = "no line"
    if sd.result ~= nil then
        sdOk = sd.result.success or false
        sdWhy = sd.result.message or "-"
    end
    if sdOk == true then
        for i, e in ipairs(sd.result.effects.logs or {}) do
            if i == 1 then
                sdLine = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if sdOk == true and sdLine == SEED0 then
        rb.print("ok seed: " .. sdLine)
    else
        failures = failures + 1
        rb.print("FAIL seed: " .. sdLine .. " (bridge: " .. sdWhy .. "), expected " .. SEED0)
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if s2Ok == true and s2L1 == P .. "map 0 " .. NA then
        rb.print("ok state: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL seed state: " .. s2L1 .. " (bridge: " .. s2Why .. "), expected " .. P .. "map 0 " .. NA)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase clean-map
-- 5. from the map without problems and without a window: the click goes to the first problem of all - line 1 on map 0.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 0 " .. NA then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: clean-map needs " .. P .. "map 0 " .. NA .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local sw = rb.call("rimworld/execute_debug_action", { path = SWITCH })
    local swOk = false
    local swWhy = "-"
    if sw.result ~= nil then
        swOk = sw.result.success or false
        swWhy = sw.result.message or "-"
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if swOk == true and s2Ok == true and s2L1 == P .. "map 1 " .. NA then
        rb.print("ok state: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL state: " .. s2L1 .. " (bridge: " .. s2Why .. "; switch: " .. swWhy .. "), expected " .. P .. "map 1 " .. NA)
    end
    local cl = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local clOk = false
    local clWhy = "-"
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or "-"
    end
    local s3 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s3Ok = false
    local s3Why = "-"
    local s3L1 = "no line"
    local s3L2 = "no line"
    if s3.result ~= nil then
        s3Ok = s3.result.success or false
        s3Why = s3.result.message or "-"
    end
    if s3Ok == true then
        for i, e in ipairs(s3.result.effects.logs or {}) do
            if i == 2 then
                s3L1 = e.message or "no message"
            end
            if i == 1 then
                s3L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if clOk == true and s3Ok == true and s3L1 == P .. "map 0 " .. L10 then
        rb.print("ok click: " .. s3L1)
    else
        failures = failures + 1
        rb.print("FAIL click: " .. s3L1 .. " (bridge: " .. s3Why .. "; click: " .. clWhy .. "), expected " .. P .. "map 0 " .. L10)
    end
    checks = checks + 1
    if s3Ok == true and s3L2 == M0 then
        rb.print("ok messages: " .. s3L2)
    else
        failures = failures + 1
        rb.print("FAIL messages: " .. s3L2 .. ", expected " .. M0)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase ring-first
-- 6. with the window the click opened: the next line of the map (2), then behind the last - the first again (1); both
--    without a message and a report window.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 0 " .. L10 then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: ring-first needs " .. P .. "map 0 " .. L10 .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local c1 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c1Ok = false
    local c1Why = "-"
    if c1.result ~= nil then
        c1Ok = c1.result.success or false
        c1Why = c1.result.message or "-"
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c1Ok == true and s2Ok == true and s2L1 == P .. "map 0 " .. L20 then
        rb.print("ok click: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL click 1: " .. s2L1 .. " (bridge: " .. s2Why .. "; click: " .. c1Why .. "), expected " .. P .. "map 0 " .. L20)
    end
    checks = checks + 1
    if s2Ok == true and s2L2 == M0 then
        rb.print("ok messages: " .. s2L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 1: " .. s2L2 .. ", expected " .. M0)
    end
    local c2 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c2Ok = false
    local c2Why = "-"
    if c2.result ~= nil then
        c2Ok = c2.result.success or false
        c2Why = c2.result.message or "-"
    end
    local s3 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s3Ok = false
    local s3Why = "-"
    local s3L1 = "no line"
    local s3L2 = "no line"
    if s3.result ~= nil then
        s3Ok = s3.result.success or false
        s3Why = s3.result.message or "-"
    end
    if s3Ok == true then
        for i, e in ipairs(s3.result.effects.logs or {}) do
            if i == 2 then
                s3L1 = e.message or "no message"
            end
            if i == 1 then
                s3L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c2Ok == true and s3Ok == true and s3L1 == P .. "map 0 " .. L10 then
        rb.print("ok click: " .. s3L1)
    else
        failures = failures + 1
        rb.print("FAIL click 2: " .. s3L1 .. " (bridge: " .. s3Why .. "; click: " .. c2Why .. "), expected " .. P .. "map 0 " .. L10)
    end
    checks = checks + 1
    if s3Ok == true and s3L2 == M0 then
        rb.print("ok messages: " .. s3L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 2: " .. s3L2 .. ", expected " .. M0)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase seed-second
-- 7. the window goes with the switch of the map (no message, no report window); the problems of map 1.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 0 " .. L10 then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: seed-second needs " .. P .. "map 0 " .. L10 .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local sw = rb.call("rimworld/execute_debug_action", { path = SWITCH })
    local swOk = false
    local swWhy = "-"
    if sw.result ~= nil then
        swOk = sw.result.success or false
        swWhy = sw.result.message or "-"
    end
    -- the window of the map left behind goes on the frame after the switch: one read gives the game that frame
    local s0 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if swOk == true and s2Ok == true and s2L1 == P .. "map 1 " .. NA then
        rb.print("ok state: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL state: " .. s2L1 .. " (bridge: " .. s2Why .. "; switch: " .. swWhy .. "), expected " .. P .. "map 1 " .. NA)
    end
    checks = checks + 1
    if s2Ok == true and s2L2 == M0 then
        rb.print("ok messages: " .. s2L2)
    else
        failures = failures + 1
        rb.print("FAIL messages: " .. s2L2 .. ", expected " .. M0)
    end
    local sd = rb.call("rimworld/execute_debug_action", { path = SEED })
    local sdOk = false
    local sdWhy = "-"
    local sdLine = "no line"
    if sd.result ~= nil then
        sdOk = sd.result.success or false
        sdWhy = sd.result.message or "-"
    end
    if sdOk == true then
        for i, e in ipairs(sd.result.effects.logs or {}) do
            if i == 1 then
                sdLine = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if sdOk == true and sdLine == SEED1 then
        rb.print("ok seed: " .. sdLine)
    else
        failures = failures + 1
        rb.print("FAIL seed: " .. sdLine .. " (bridge: " .. sdWhy .. "), expected " .. SEED1)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase ring-maps
-- 8. four lines in the list (1, 2 on map 0; 3, 4 on map 1). Without a window: the first line of the current map (3); then
--    4, then 1 - behind the last line the ring goes over to the other map, the window shows the settings of that map.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. NA then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: ring-maps needs " .. P .. "map 1 " .. NA .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local c1 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c1Ok = false
    local c1Why = "-"
    if c1.result ~= nil then
        c1Ok = c1.result.success or false
        c1Why = c1.result.message or "-"
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c1Ok == true and s2Ok == true and s2L1 == P .. "map 1 " .. L31 then
        rb.print("ok click: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL click 1: " .. s2L1 .. " (bridge: " .. s2Why .. "; click: " .. c1Why .. "), expected " .. P .. "map 1 " .. L31)
    end
    checks = checks + 1
    if s2Ok == true and s2L2 == M0 then
        rb.print("ok messages: " .. s2L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 1: " .. s2L2 .. ", expected " .. M0)
    end
    local c2 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c2Ok = false
    local c2Why = "-"
    if c2.result ~= nil then
        c2Ok = c2.result.success or false
        c2Why = c2.result.message or "-"
    end
    local s3 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s3Ok = false
    local s3Why = "-"
    local s3L1 = "no line"
    local s3L2 = "no line"
    if s3.result ~= nil then
        s3Ok = s3.result.success or false
        s3Why = s3.result.message or "-"
    end
    if s3Ok == true then
        for i, e in ipairs(s3.result.effects.logs or {}) do
            if i == 2 then
                s3L1 = e.message or "no message"
            end
            if i == 1 then
                s3L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c2Ok == true and s3Ok == true and s3L1 == P .. "map 1 " .. L41 then
        rb.print("ok click: " .. s3L1)
    else
        failures = failures + 1
        rb.print("FAIL click 2: " .. s3L1 .. " (bridge: " .. s3Why .. "; click: " .. c2Why .. "), expected " .. P .. "map 1 " .. L41)
    end
    checks = checks + 1
    if s3Ok == true and s3L2 == M0 then
        rb.print("ok messages: " .. s3L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 2: " .. s3L2 .. ", expected " .. M0)
    end
    local c3 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c3Ok = false
    local c3Why = "-"
    if c3.result ~= nil then
        c3Ok = c3.result.success or false
        c3Why = c3.result.message or "-"
    end
    local s4 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s4Ok = false
    local s4Why = "-"
    local s4L1 = "no line"
    local s4L2 = "no line"
    if s4.result ~= nil then
        s4Ok = s4.result.success or false
        s4Why = s4.result.message or "-"
    end
    if s4Ok == true then
        for i, e in ipairs(s4.result.effects.logs or {}) do
            if i == 2 then
                s4L1 = e.message or "no message"
            end
            if i == 1 then
                s4L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c3Ok == true and s4Ok == true and s4L1 == P .. "map 0 " .. L10 then
        rb.print("ok click: " .. s4L1)
    else
        failures = failures + 1
        rb.print("FAIL click 3: " .. s4L1 .. " (bridge: " .. s4Why .. "; click: " .. c3Why .. "), expected " .. P .. "map 0 " .. L10)
    end
    checks = checks + 1
    if s4Ok == true and s4L2 == M0 then
        rb.print("ok messages: " .. s4L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 3: " .. s4L2 .. ", expected " .. M0)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase ring-back
-- 9. 1 -> 2 -> 3: the ring comes back to the other map.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 0 " .. L10 then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: ring-back needs " .. P .. "map 0 " .. L10 .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local c1 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c1Ok = false
    local c1Why = "-"
    if c1.result ~= nil then
        c1Ok = c1.result.success or false
        c1Why = c1.result.message or "-"
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c1Ok == true and s2Ok == true and s2L1 == P .. "map 0 " .. L20 then
        rb.print("ok click: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL click 1: " .. s2L1 .. " (bridge: " .. s2Why .. "; click: " .. c1Why .. "), expected " .. P .. "map 0 " .. L20)
    end
    checks = checks + 1
    if s2Ok == true and s2L2 == M0 then
        rb.print("ok messages: " .. s2L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 1: " .. s2L2 .. ", expected " .. M0)
    end
    local c2 = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local c2Ok = false
    local c2Why = "-"
    if c2.result ~= nil then
        c2Ok = c2.result.success or false
        c2Why = c2.result.message or "-"
    end
    local s3 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s3Ok = false
    local s3Why = "-"
    local s3L1 = "no line"
    local s3L2 = "no line"
    if s3.result ~= nil then
        s3Ok = s3.result.success or false
        s3Why = s3.result.message or "-"
    end
    if s3Ok == true then
        for i, e in ipairs(s3.result.effects.logs or {}) do
            if i == 2 then
                s3L1 = e.message or "no message"
            end
            if i == 1 then
                s3L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if c2Ok == true and s3Ok == true and s3L1 == P .. "map 1 " .. L31 then
        rb.print("ok click: " .. s3L1)
    else
        failures = failures + 1
        rb.print("FAIL click 2: " .. s3L1 .. " (bridge: " .. s3Why .. "; click: " .. c2Why .. "), expected " .. P .. "map 1 " .. L31)
    end
    checks = checks + 1
    if s3Ok == true and s3L2 == M0 then
        rb.print("ok messages: " .. s3L2)
    else
        failures = failures + 1
        rb.print("FAIL messages 2: " .. s3L2 .. ", expected " .. M0)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase manager
-- 10. the window opened as the row of the manager opens it: line 2 on map 0 (the last line of the map). The click closes it
--     as it closes the window it opened itself - without a message and a report window - and opens the next line (3, map 1).
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. L31 then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: manager needs " .. P .. "map 1 " .. L31 .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local sw = rb.call("rimworld/execute_debug_action", { path = SWITCH })
    local swOk = false
    local swWhy = "-"
    if sw.result ~= nil then
        swOk = sw.result.success or false
        swWhy = sw.result.message or "-"
    end
    -- the window of the map left behind goes on the frame after the switch: one read gives the game that frame
    local s0 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local op = rb.call("rimworld/execute_debug_action", { path = OPEN })
    local opOk = false
    local opWhy = "-"
    local opLine = "no line"
    if op.result ~= nil then
        opOk = op.result.success or false
        opWhy = op.result.message or "-"
    end
    if opOk == true then
        for i, e in ipairs(op.result.effects.logs or {}) do
            if i == 1 then
                opLine = e.message or "no message"
            end
        end
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if opOk == true and s2Ok == true and s2L1 == P .. "map 0 " .. L20 then
        rb.print("ok open: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL open: " .. s2L1 .. " (open: " .. opLine .. "; " .. opWhy .. "), expected " .. P .. "map 0 " .. L20)
    end
    local cl = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local clOk = false
    local clWhy = "-"
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or "-"
    end
    local s3 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s3Ok = false
    local s3Why = "-"
    local s3L1 = "no line"
    local s3L2 = "no line"
    if s3.result ~= nil then
        s3Ok = s3.result.success or false
        s3Why = s3.result.message or "-"
    end
    if s3Ok == true then
        for i, e in ipairs(s3.result.effects.logs or {}) do
            if i == 2 then
                s3L1 = e.message or "no message"
            end
            if i == 1 then
                s3L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if clOk == true and s3Ok == true and s3L1 == P .. "map 1 " .. L31 then
        rb.print("ok click: " .. s3L1)
    else
        failures = failures + 1
        rb.print("FAIL click: " .. s3L1 .. " (bridge: " .. s3Why .. "; click: " .. clWhy .. "), expected " .. P .. "map 1 " .. L31)
    end
    checks = checks + 1
    if s3Ok == true and s3L2 == M0 then
        rb.print("ok messages: " .. s3L2)
    else
        failures = failures + 1
        rb.print("FAIL messages: " .. s3L2 .. ", expected " .. M0)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase presets
-- 11. the window of the kind's presets goes onto the stack over the window of the kind; the player closes the window of the
--     kind (close_window): the presets go with it, the message and the report window come.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. L31 then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: presets needs " .. P .. "map 1 " .. L31 .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local pr = rb.call("rimworld/execute_debug_action", { path = PRESETS })
    local prOk = false
    local prWhy = "-"
    local prLine = "no line"
    if pr.result ~= nil then
        prOk = pr.result.success or false
        prWhy = pr.result.message or "-"
    end
    if prOk == true then
        for i, e in ipairs(pr.result.effects.logs or {}) do
            if i == 1 then
                prLine = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if prOk == true and prLine == PRESETS1 then
        rb.print("ok presets: " .. prLine)
    else
        failures = failures + 1
        rb.print("FAIL presets: " .. prLine .. " (bridge: " .. prWhy .. "), expected " .. PRESETS1)
    end
    local cl = rb.call("rimworld/close_window", { windowType = KIND_WINDOW })
    local clOk = false
    local clWhy = "-"
    local clN = 0
    local clList = nil
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or (cl.message or "-")
        if cl.result.closedWindowTypes ~= nil then
            clList = cl.result.closedWindowTypes
        end
        if clList == nil and cl.result.after ~= nil and cl.result.after.closedWindowTypes ~= nil then
            clList = cl.result.after.closedWindowTypes
        end
    end
    if clList ~= nil then
        for i, wt in ipairs(clList) do
            clN = clN + 1
        end
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if clOk == true and s2Ok == true and s2L1 == P .. "map 1 " .. RA then
        rb.print("ok close: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL close: " .. s2L1 .. " (close_window: " .. clWhy .. ", closed " .. clN .. "; bridge: " .. s2Why .. "), expected " .. P .. "map 1 " .. RA)
    end
    checks = checks + 1
    if s2Ok == true and s2L2 == M1 then
        rb.print("ok messages: " .. s2L2)
    else
        failures = failures + 1
        rb.print("FAIL messages: " .. s2L2 .. ", expected " .. M1)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase report-close
-- 12. the report window is closed: the window of a question of the game takes the input, and the steps after need it. The
--     number of the live messages goes to the ok line as a fact only: the message lives about 13 s.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. RA then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: report-close needs " .. P .. "map 1 " .. RA .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local cl = rb.call("rimworld/close_window", { windowType = REPORT_WINDOW })
    local clOk = false
    local clWhy = "-"
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or (cl.message or "-")
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if clOk == true and s2Ok == true and s2L1 == P .. "map 1 " .. NA then
        rb.print("ok report closed: " .. s2L1 .. " (" .. s2L2 .. ")")
    else
        failures = failures + 1
        rb.print("FAIL report closed: " .. s2L1 .. " (close_window: " .. clWhy .. "; bridge: " .. s2Why .. "), expected " .. P .. "map 1 " .. NA)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase first-again
-- 13. after the player's closing of the window: the click opens the first line of the current map again (3) - not the line
--     after the one the closed window showed (4).
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. NA then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: first-again needs " .. P .. "map 1 " .. NA .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local cl = rb.call("rimworld/execute_debug_action", { path = CLICK })
    local clOk = false
    local clWhy = "-"
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or "-"
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    local s2L2 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
            if i == 1 then
                s2L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if clOk == true and s2Ok == true and s2L1 == P .. "map 1 " .. L31 then
        rb.print("ok click: " .. s2L1 .. " (" .. s2L2 .. ")")
    else
        failures = failures + 1
        rb.print("FAIL click: " .. s2L1 .. " (bridge: " .. s2Why .. "; click: " .. clWhy .. "), expected " .. P .. "map 1 " .. L31)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase setting-off
-- 14. the setting off in memory (without a write): the report of the alert is inactive, the window stays; the player's
--     closing gives the message and the report window as before; the report window is closed for the phases after.
--     The message is compared as one or two live: the message of the presets phase (about 13 s of life) may still be up.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. L31 then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: setting-off needs " .. P .. "map 1 " .. L31 .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local up = rb.call("rimworld/update_mod_settings", { modId = mod, values = { showRuleProblemsAlert = false }, write = false, maxDepth = 2 })
    local upOk = false
    local upWhy = "-"
    local upVal = nil
    local upWritten = nil
    if up.result ~= nil then
        upOk = up.result.success or false
        upWhy = up.result.message or (up.message or "-")
        if up.result.wroteSettings ~= nil then
            upWritten = up.result.wroteSettings
        end
    end
    if upOk == true then
        for i, f in ipairs(up.result.root.children or {}) do
            if f.name == FIELD then
                upVal = f.value
            end
        end
    end
    checks = checks + 1
    if upOk == true and upVal == false and upWritten == false then
        rb.print("ok setting: showRuleProblemsAlert false in memory, not written")
    else
        failures = failures + 1
        rb.print("FAIL setting: " .. upWhy .. " - after the update " .. (upVal == true and "true" or (upVal == false and "false" or "?")) .. ", wroteSettings " .. (upWritten == true and "true" or (upWritten == false and "false" or "?")) .. ", expected false and false")
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if s2Ok == true and s2L1 == P .. "map 1 " .. L31I then
        rb.print("ok setting: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL setting: " .. s2L1 .. " (bridge: " .. s2Why .. "), expected " .. P .. "map 1 " .. L31I)
    end
    local cl = rb.call("rimworld/close_window", { windowType = KIND_WINDOW })
    local clOk = false
    local clWhy = "-"
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or (cl.message or "-")
    end
    local s3 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s3Ok = false
    local s3Why = "-"
    local s3L1 = "no line"
    local s3L2 = "no line"
    if s3.result ~= nil then
        s3Ok = s3.result.success or false
        s3Why = s3.result.message or "-"
    end
    if s3Ok == true then
        for i, e in ipairs(s3.result.effects.logs or {}) do
            if i == 2 then
                s3L1 = e.message or "no message"
            end
            if i == 1 then
                s3L2 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if clOk == true and s3Ok == true and s3L1 == P .. "map 1 " .. RI and (s3L2 == M1 or s3L2 == M2) then
        rb.print("ok close: " .. s3L1 .. " (" .. s3L2 .. ")")
    else
        failures = failures + 1
        rb.print("FAIL close: " .. s3L1 .. " (" .. s3L2 .. "), expected " .. P .. "map 1 " .. RI .. " and a live message, 1 or 2 (close_window: " .. clWhy .. "; bridge: " .. s3Why .. ")")
    end
    -- the report window goes: it takes the input, and the phases after it need none of it
    rb.call("rimworld/close_window", { windowType = REPORT_WINDOW })
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase setting-file
-- 15. the value gets into the file of the settings when the window of the mod's settings is closed - the game writes the
--     file then only. The original value is read from the file first (it was not written since the run began: the change of
--     the phase before was without a write), then written back and read again.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. NI then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: setting-file needs " .. P .. "map 1 " .. NI .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local r0 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r0Ok = false
    local r0Val = nil
    if r0.result ~= nil then
        r0Ok = r0.result.success or false
    end
    if r0Ok == true then
        for i, f in ipairs(r0.result.root.children or {}) do
            if f.name == FIELD then
                r0Val = f.value
            end
        end
    end
    -- the value off in memory again (the reload brought the original back), without a write
    local up = rb.call("rimworld/update_mod_settings", { modId = mod, values = { showRuleProblemsAlert = false }, write = false, maxDepth = 2 })
    local upOk = false
    local upWhy = "-"
    local upVal = nil
    if up.result ~= nil then
        upOk = up.result.success or false
        upWhy = up.result.message or (up.message or "-")
    end
    if upOk == true then
        for i, f in ipairs(up.result.root.children or {}) do
            if f.name == FIELD then
                upVal = f.value
            end
        end
    end
    local op = rb.call("rimworld/open_mod_settings", { modId = mod })
    local opOk = false
    local opWhy = "-"
    local opAfter = nil
    local opSeen = false
    local opCount = "?"
    if op.result ~= nil then
        opOk = op.result.success or false
        opWhy = op.result.message or (op.message or "-")
        opAfter = op.result.after
    end
    -- on a map the windows of the Super layer (ImmediateWindow) lie over the dialog: topWindowType names one of them, so
    -- the window of the settings is looked up in the list of the windows of the answer
    if opAfter ~= nil then
        opCount = opAfter.windowCount or "?"
        for i, w in ipairs(opAfter.windows or {}) do
            if w.type == SETTINGS_WINDOW then
                opSeen = true
            end
        end
    end
    checks = checks + 1
    if opOk == true and opSeen == true and upVal == false then
        rb.print("ok settings window: " .. SETTINGS_WINDOW .. " is on the window stack (" .. opCount .. " windows), showRuleProblemsAlert false in memory")
    else
        failures = failures + 1
        rb.print("FAIL settings window: open " .. (opOk and "ok" or ("failed: " .. opWhy)) .. ", window " .. SETTINGS_WINDOW .. " on the stack " .. (opSeen and "yes" or "no") .. ", in memory " .. (upVal == true and "true" or (upVal == false and "false" or "?")) .. ", expected ok, yes, false")
    end
    local cl = rb.call("rimworld/close_window", { windowType = SETTINGS_WINDOW })
    local clOk = false
    local clWhy = "-"
    local clN = 0
    local clList = nil
    if cl.result ~= nil then
        clOk = cl.result.success or false
        clWhy = cl.result.message or (cl.message or "-")
        if cl.result.closedWindowTypes ~= nil then
            clList = cl.result.closedWindowTypes
        end
        if clList == nil and cl.result.after ~= nil and cl.result.after.closedWindowTypes ~= nil then
            clList = cl.result.after.closedWindowTypes
        end
    end
    if clList ~= nil then
        for i, wt in ipairs(clList) do
            clN = clN + 1
        end
    end
    checks = checks + 1
    if clOk == true and clN >= 1 then
        rb.print("ok settings window: closed (" .. clN .. " window), as the player closes it")
    else
        failures = failures + 1
        rb.print("FAIL settings window: closed " .. clN .. " window(s) (" .. clWhy .. "), expected 1")
    end
    local r1 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r1Ok = false
    local r1Why = "-"
    local r1Val = nil
    if r1.result ~= nil then
        r1Ok = r1.result.success or false
        r1Why = r1.result.message or (r1.message or "-")
    end
    if r1Ok == true then
        for i, f in ipairs(r1.result.root.children or {}) do
            if f.name == FIELD then
                r1Val = f.value
            end
        end
    end
    checks = checks + 1
    if r1Ok == true and r1Val == false and r0Ok == true and r0Val == true then
        rb.print("ok settings file: showRuleProblemsAlert false after the window was closed")
    else
        failures = failures + 1
        rb.print("FAIL settings file: in the file before " .. (r0Val == true and "true" or (r0Val == false and "false" or "?")) .. ", after the window was closed " .. (r1Val == true and "true" or (r1Val == false and "false" or "?")) .. " (" .. r1Why .. "), expected true, false")
    end
    -- the original, written back and read again (without a value read: the default, true)
    local back = true
    if r0Val == false then
        back = false
    end
    local u2 = rb.call("rimworld/update_mod_settings", { modId = mod, values = { showRuleProblemsAlert = back }, write = true, maxDepth = 2 })
    local u2Ok = false
    local u2Why = "-"
    if u2.result ~= nil then
        u2Ok = u2.result.success or false
        u2Why = u2.result.message or (u2.message or "-")
    end
    local r2 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local r2Ok = false
    local r2Why = "-"
    local r2Val = nil
    if r2.result ~= nil then
        r2Ok = r2.result.success or false
        r2Why = r2.result.message or (r2.message or "-")
    end
    if r2Ok == true then
        for i, f in ipairs(r2.result.root.children or {}) do
            if f.name == FIELD then
                r2Val = f.value
            end
        end
    end
    checks = checks + 1
    if u2Ok == true and r2Ok == true and r2Val == back then
        rb.print("ok settings restore: showRuleProblemsAlert " .. (back and "true" or "false"))
    else
        failures = failures + 1
        rb.print("FAIL settings restore: in the file " .. (r2Val == true and "true" or (r2Val == false and "false" or "?")) .. " (" .. u2Why .. "; " .. r2Why .. "), expected " .. (back and "true" or "false"))
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase restore
-- 16. the lists as they were on both maps: no problems left, the alert inactive.
local s1 = rb.call("rimworld/execute_debug_action", { path = STATE })
local s1Ok = false
local s1Why = "-"
local s1L1 = "no line"
if s1.result ~= nil then
    s1Ok = s1.result.success or false
    s1Why = s1.result.message or "-"
end
if s1Ok == true then
    for i, e in ipairs(s1.result.effects.logs or {}) do
        if i == 2 then
            s1L1 = e.message or "no message"
        end
    end
end
if s1Ok == false or s1L1 ~= P .. "map 1 " .. NA then
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: restore needs " .. P .. "map 1 " .. NA .. ", got " .. s1L1 .. " (bridge: " .. s1Why .. ")")
else
    local rs = rb.call("rimworld/execute_debug_action", { path = RESTORE })
    local rsOk = false
    local rsWhy = "-"
    local rsLine = "no line"
    if rs.result ~= nil then
        rsOk = rs.result.success or false
        rsWhy = rs.result.message or "-"
    end
    if rsOk == true then
        for i, e in ipairs(rs.result.effects.logs or {}) do
            if i == 1 then
                rsLine = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if rsOk == true and rsLine == RESTORED then
        rb.print("ok restore: " .. rsLine)
    else
        failures = failures + 1
        rb.print("FAIL restore: " .. rsLine .. " (bridge: " .. rsWhy .. "), expected " .. RESTORED)
    end
    local s2 = rb.call("rimworld/execute_debug_action", { path = STATE })
    local s2Ok = false
    local s2Why = "-"
    local s2L1 = "no line"
    if s2.result ~= nil then
        s2Ok = s2.result.success or false
        s2Why = s2.result.message or "-"
    end
    if s2Ok == true then
        for i, e in ipairs(s2.result.effects.logs or {}) do
            if i == 2 then
                s2L1 = e.message or "no message"
            end
        end
    end
    checks = checks + 1
    if s2Ok == true and s2L1 == P .. "map 1 " .. NI then
        rb.print("ok state: " .. s2L1)
    else
        failures = failures + 1
        rb.print("FAIL state: " .. s2L1 .. " (bridge: " .. s2Why .. "), expected " .. P .. "map 1 " .. NI)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
