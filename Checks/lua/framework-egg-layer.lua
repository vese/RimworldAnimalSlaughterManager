-- framework-egg-layer.lua - the mod on a fresh debug map with Vanilla Expanded Framework and Alpha Animals:
-- both mods load beside the mod, and the monitor that lays its eggs through the framework's component
-- (AA_RoughPlatedMonitor, VEF.AnimalBehaviours.CompExplodingEggLayer) is on the map, alive, and read back by
-- the bridge. The slaughter engine is not checked here: fertilizing the animal takes mating, and the bridge
-- advances the map a tick or two per call (Checks/README.md, the ticks note), while fertilization in the game
-- takes days - the engine's side of the component is covered by sexless-animals-check outside the game.
--   node Checks/run-game-check.mjs --scenario framework-egg-layer.lua --extra-mods oskarpotocki.vanillafactionsexpanded.core,sarg.alphaanimals
--   7 checks (`start` - 1, `load` - 6). The scenario is manual (outside DEFAULT_SCENARIOS) and only makes sense
--   with --extra-mods: without the mods their checks go red - the mods are the point of the run.
-- What it checks:
--   1. the debug game is playable and paused (the phase `start`, as smoke.lua);
--   2. the mod is enabled and loaded in this session, without a configuration warning or an unsatisfied
--      dependency, and the test mod list holds nothing but Harmony, the official mods, the bridge, the mod and
--      the two of --extra-mods - Vanilla Expanded Framework first, Alpha Animals second;
--   3. each of the two mods is among the active mods and loaded in this session;
--   4. an animal of AA_RoughPlatedMonitor spawns near a colonist and the bridge reads it back: ThingDef
--      AA_RoughPlatedMonitor, alive. The ok line names kindDef, life stage and sex as information, without a
--      check: the race has both sexes, the spawned one is whatever the game made.
-- What it does not check: the Pregnant column and the Never and Defer modes on a living fertilized monitor -
-- the harness covers the engine's side; the Player.log the runner reads itself (no Exception, none of the mod's
-- red lines about the component). The owner checks the column and the modes by hand: developer mode, a pair of
-- the monitors, wait for "Fertilized" in the female's inspection line, open the mod's table, set Never / Defer.
-- A missing field is an error of the bridge unless it stands left of `or` or in a comparison with nil: every
-- optional field of the bridge is read through `or`.
-- The bridge runs a subset of Lua only (Checks/README.md, the section of the run in the game; Tools/lua-subset-check.js
-- refuses what it does not take): no function definition, no assignment to a field of a table, no dynamic index.
-- The scenario is in phases (`-- @phase <name>`, Tools/lua-phases.mjs): the bridge stops one script after 60 s,
-- and the start of the debug map alone takes 28 to 59 s on this machine, so the phase `start` holds the start
-- and the pause only. The runner sends every phase as a call of its own and sums the verdicts; a phase keeps
-- nothing of the one before it and asks the bridge for what it needs.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local extraMods = params.extraMods or nil -- the mods of --extra-mods, absent without the flag

-- @phase start
-- 1. the debug game starts: 28 to 59 s on this machine, a phase of its own under the 60 s of the bridge, and
--    nothing else stands here. The game is paused at once; the map is checked by the answers of these two calls.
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

-- @phase load
-- 2. the storyteller is switched off first (as smoke.lua does), then the mods of the session are read; the map
--    was checked by the phase before, by the answers of its own calls. The game stands paused, so the
--    storyteller set a few seconds later changes nothing.
local st = rb.call("rimworld/set_debug_setting", { path = "Settings\\Enable Storyteller", enabled = false })
local storytellerOn = true
if st.result.success == true then
    storytellerOn = st.result.node.on
end
if storytellerOn == false then
    rb.print("ok map: storyteller off")
else
    rb.print("note map: storyteller still on")
end
local mods = rb.call("rimworld/list_mods", { includeInactive = false })
local asm = nil
local vef = nil
local aa = nil
local stranger = "none"
for i, m in ipairs(mods.result.mods) do
    local id = m.packageId or ""
    local shown = m.packageIdPlayerFacing or ""
    local known = false
    if id == "ludeon.rimworld" or id == "ludeon.rimworld.royalty" or id == "ludeon.rimworld.ideology" or id == "ludeon.rimworld.biotech" or id == "ludeon.rimworld.anomaly" or id == "ludeon.rimworld.odyssey" then
        known = true
    end
    if id == "brrainz.harmony" or shown == "brrainz.harmony" then
        known = true
    end
    if id == "brrainz.rimbridgeserver" or shown == "brrainz.rimbridgeserver" then
        known = true
    end
    if id == "vesilya.animalslaughtermanager" or shown == "vesilya.animalslaughtermanager" then
        known = true
        asm = m
    end
    if id == "oskarpotocki.vanillafactionsexpanded.core" or shown == "OskarPotocki.VanillaFactionsExpanded.Core" then
        known = true
        vef = m
    end
    if id == "sarg.alphaanimals" or shown == "sarg.alphaanimals" then
        known = true
        aa = m
    end
    if extraMods ~= nil then
        for j, extra in ipairs(extraMods) do
            if extra == id or extra == shown then
                known = true
            end
        end
    end
    if known == false then
        stranger = id
    end
