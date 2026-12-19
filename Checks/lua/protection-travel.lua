-- protection-travel.lua - the individual protection stays with the animal that leaves its map (Specs/individual-protection.md,
-- the rules "Save" and "Another map"; ASM-0067): the protection is the animal's, kept by the game, not the map's.
--   node Checks/run-game-check.mjs --scenario protection-travel.lua          the run: 4 phases, 14 checks
-- What it checks, phase by phase (every phase ends with its own "N checks, M failures"; the runner sums them):
--   start    (1)  the debug game starts playable and is paused at once;
--   protect  (9)  a second map without colonists is made by a debug action of the game ("Map / Generate map"), a cow is
--                 spawned there and tamed by a debug action ("T: Tame Animal"), the mod's own gizmo is clicked through
--                 the bridge (select_pawn, list_selected_gizmos, execute_gizmo): the gizmo reads "Protect from
--                 slaughter" before the click and "Allow slaughter" after it, and the mod's debug action "ASM / Log
--                 individual protection" reports the cow protected and on a map;
--   save     (4)  the game is saved and loaded: the cow is protected again - the protection was in the save (the rule
--                 "Save": the game's component of the mod is saved with the game);
--   caravan  (3)  a debug action of the game ("Map / Force reform in current map") takes every animal of the colonist-free
--                 map into a caravan and removes the map: the cow is off the maps and still protected - the protection
--                 is the animal's (the rule "Another map").
-- What it does not check: the arrival of the caravan on another map (the bridge has no call for a caravan's travel), the
-- gravship flight, the column's checkbox and the look of the gizmo - by hand. The debug action of the mod writes one
-- line to the log: "[ASM] individually protected: <count> | <kind> <on map | in caravan | off map | gone> | ..." (the animals in the order of their thing IDs).
-- Labels: the game must run in English (the gizmo labels are the mod's English strings); the names of the game's debug
-- actions are made from their method names (SplitCamelCase) - both spellings are tried and the bridge's answer is
-- printed; the exact paths give `rimworld/search_debug_actions {"query":"...","includeHidden":true}`.
-- The bridge runs a subset of Lua only (Checks/README.md, Tools/lua-subset-check.js). A missing field is an error of
-- the bridge unless it stands left of `or` or in a comparison with nil.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local protectLabel = "Protect from slaughter"
local allowLabel = "Allow slaughter"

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
    why = "; the debug game did not start: " .. (start.result.message or (start.message or "no message"))
end
checks = checks + 1
if playable == true and paused == true then
    rb.print("ok map: debug game playable, paused")
else
    failures = failures + 1
    rb.print("FAIL map: playable " .. (playable and "true" or "false") .. ", paused " .. (paused and "true" or "false") .. why)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase protect
-- 2. a colonist-free map: the debug action of the game makes a player settlement map (50 x 50) and makes it current.
local st = rb.call("rimworld/set_debug_setting", { path = "Settings\\Enable Storyteller", enabled = false })
local gm = rb.call("rimworld/set_god_mode", { enabled = true })
local gen = rb.call("rimworld/execute_debug_action", { path = "Actions\\Map\\Generate map" })
local genWhy = gen.message or "no message"
if gen.result.success ~= true then
    gen = rb.call("rimworld/execute_debug_action", { path = "Actions\\Map\\Generate Map" })
    genWhy = genWhy .. " / " .. (gen.message or "no message")
end
checks = checks + 1
if gen.result.success == true then
    rb.print("ok second map: made by the debug action of the game")
else
    failures = failures + 1
    rb.print("FAIL second map: generate map - " .. genWhy)
end

-- the cow: spawned in the middle of the new map, then tamed as the game's tool does it (T: Tame Animal)
local cow = rb.call("rimworld/spawn_thing", { defName = "Cow", x = 25, z = 25 })
local cowId = 0
if cow.result.success == true then
    cowId = cow.result.thingId or 0
end
local tame = rb.call("rimworld/execute_debug_action", { path = "Actions\\T: Tame Animal", pawnId = cowId })
checks = checks + 1
if cow.result.success == true and tame.result.success == true then
    rb.print("ok cow: spawned and tamed on the second map, thing " .. cowId)
else
    failures = failures + 1
    rb.print("FAIL cow: spawn " .. (cow.result.success == true and "ok" or "failed") .. ", tame " .. (tame.result.success == true and "ok" or ("failed: " .. (tame.message or "no message"))))
end

-- the mod's gizmo of the cow before the click
local sel = rb.call("rimworld/select_pawn", { pawnId = cowId })
local gz = rb.call("rimworld/list_selected_gizmos", {})
local protectId = nil
local seen = ""
for i, item in ipairs(gz.result.gizmos) do
    seen = seen .. (item.label or "?") .. "; "
    if item.label == protectLabel then
        protectId = item.id
    end
end
checks = checks + 1
if protectId ~= nil then
    rb.print("ok gizmo before: the cow offers the mod's gizmo \"" .. protectLabel .. "\"")
else
    failures = failures + 1
    rb.print("FAIL gizmo before: no gizmo \"" .. protectLabel .. "\" among: " .. seen)
end

-- the click: the gizmo is executed as the player's click
local click = rb.call("rimworld/execute_gizmo", { gizmoId = protectId })
local gz2 = rb.call("rimworld/list_selected_gizmos", {})
local allowSeen = false
local protectAgain = false
for i, item in ipairs(gz2.result.gizmos) do
    if item.label == allowLabel then
        allowSeen = true
    end
    if item.label == protectLabel then
        protectAgain = true
    end
end
checks = checks + 2
if click.result.success == true and allowSeen == true and protectAgain == false then
    rb.print("ok gizmo after: the click protected the cow - the gizmo reads \"" .. allowLabel .. "\"")
else
    failures = failures + 1
    rb.print("FAIL gizmo after: click " .. (click.result.success == true and "ok" or "failed") .. ", \"" .. allowLabel .. "\" " .. (allowSeen and "seen" or "absent") .. ", \"" .. protectLabel .. "\" " .. (protectAgain and "still offered" or "gone"))
end

-- the store as the game holds it: the mod's debug action writes it to the log and the bridge reads the line back
local wantOnMap = "[ASM] individually protected: 1 | Cow on map"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\ASM\\Log individual protection" })
local line = "no line"
local logs = probe.result.effects.logs
for i, entry in ipairs(logs) do
    if i == 1 then
        line = entry.message or "no message"
    end
end
checks = checks + 1
if line == wantOnMap then
    rb.print("ok store: " .. line)
else
    failures = failures + 1
    rb.print("FAIL store: " .. line .. " (bridge: " .. (probe.message or "no message") .. "), expected " .. wantOnMap)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase save
-- 3. the game is saved and loaded: the protection was in the save and comes back with the game.
local sv = rb.call("rimworld/save_game", { saveName = "acheck_protection" })
checks = checks + 1
if sv.result.success == true then
    rb.print("ok save: acheck_protection written")
else
    failures = failures + 1
    rb.print("FAIL save: " .. (sv.message or "no message"))
end
local ld = rb.call("rimworld/load_game_ready", { saveName = "acheck_protection", readiness = "playable", pauseIfNeeded = true })
checks = checks + 1
if ld.result.success == true then
    rb.print("ok load: acheck_protection loaded playable")
else
    failures = failures + 1
    rb.print("FAIL load: " .. (ld.message or "no message"))
end
local pz = rb.poll("rimworld/pause_game", {}, { timeoutMs = 10000, pollIntervalMs = 300, condition = { path = "result.paused", equals = true } })
checks = checks + 1
if pz.success == true and pz.result.paused == true then
    rb.print("ok paused after load")
else
    failures = failures + 1
    rb.print("FAIL paused after load: " .. (pz.message or "no message"))
end

-- the store after the load: the same line as before the save
local probe2 = rb.call("rimworld/execute_debug_action", { path = "Actions\\ASM\\Log individual protection" })
local line2 = "no line"
local logs2 = probe2.result.effects.logs
for i, entry in ipairs(logs2) do
    if i == 1 then
        line2 = entry.message or "no message"
    end
end
checks = checks + 1
if line2 == wantOnMap then
    rb.print("ok store after load: " .. line2)
else
    failures = failures + 1
    rb.print("FAIL store after load: " .. line2 .. " (bridge: " .. (probe2.message or "no message") .. "), expected " .. wantOnMap)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase caravan
-- 4. every animal of the colonist-free map goes into a caravan and the map is removed - a debug action of the game.
local reform = rb.call("rimworld/execute_debug_action", { path = "Actions\\Map\\Force Reform In Current Map" })
local reformWhy = reform.message or "no message"
if reform.result.success ~= true then
    reform = rb.call("rimworld/execute_debug_action", { path = "Actions\\Map\\Force reform in current map" })
    reformWhy = reformWhy .. " / " .. (reform.message or "no message")
end
checks = checks + 1
if reform.result.success == true then
    rb.print("ok caravan: the animals of the second map left it in a caravan, the map is removed")
else
    failures = failures + 1
    rb.print("FAIL caravan: force reform - " .. reformWhy)
end

-- the store after the caravan left: the cow is off the maps and still protected
local probe3 = rb.call("rimworld/execute_debug_action", { path = "Actions\\ASM\\Log individual protection" })
local wantCaravan = "[ASM] individually protected: 1 | Cow in caravan"
local line3 = "no line"
local logs3 = probe3.result.effects.logs
for i, entry in ipairs(logs3) do
    if i == 1 then
        line3 = entry.message or "no message"
    end
end
checks = checks + 2
if line3 == wantCaravan then
    rb.print("ok store after the caravan: " .. line3)
else
    failures = failures + 1
    rb.print("FAIL store after the caravan: " .. line3 .. " (bridge: " .. (probe3.message or "no message") .. ")")
end
rb.print(checks .. " checks, " .. failures .. " failures")
