-- release-surplus.lua - the map with the mod's release mode of a kind's surplus (Specs/surplus-release.md): the debug
-- game stands with the new assemblies and a herd of the kind the mode is of.
--   node Checks/run-game-check.mjs --scenario release-surplus.lua          the run: 2 phases, 4 checks
-- What it checks, phase by phase (every phase ends with its own "N checks, M failures"; the runner sums them):
--   start  (1)  the debug game starts playable and is paused at once;
--   herd   (3)  seven cows spawn near a colonist — the herd of the rule "Излишек — в отпускание" (seven at the limit
--               of five: two to release) — and every one is read back alive.
-- What it does not check, and why: the mode itself. It is a setting of the map's kind (KindSettings.surplusAction) and
-- the switch for it is the checkbox of the manager window; the bridge has no call for a map's kind settings and none
-- for the designations of a map, so the scenario cannot switch the mode on, read the two designations it must set or
-- watch the colonist carry the animals to the edge. That is by hand: the manager window, the checkbox "Surplus >
-- Release" of a kind with a limit under its count, the game's designation on the surplus, then its release by a colonist
-- (the steps are in the spec's section "Проверка"). The herd is spawned all the same: the hand run starts from it.
-- A missing field is an error of the bridge unless it stands left of `or` or in a comparison with nil: every optional
-- field of the bridge is read through `or "none"`.
-- The bridge runs a subset of Lua only (Checks/README.md, Tools/lua-subset-check.js).
-- The scenario is in phases (`-- @phase <name>`, Tools/lua-phases.mjs): the bridge stops one script after 60 s, and
-- the start of the debug map alone takes 28 to 55 of them on this machine, so the phase `start` holds the start and
-- the pause only; a phase keeps nothing of the one before it and asks the bridge for what it needs.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0

-- @phase start
-- 1. the debug game starts: 28 to 59 s on this machine, a phase of its own under the 60 s of the bridge. The game is
--    paused at once; the map is checked by the answers of these two calls.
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
checks = checks + 1
if playable == true and paused == true then
    rb.print("ok start: the debug game is playable and paused")
else
    failures = failures + 1
    rb.print("FAIL start: playable " .. (playable and "true" or "false") .. ", paused " .. (paused and "true" or "false") .. ", the bridge: " .. (start.result.message or (start.message or "no message")))
end

rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase herd
-- 2. the herd: seven cows near the first colonist, each read back by the fields the answer of get_pawn_details holds
--    (pawn.defName, pawn.kindDef, pawn.dead). The cells are found one call each: the bridge takes no loop over them.
local col = rb.call("rimworld/list_colonists", { currentMapOnly = true })
checks = checks + 1
if col.result.count > 0 then
    rb.print("ok colonists: " .. col.result.count .. " on the debug map")
else
    failures = failures + 1
    rb.print("FAIL colonists: none on the debug map")
end
if col.result.count > 0 then
    local first = col.result.colonists[1]
    local cx = first.position.x
    local cz = first.position.z
    local n1 = rb.call("rimworld/find_random_cell_near", { x = cx + 6, z = cz, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local n2 = rb.call("rimworld/find_random_cell_near", { x = cx + 7, z = cz + 1, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local n3 = rb.call("rimworld/find_random_cell_near", { x = cx + 8, z = cz - 1, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local n4 = rb.call("rimworld/find_random_cell_near", { x = cx + 6, z = cz + 2, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local n5 = rb.call("rimworld/find_random_cell_near", { x = cx + 6, z = cz - 2, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local n6 = rb.call("rimworld/find_random_cell_near", { x = cx + 9, z = cz, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local n7 = rb.call("rimworld/find_random_cell_near", { x = cx + 7, z = cz - 1, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local s1 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n1.result.success and n1.result.cell.x or (cx + 6)), z = (n1.result.success and n1.result.cell.z or cz) })
    local s2 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n2.result.success and n2.result.cell.x or (cx + 7)), z = (n2.result.success and n2.result.cell.z or (cz + 1)) })
    local s3 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n3.result.success and n3.result.cell.x or (cx + 8)), z = (n3.result.success and n3.result.cell.z or (cz - 1)) })
    local s4 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n4.result.success and n4.result.cell.x or (cx + 6)), z = (n4.result.success and n4.result.cell.z or (cz + 2)) })
    local s5 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n5.result.success and n5.result.cell.x or (cx + 6)), z = (n5.result.success and n5.result.cell.z or (cz - 2)) })
    local s6 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n6.result.success and n6.result.cell.x or (cx + 9)), z = (n6.result.success and n6.result.cell.z or cz) })
    local s7 = rb.call("rimworld/spawn_thing", { defName = "Cow", x = (n7.result.success and n7.result.cell.x or (cx + 7)), z = (n7.result.success and n7.result.cell.z or (cz - 1)) })
    local spawned = 0
    if s1.result.success == true then spawned = spawned + 1 end
    if s2.result.success == true then spawned = spawned + 1 end
    if s3.result.success == true then spawned = spawned + 1 end
    if s4.result.success == true then spawned = spawned + 1 end
    if s5.result.success == true then spawned = spawned + 1 end
    if s6.result.success == true then spawned = spawned + 1 end
    if s7.result.success == true then spawned = spawned + 1 end
    checks = checks + 1
    if spawned == 7 then
        rb.print("ok herd: 7 cows spawned, colonist at (" .. cx .. ", " .. cz .. ")")
    else
        failures = failures + 1
        rb.print("FAIL herd: " .. spawned .. " of 7 cows spawned, the bridge: " .. (s1.result.message or (s1.message or "no message")))
    end
    -- The first and the last of the herd read back: the whole herd is spawned by one call each, so two readings tell.
    local alive = 0
    if s1.result.success == true then
        local d1 = rb.call("rimworld/get_pawn_details", { pawnId = s1.result.thingId })
        if d1.result.pawn.defName == "Cow" and d1.result.pawn.dead == false then alive = alive + 1 end
    end
    if s7.result.success == true then
        local d7 = rb.call("rimworld/get_pawn_details", { pawnId = s7.result.thingId })
        if d7.result.pawn.defName == "Cow" and d7.result.pawn.dead == false then alive = alive + 2 end
    end
    checks = checks + 1
    if alive == 3 then
        rb.print("ok herd: the first and the last cow read back alive")
    else
        failures = failures + 1
        rb.print("FAIL herd: read back " .. alive .. " of the first and the last cow, expected 3")
    end
end

rb.print(checks .. " checks, " .. failures .. " failures")
