-- protection-travel.lua - the individual protection stays with the animal that leaves its map (Specs/individual-protection.md,
-- the rules "Save" and "Another map"; ASM-0067): the protection is the animal's, kept by the game, not the map's.
--   node Checks/run-game-check.mjs --scenario protection-travel.lua          the run: 5 phases, 16 checks
--   (--version 1.6 for the 1.6 assemblies; the game in English - the gizmo labels are the mod's English strings)
-- What it checks, phase by phase (every phase ends with its own "N checks, M failures"; the runner sums them):
--   start    (1)  the debug game starts playable and is paused at once;
--   map      (2)  the storyteller is off and god mode on; a debug action of the game ("Actions\Show more actions\Generate Map")
--                 makes a second map - a player settlement 50 x 50 without colonists - and makes it current (mapCount 2);
--   protect  (5)  a cow is spawned on that map and tamed by a debug action of the game ("T: Tame Animal") - the map summary
--                 names the same map as the cow (50 x 50, one colony animal); the mod's own gizmo is clicked through the
--                 bridge (select_pawn, list_selected_gizmos, execute_gizmo - the id of a gizmo changes after the click, so
--                 it is taken afresh): "Protect from slaughter" before the click, "Allow slaughter" after it; the mod's debug
--                 action ("Actions\Log individual protection") reports the cow protected and on a map;
--   caravan  (4)  the current map is still the second one (50 x 50, no colonists, one colony animal); a debug action of the
--                 game ("Actions\Force Reform In Current Map") takes every animal of a map without colonists into a caravan
--                 and the map is removed (mapCount 1): the cow is off the maps and still protected;
--   save     (4)  the game is saved and loaded ("acheck_protection"): the cow is protected again, in the caravan - the
--                 protection was in the save (the rule "Save": the game's component of the mod is saved with the game).
-- Every answer of the bridge is read only after its success is seen: a call that failed prints "FAIL ...: <the bridge's
-- message>" and the phase ends with its own total instead of the script being cut (an answer without success has no
-- "effects" node - reading it is a bridge error).
-- What it does not check: the arrival of the caravan on another map (the bridge has no call for a caravan's travel), the
-- gravship flight, the column's checkbox and the look of the gizmo - by hand. The debug action of the mod writes one line
-- to the log: "[ASM] individually protected: <count> | <kind> <on map | in caravan | off map | gone> ...".
-- The paths of the game's debug actions are as the bridge names them (search_debug_actions, includeHidden); the mod's action
-- lies directly under "Actions" - its category "ASM" is a caption, not a folder of the path.
-- A load takes about 20 s on this machine: should load_game_ready run into the call limit (30 s by default), give the run
-- "--call-timeout 90".
-- The bridge runs a subset of Lua only (Checks/README.md, Tools/lua-subset-check.js). A missing field is an error of
-- the bridge unless it stands left of `or` or in a comparison with nil.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local protectLabel = "Protect from slaughter"
local allowLabel = "Allow slaughter"
local wantOnMap = "[ASM] individually protected: 1 | Cow on map"
local wantCaravan = "[ASM] individually protected: 1 | Cow in caravan"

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

-- @phase map
-- 2. a colonist-free map: the debug action of the game makes a player settlement map (50 x 50) and makes it current.
local st = rb.call("rimworld/set_debug_setting", { path = "Settings\\Enable Storyteller", enabled = false })
local gm = rb.call("rimworld/set_god_mode", { enabled = true })
local gen = rb.call("rimworld/execute_debug_action", { path = "Actions\\Show more actions\\Generate Map" })
local genOk = false
local genWhy = "-"
local mapCount = "not asked"
local genReady = false
local genMap = "no id"
if gen.result ~= nil then
    genOk = gen.result.success or false
    genWhy = gen.result.message or "-"
end
if genOk == true then
    mapCount = gen.result.stateAfter.mapCount or "no mapCount"
    genReady = gen.result.stateAfter.mapDataReady or false
    genMap = gen.result.stateAfter.currentMapId or "no id"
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
    rb.print("ok second map: the game holds 2 maps, the new one (" .. genMap .. ") is current and ready")
else
    failures = failures + 1
    rb.print("FAIL second map: mapCount " .. mapCount .. ", mapDataReady " .. (genReady and "true" or "false") .. ", expected 2 and true")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase protect
-- 3. the cow: a standable cell in the middle of the new map, the cow there, then tamed as the game's tool does it.
local near = rb.call("rimworld/find_random_cell_near", { x = 25, z = 25, startingSearchRadius = 1, maxSearchRadius = 5, requireWalkable = true, requireStandable = true, requireNoImpassableThings = true })
local cx = 25
local cz = 25
if near.result.success or false then
    cx = near.result.cell.x or 25
    cz = near.result.cell.z or 25
end
local cow = rb.call("rimworld/spawn_thing", { defName = "Cow", x = cx, z = cz })
local cowOk = false
local cowId = ""
if cow.result ~= nil then
    cowOk = cow.result.success or false
end
if cowOk == true then
    cowId = cow.result.thingId or ""
end
local tame = rb.call("rimworld/execute_debug_action", { path = "Actions\\T: Tame Animal", pawnId = cowId })
local tameOk = false
local tameWhy = "-"
local cowMap = "no mapId"
if tame.result ~= nil then
    tameOk = tame.result.success or false
    tameWhy = tame.result.message or "-"
end
if tameOk == true then
    cowMap = tame.result.targetPawn.mapId or "no mapId"
end
local summary = rb.call("rimworld/get_map_summary", {})
local currentMap = "no mapId"
local currentSize = 0
local colonyAnimals = -1
if summary.result.success or false then
    currentMap = summary.result.mapId or "no mapId"
    currentSize = summary.result.size.x or 0
    colonyAnimals = summary.result.pawnCounts.colonyAnimals or -1
end
checks = checks + 1
if cowOk == true and tameOk == true and cowMap == currentMap and currentSize == 50 and colonyAnimals == 1 then
    rb.print("ok cow: spawned and tamed on the second map (" .. cowMap .. ", 50 x 50), thing " .. cowId)
else
    failures = failures + 1
    rb.print("FAIL cow: spawn " .. (cowOk and "ok" or "failed") .. ", tame " .. (tameOk and "ok" or ("failed: " .. tameWhy)) .. ", the cow on " .. cowMap .. ", the current map " .. currentMap .. " (" .. currentSize .. " x), colony animals " .. colonyAnimals .. ", expected the second map, 50, 1")
end

-- the mod's gizmo of the cow before the click (the gizmo's id is taken afresh every time: it changes after a click)
local sel = rb.call("rimworld/select_pawn", { pawnId = cowId })
local gz = rb.call("rimworld/list_selected_gizmos", {})
local protectId = nil
local seen = ""
if gz.result.success or false then
    for i, item in ipairs(gz.result.gizmos) do
        seen = seen .. (item.label or "?") .. "; "
        if item.label == protectLabel then
            protectId = item.id
        end
    end
end
checks = checks + 1
if protectId ~= nil then
    rb.print("ok gizmo before: the cow offers the mod's gizmo \"" .. protectLabel .. "\"")
else
    failures = failures + 1
    rb.print("FAIL gizmo before: no gizmo \"" .. protectLabel .. "\" among: " .. seen)
end

-- the click: the gizmo is executed as the player's click; then the gizmos are listed again
local clickOk = false
local clickWhy = "-"
if protectId ~= nil then
    local click = rb.call("rimworld/execute_gizmo", { gizmoId = protectId })
    if click.result ~= nil then
        clickOk = click.result.success or false
        clickWhy = click.result.message or "-"
    end
end
local gz2 = rb.call("rimworld/list_selected_gizmos", {})
local allowSeen = false
local protectAgain = false
if gz2.result.success or false then
    for i, item in ipairs(gz2.result.gizmos) do
        if item.label == allowLabel then
            allowSeen = true
        end
        if item.label == protectLabel then
            protectAgain = true
        end
    end
end
checks = checks + 2
if clickOk == true and allowSeen == true then
    rb.print("ok gizmo after: the click protected the cow - the gizmo reads \"" .. allowLabel .. "\"")
else
    failures = failures + 1
    rb.print("FAIL gizmo after: click " .. (clickOk and "ok" or ("failed: " .. clickWhy)) .. ", \"" .. allowLabel .. "\" " .. (allowSeen and "seen" or "absent"))
end
if clickOk == true and protectAgain == false then
    rb.print("ok gizmo after: \"" .. protectLabel .. "\" is not offered anymore")
else
    failures = failures + 1
    rb.print("FAIL gizmo after: \"" .. protectLabel .. "\" " .. (protectAgain and "still offered" or "gone") .. " after the click, expected gone")
end

-- the store as the game holds it: the mod's debug action writes it to the log and the bridge reads the line back
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Log individual protection" })
local probeOk = false
local probeWhy = "-"
local line = "no line"
if probe.result ~= nil then
    probeOk = probe.result.success or false
    probeWhy = probe.result.message or "-"
end
if probeOk == true then
    for i, entry in ipairs(probe.result.effects.logs) do
        if i == 1 then
            line = entry.message or "no message"
        end
    end
end
checks = checks + 1
if probeOk == true and line == wantOnMap then
    rb.print("ok store: " .. line)
else
    failures = failures + 1
    rb.print("FAIL store: " .. line .. " (bridge: " .. probeWhy .. "), expected " .. wantOnMap)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase caravan
-- 4. the second map is still the current one - no colonists, the cow alone; then the game's debug action takes every animal
--    of a map without colonists into a caravan and the map is removed.
local before = rb.call("rimworld/get_map_summary", {})
local beforeMap = "no mapId"
local beforeSize = 0
local beforeColonists = -1
local beforeAnimals = -1
if before.result.success or false then
    beforeMap = before.result.mapId or "no mapId"
    beforeSize = before.result.size.x or 0
    beforeColonists = before.result.pawnCounts.colonists or -1
    beforeAnimals = before.result.pawnCounts.colonyAnimals or -1
end
checks = checks + 1
if beforeSize == 50 and beforeColonists == 0 and beforeAnimals == 1 then
    rb.print("ok current map: the second map (" .. beforeMap .. "), 50 x 50, no colonists, one colony animal")
else
    failures = failures + 1
    rb.print("FAIL current map: " .. beforeMap .. ", " .. beforeSize .. " x, colonists " .. beforeColonists .. ", colony animals " .. beforeAnimals .. ", expected the second map, 50, 0, 1")
end

local reform = rb.call("rimworld/execute_debug_action", { path = "Actions\\Force Reform In Current Map" })
local reformOk = false
local reformWhy = "-"
local afterCount = "not asked"
if reform.result ~= nil then
    reformOk = reform.result.success or false
    reformWhy = reform.result.message or "-"
end
if reformOk == true then
    afterCount = reform.result.stateAfter.mapCount or "no mapCount"
end
checks = checks + 2
if reformOk == true then
    rb.print("ok caravan: the animals of the second map left it in a caravan")
else
    failures = failures + 1
    rb.print("FAIL caravan: force reform - " .. reformWhy)
end
if reformOk == true and afterCount == 1 then
    rb.print("ok caravan: the second map is removed (mapCount " .. afterCount .. ")")
else
    failures = failures + 1
    rb.print("FAIL caravan: mapCount " .. afterCount .. " after the reform, expected 1")
end

local probe3 = rb.call("rimworld/execute_debug_action", { path = "Actions\\Log individual protection" })
local probe3Ok = false
local probe3Why = "-"
local line3 = "no line"
if probe3.result ~= nil then
    probe3Ok = probe3.result.success or false
    probe3Why = probe3.result.message or "-"
end
if probe3Ok == true then
    for i, entry in ipairs(probe3.result.effects.logs) do
        if i == 1 then
            line3 = entry.message or "no message"
        end
    end
end
checks = checks + 1
if probe3Ok == true and line3 == wantCaravan then
    rb.print("ok store after the caravan: " .. line3)
else
    failures = failures + 1
    rb.print("FAIL store after the caravan: " .. line3 .. " (bridge: " .. probe3Why .. "), expected " .. wantCaravan)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase save
-- 5. the game is saved and loaded: the protection was in the save and comes back with the game.
local sv = rb.call("rimworld/save_game", { saveName = "acheck_protection" })
local svOk = false
local svWhy = "-"
local svExists = false
if sv.result ~= nil then
    svOk = sv.result.success or false
    svWhy = sv.result.message or "-"
    svExists = sv.result.exists or false
end
checks = checks + 1
if svOk == true and svExists == true then
    rb.print("ok save: acheck_protection written")
else
    failures = failures + 1
    rb.print("FAIL save: success " .. (svOk and "true" or "false") .. ", exists " .. (svExists and "true" or "false") .. ", bridge: " .. svWhy)
end

local ld = rb.call("rimworld/load_game_ready", { saveName = "acheck_protection", readiness = "playable", pauseIfNeeded = true })
local ldOk = false
local ldWhy = "-"
if ld.result ~= nil then
    ldOk = ld.result.success or false
    ldWhy = ld.result.message or "-"
end
checks = checks + 1
if ldOk == true then
    rb.print("ok load: acheck_protection loaded playable")
else
    failures = failures + 1
    rb.print("FAIL load: " .. ldWhy)
end

local pz = rb.poll("rimworld/pause_game", {}, { timeoutMs = 10000, pollIntervalMs = 300, condition = { path = "result.paused", equals = true } })
local pzPaused = false
if pz.success == true and pz.result ~= nil then
    pzPaused = pz.result.paused or false
end
checks = checks + 1
if pzPaused == true then
    rb.print("ok paused after load")
else
    failures = failures + 1
    rb.print("FAIL paused after load: pause_game success " .. (pz.success == true and "true" or "false") .. ", paused " .. (pzPaused and "true" or "false"))
end

-- the store after the load: the cow is still protected, in the caravan
local probe2 = rb.call("rimworld/execute_debug_action", { path = "Actions\\Log individual protection" })
local probe2Ok = false
local probe2Why = "-"
local line2 = "no line"
if probe2.result ~= nil then
    probe2Ok = probe2.result.success or false
    probe2Why = probe2.result.message or "-"
end
if probe2Ok == true then
    for i, entry in ipairs(probe2.result.effects.logs) do
        if i == 1 then
            line2 = entry.message or "no message"
        end
    end
end
checks = checks + 1
if probe2Ok == true and line2 == wantCaravan then
    rb.print("ok store after load: " .. line2)
else
    failures = failures + 1
    rb.print("FAIL store after load: " .. line2 .. " (bridge: " .. probe2Why .. "), expected " .. wantCaravan)
end
rb.print(checks .. " checks, " .. failures .. " failures")