end
checks = checks + 1
if asm ~= nil then
    local mismatch = false
    if asm.matchesLoadedSession == false then
        mismatch = true
    end
    local warn = asm.configurationWarning or "none"
    local deps = "none"
    local unsatisfied = asm.unsatisfiedDependencies or "none"
    if unsatisfied ~= "none" then
        deps = "listed"
    end
    if asm.enabled == true and asm.loadedInSession == true and mismatch == false and warn == "none" and deps == "none" then
        rb.print("ok mod loaded: enabled, loaded in this session, no configuration warning, " .. (asm.version ~= "" and asm.version or "no version") .. ", from " .. (asm.source or "?") .. " " .. (asm.folderName or "?"))
    else
        failures = failures + 1
        rb.print("FAIL mod loaded: enabled " .. (asm.enabled and "yes" or "no") .. ", loaded in session " .. (asm.loadedInSession and "yes" or "no") .. ", matches the session " .. (mismatch and "no" or "yes") .. ", warning " .. warn .. ", unsatisfied dependencies " .. deps)
    end
else
    failures = failures + 1
    rb.print("FAIL mod loaded: not among the " .. mods.result.modCount .. " active mods")
end
checks = checks + 1
if stranger == "none" then
    rb.print("ok test mods: " .. mods.result.modCount .. " active, all of the test list")
else
    failures = failures + 1
    rb.print("FAIL test mods: a mod outside the test list is active: " .. stranger)
end
checks = checks + 1
if vef ~= nil and vef.loadedInSession == true then
    rb.print("ok test mods: Vanilla Expanded Framework loaded beside the mod")
else
    failures = failures + 1
    rb.print("FAIL test mods: Vanilla Expanded Framework is not loaded in this session")
end
checks = checks + 1
if aa ~= nil and aa.loadedInSession == true then
    rb.print("ok test mods: Alpha Animals loaded beside the mod")
else
    failures = failures + 1
    rb.print("FAIL test mods: Alpha Animals is not loaded in this session")
end

-- 3. the monitor of the framework's component: spawns near a colonist, the bridge reads it back.
local col = rb.call("rimworld/list_colonists", { currentMapOnly = true })
checks = checks + 1
local monitor = nil
if col.result.count > 0 then
    rb.print("ok colonists: " .. col.result.count .. " on the debug map")
    local first = col.result.colonists[1]
    local cx = first.position.x
    local cz = first.position.z
    local near = rb.call("rimworld/find_random_cell_near", { x = cx + 6, z = cz, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local sx = cx + 6
    local sz = cz
    if near.result.success or false then
        sx = near.result.cell.x
        sz = near.result.cell.z
    end
    local sp = rb.call("rimworld/spawn_thing", { defName = "AA_RoughPlatedMonitor", x = sx, z = sz })
    if sp.result.success or false then
        monitor = sp
    end
    checks = checks + 1
    if monitor ~= nil then
        rb.print("ok animal: spawned at (" .. monitor.result.cell.x .. ", " .. monitor.result.cell.z .. "), colonist at (" .. cx .. ", " .. cz .. ")")
    else
        failures = failures + 1
        rb.print("FAIL animal: " .. (sp.result.message or (sp.message or "spawn failed")))
    end
else
    failures = failures + 1
    rb.print("FAIL colonists: none on the debug map")
end
if monitor ~= nil then
    local det = rb.call("rimworld/get_pawn_details", { pawnId = monitor.result.thingId })
    checks = checks + 1
    -- By the fields the answer of get_pawn_details holds: pawn.defName, pawn.kindDef, pawn.dead; the kindDef,
    -- the life stage and the sex of the read-back animal are information, not a check.
    if det.result.pawn.defName == "AA_RoughPlatedMonitor" and det.result.pawn.dead == false then
        rb.print("ok animal: ThingDef " .. det.result.pawn.defName .. ", PawnKindDef " .. (det.result.pawn.kindDef or "?") .. ", " .. (det.result.identity.lifeStage or "?") .. ", sex " .. (det.result.pawn.gender or "none") .. ", alive")
    else
        failures = failures + 1
        rb.print("FAIL animal: ThingDef " .. (det.result.pawn.defName or "?") .. ", expected AA_RoughPlatedMonitor, dead " .. (det.result.pawn.dead and "true" or "false"))
    end
end

rb.print(checks .. " checks, " .. failures .. " failures")
