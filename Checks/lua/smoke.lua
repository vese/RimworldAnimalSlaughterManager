-- smoke.lua - the mod on a fresh debug map (the map is not saved): the mod is loaded, exposes its settings, and the map
-- stands with it, paused.
--   node Checks/run-game-check.mjs [--ats] [--ag] [--extra-mods <id,id>]     the default run: 12 checks (13 with --extra-mods)
--   node Checks/run-game-check.mjs --scenario smoke.lua --param ticks=<N>        the optional path, N ticks: 14 checks
--   with --ats every scenario gets ats=true; --param goes after --scenario only
-- What it checks:
--   1. the debug game is playable and paused, the storyteller is off;
--   2. the mod is enabled and loaded in this session, without a configuration warning or an unsatisfied dependency; the test
--      mod list holds nothing but Harmony, the official mods, the bridge, the mod and - with --ats only - Animal Traits
--      System (Specs/integrations.md, the rule of registration, in part: the game loads with Animal Traits System beside the mod)
--      and - with --extra-mods - those mods, each of them active;
--   3. the mod exposes what the bridge needs for its settings: the settings window and the settings object with the known
--      fields enableLogging, hideVanillaSlaughterButton and confirmGlobalChange, each true or false (the exact count
--      of the fields is not checked, there must be no fewer than three: the count and the names of the others go to the ok line);
--   4. an animal spawns near a colonist and the bridge reads it back: ThingDef and PawnKindDef Cow, alive.
-- What only the optional path checks (--param ticks=<N>): the map goes N ticks and the animal is alive after them. The default
-- run asks for no tick (ticks is 0): the bridge advances the map by frames, a tick a frame, and gives up after its own limit
-- (18.12.2026: 60 requested, 3 in 11.2 s, status timedout), so N is 1 or 2 on this machine and the default run does not
-- depend on it. Without the parameter the run proves that the map with the mod stands paused, not that it goes.
--   With --ag the same is checked for Animal Genetics (Mlie.AnimalGenetics): with the flag it is among the active mods and
--   loaded in this session; without the flag it is not among them. With --ats every scenario gets ats=true, with --ag ag=true.
-- What it does not check: the job of the animal (the answer of get_pawn_details holds no current job, only the queue
-- jobQueue, empty for a spawned animal), the slaughter engine (its settings live in the map, and the bridge sets none) and
-- the windows (the bridge of 1.7 draws no frames on this machine). The switch values are those of the game's own settings
-- file: read here, changed in mod-settings.lua.
-- A missing field is an error of the bridge unless it stands left of `or` or in a comparison with nil: every optional field
-- of the bridge is read through `or "none"`.
-- The bridge runs a subset of Lua only (Checks/README.md, the section of the run in the game; Tools/lua-subset-check.js
-- refuses what it does not take): no function definition, no assignment to a field of a table, no dynamic index.
-- The scenario is in phases (`-- @phase <name>`, Tools/lua-phases.mjs): the bridge stops one script after 60 s, and the
-- start of the debug map alone takes 28 to 55 of them on this machine, so the phase `start` holds the start and the pause
-- only. The runner sends every phase as a call of its own and sums the verdicts; a phase keeps nothing of the one before
-- it and asks the bridge for what it needs.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local checks = 0
local failures = 0
local ticks = params.ticks or 0 -- the optional path (--param ticks=<N>, a number); the default run asks for no tick
local wantAts = params.ats == true
local wantAg = params.ag == true -- Animal Genetics beside the mod (--ag of the runner)
local extraMods = params.extraMods or nil -- the mods of --extra-mods, absent without the flag

-- @phase start
-- 1. the debug game starts: 28 to 59 s on this machine (18.12.2026, six starts), a phase of its own under the 60 s of the
--    bridge, and nothing else stands here. The game is paused at once; the map is checked by the answers of these two
--    calls. The storyteller is switched off at the start of the next phase: on 18.12.2026 the start alone took 28 to 59 s (the longest start - with Animal Traits System),
--    and this phase of three calls ran past the limit of the bridge (script.timeout) three times of six starts. No status
--    call: `rimworld/get_bridge_status` is not a capability the Lua of the bridge may call (18.12.2026: capability.not_found).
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

-- @phase map
-- 2. the storyteller is switched off first (7 to 8 s), then the mods of the session are read; the map was checked by the
--    phase before, by the answers of its own calls. The game stands paused, so the storyteller set a few seconds later
--    changes nothing.
local st = rb.call("rimworld/set_debug_setting", { path = "Settings\\Enable Storyteller", enabled = false })
local storytellerOn = true
if st.result.success == true then
    storytellerOn = st.result.node.on
end
checks = checks + 1
if storytellerOn == false then
    rb.print("ok map: storyteller off")
else
    failures = failures + 1
    rb.print("FAIL map: storyteller on")
end
local mods = rb.call("rimworld/list_mods", { includeInactive = false })
local asm = nil
local ats = nil
local ag = nil
local bridge = nil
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
        bridge = m
    end
    if id == "vesilya.animalslaughtermanager" or shown == "vesilya.animalslaughtermanager" then
        known = true
        asm = m
    end
    if id == "luved.animaltraits" or shown == "luved.animaltraits" then
        known = true
        ats = m
    end
    if id == "mlie.animalgenetics" or shown == "mlie.animalgenetics" or id == "Mlie.AnimalGenetics" or shown == "Mlie.AnimalGenetics" then
        known = true
        ag = m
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
if extraMods ~= nil then
    local missing = "none"
    for j, extra in ipairs(extraMods) do
        local found = false
        for i, m in ipairs(mods.result.mods) do
            if extra == (m.packageId or "") or extra == (m.packageIdPlayerFacing or "") then
                found = true
            end
        end
        if found == false then
            missing = extra
        end
    end
    checks = checks + 1
    if missing == "none" then
        rb.print("ok test mods: the mods of --extra-mods are active")
    else
        failures = failures + 1
        rb.print("FAIL test mods: a mod of --extra-mods is not among the active mods: " .. missing)
    end
end
checks = checks + 1
if bridge ~= nil then
    if bridge.loadedInSession == true then
        rb.print("ok test mods: the bridge is loaded")
    else
        failures = failures + 1
        rb.print("FAIL test mods: the bridge is not loaded in this session")
    end
else
    failures = failures + 1
    rb.print("FAIL test mods: the bridge is not among the active mods")
end
checks = checks + 1
if wantAts then
    if ats ~= nil then
        if ats.loadedInSession == true then
            rb.print("ok test mods: Animal Traits System loaded beside the mod")
        else
            failures = failures + 1
            rb.print("FAIL test mods: Animal Traits System is not loaded in this session")
        end
    else
        failures = failures + 1
        rb.print("FAIL test mods: --ats is on, but Animal Traits System is not among the active mods")
    end
else
    if ats == nil then
        rb.print("ok test mods: no Animal Traits System, as without --ats")
    else
        failures = failures + 1
        rb.print("FAIL test mods: --ats is off, but Animal Traits System is among the active mods")
    end
end
checks = checks + 1
if wantAg then
    if ag ~= nil then
        if ag.loadedInSession == true then
            rb.print("ok test mods: Animal Genetics loaded beside the mod")
        else
            failures = failures + 1
            rb.print("FAIL test mods: Animal Genetics is not loaded in this session")
        end
    else
        failures = failures + 1
        rb.print("FAIL test mods: --ag is on, but Animal Genetics is not among the active mods")
    end
else
    if ag == nil then
        rb.print("ok test mods: no Animal Genetics, as without --ag")
    else
        failures = failures + 1
        rb.print("FAIL test mods: --ag is off, but Animal Genetics is among the active mods")
    end
end

-- 3. the settings of the mod as the bridge sees them
local surf = rb.call("rimworld/list_mod_settings_surfaces", {})
local s = nil
for i, x in ipairs(surf.result.surfaces) do
    local sid = x.packageId or ""
    local shown = x.packageIdPlayerFacing or ""
    if sid == "vesilya.animalslaughtermanager" or shown == "vesilya.animalslaughtermanager" then
        s = x
    end
end
checks = checks + 1
if s ~= nil then
    local handle = s.handleTypeName or "?"
    local kind = s.settingsType or "?"
    if handle == "ASMMod" and kind == "ASM.ASMSettings" and s.hasSettingsWindow == true and s.hasPersistentState == true then
        rb.print("ok settings surface: ASMMod opens a settings window and holds an ASMSettings object")
    else
        failures = failures + 1
        rb.print("FAIL settings surface: handle " .. handle .. ", settings " .. kind .. ", window " .. (s.hasSettingsWindow and "yes" or "no") .. ", state " .. (s.hasPersistentState and "yes" or "no"))
    end
else
    failures = failures + 1
    rb.print("FAIL settings surface: the mod is not among the " .. surf.result.surfaceCount .. " surfaces")
end
local stg = rb.call("rimworld/get_mod_settings", { modId = "vesilya.animalslaughtermanager", maxDepth = 2 })
checks = checks + 1
if stg.result.success == true then
    -- By the name of each field: the bridge lists them in its own order (alphabetically, 18.12.2026), not as ASMSettings
    -- declares them. The loop assigns to local variables: the bridge takes no function and no field of a table.
    -- How many fields the settings hold is not checked: the known three must be there, the count and the names of the
    -- other fields go to the ok line (the fourth, showImpossibleItems, came with the release of ASM-0037; the check of
    -- exactly three made the run of 18.12.2026 red).
    local v1 = nil
    local v2 = nil
    local v3 = nil
    local others = ""
    for _, c in ipairs(stg.result.root.children or {}) do
        if (c.name or "?") ~= "enableLogging" and (c.name or "?") ~= "hideVanillaSlaughterButton" and (c.name or "?") ~= "confirmGlobalChange" then
            if others == "" then
                others = (c.name or "?")
            else
                others = others .. ", " .. (c.name or "?")
            end
        end
        if c.name == "enableLogging" then
            v1 = c.value
        end
        if c.name == "hideVanillaSlaughterButton" then
            v2 = c.value
        end
        if c.name == "confirmGlobalChange" then
            v3 = c.value
        end
    end
    local bools = false
    if (v1 == true or v1 == false) and (v2 == true or v2 == false) and (v3 == true or v3 == false) then
        bools = true
    end
    if (stg.result.topLevelSettingCount or 0) >= 3 and bools then
        rb.print("ok settings: " .. stg.result.topLevelSettingCount .. " top level fields, enableLogging, hideVanillaSlaughterButton and confirmGlobalChange, each true or false; other fields: " .. (others ~= "" and others or "none"))
    else
        failures = failures + 1
        rb.print("FAIL settings: " .. (stg.result.topLevelSettingCount or "?") .. " top level values, enableLogging, hideVanillaSlaughterButton and confirmGlobalChange = " .. (v1 == true and "true" or (v1 == false and "false" or "?")) .. ", " .. (v2 == true and "true" or (v2 == false and "false" or "?")) .. " and " .. (v3 == true and "true" or (v3 == false and "false" or "?")) .. ", true or false " .. (bools and "all three" or "not all three"))
    end
else
    failures = failures + 1
    rb.print("FAIL settings: the bridge did not read them: " .. (stg.result.message or (stg.message or "no message")))
end

rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase animal
-- 4. the map with the mod: colonists, an animal; ticks only with --param ticks=<N>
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
    local near = rb.call("rimworld/find_random_cell_near", { x = cx + 6, z = cz, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
    local sx = cx + 6
    local sz = cz
    if near.result.success or false then
        sx = near.result.cell.x
        sz = near.result.cell.z
    end
    local sp = rb.call("rimworld/spawn_thing", { defName = "Cow", x = sx, z = sz })
    local cow = nil
    if sp.result.success or false then
        cow = sp
    end
    checks = checks + 1
    if cow ~= nil then
        rb.print("ok animal: spawned at (" .. cow.result.cell.x .. ", " .. cow.result.cell.z .. "), colonist at (" .. cx .. ", " .. cz .. ")")
    else
        failures = failures + 1
        rb.print("FAIL animal: " .. (sp.result.message or (sp.message or "spawn failed")))
    end
    if cow ~= nil then
        local det = rb.call("rimworld/get_pawn_details", { pawnId = cow.result.thingId })
        checks = checks + 1
        -- By the fields the answer of get_pawn_details holds (the journal of 18.12.2026): pawn.defName, pawn.kindDef, pawn.dead.
        if det.result.pawn.defName == "Cow" and det.result.pawn.kindDef == "Cow" and det.result.pawn.dead == false then
            rb.print("ok animal: ThingDef and PawnKindDef Cow, " .. det.result.identity.lifeStage .. ", alive")
        else
            failures = failures + 1
            rb.print("FAIL animal: ThingDef " .. det.result.pawn.defName .. ", PawnKindDef " .. det.result.pawn.kindDef .. ", expected Cow, dead " .. (det.result.pawn.dead and "true" or "false"))
        end
        -- Ticks: only with --param ticks=<N>. The bridge advances the map by frames, a tick a frame, and stops after its own
        -- limit (18.12.2026: 60 requested, 3 in 11.2 s, status timedout), so the default run asks for no tick. The animal is
        -- read again by the fields the answer holds (pawnId, dead, position); its current job is not among them.
        if ticks > 0 then
            local step = rb.call("rimworld/step_game_ticks", { ticks = ticks })
            local advanced = step.result.advancedTicks or 0
            checks = checks + 1
            if advanced == ticks then
                rb.print("ok ticks: " .. advanced .. " ticks, game tick " .. (step.result.endTicksGame or 0))
            else
                failures = failures + 1
                rb.print("FAIL ticks: advanced " .. advanced .. " of " .. ticks .. ", the bridge: " .. (step.result.status or "none") .. ", " .. (step.result.message or "no message"))
            end
            local after = rb.call("rimworld/get_pawn_details", { pawnId = cow.result.thingId })
            checks = checks + 1
            if after.result.pawn.pawnId == cow.result.thingId and after.result.pawn.dead == false then
                rb.print("ok animal after the ticks: alive, at (" .. after.result.pawn.position.x .. ", " .. after.result.pawn.position.z .. ")")
            else
                failures = failures + 1
                rb.print("FAIL animal after the ticks: pawn " .. (after.result.pawn.pawnId or "none") .. ", dead " .. (after.result.pawn.dead and "true" or "false") .. ", expected " .. cow.result.thingId .. ", alive")
            end
        end
    end
end

rb.print(checks .. " checks, " .. failures .. " failures")
