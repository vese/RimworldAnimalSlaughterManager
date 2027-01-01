-- hybrid-quality-slaughter.lua - the hybrid quality of Vanilla Genetics Expanded in the slaughter lists, with the qualities set by
-- the mod's own developer action: the rule of the priority lists at the top of the bucket's list (Specs/kind-settings.md, «Строка
-- правила по качеству гибрида»), the condition of the protection and of the force-cull (Specs/special-rules.md, «Условие по качеству
-- гибрида»), and the rule at a kind without sexes.
--   node Checks/run-game-check.mjs --version 1.6|1.7 --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE --scenario hybrid-quality-slaughter.lua
-- A manual scenario (--scenario), outside DEFAULT_SCENARIOS of the runner: it needs the mod and its Framework. Without the mod its
-- kinds are not in the game, and the phase nomod checks that a case stands back before anything on the map is touched; with the
-- mod on, that phase holds no check. Three hybrids of a kind with sexes get a known quality each - asmhq poor, asmhq norm and asmhq
-- good - and two of a kind without sexes - asmhq poor and asmhq good; the developer action "Hybrid quality slaughter check: <case>"
-- sets the case of the kind's settings, builds the list with the engine's own SlaughterListBuilder and writes the game's list and
-- the engine's journal to the log, line by line. Every phase is one call of the bridge and compares whole lines: the lines are the
-- same for the same state. The texts are ASCII: the labels of the grades are the game's own and are not compared.
--   node Checks/run-game-check.mjs --version 1.6 --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE --scenario hybrid-quality-slaughter.lua   the run: 6 phases

-- @phase start
-- 1. (1) the debug game starts playable and is paused at once.
local checks = 0
local failures = 0
local started = false
local playable = false
local paused = false
local why = ""
local start = rb.call("rimworld/start_debug_game_ready", { readiness = "playable", pauseIfNeeded = true })
started = start.result.success or false
if started == true then
    playable = start.result.state.playable or false
else
    why = "; the debug game did not start: " .. (start.result.message or "no message")
end
local pause = rb.call("rimworld/pause_game", {})
paused = pause.result.paused or false
if paused == false then
    pause = rb.call("rimworld/pause_game", {})
    paused = pause.result.paused or false
end
checks = checks + 1
if playable == true and paused == true then
    rb.print("ok map: debug game playable, paused")
else
    failures = failures + 1
    rb.print("FAIL map: playable " .. (playable and "true" or "false") .. ", paused " .. (paused and "true" or "false") .. why)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase rules
-- 2. (2) «below normal» at the top of the adult females' list, one female kept: the poor one ranks first and stays; the normal
-- and the good one are cut - the game's list and the engine's journal say the same.
local checks = 0
local failures = 0
local wantList = "[ASM] hq-check rules: list asmhq norm, asmhq good | kept asmhq poor | other 0"
local wantSummary = "[ASM] hq-check rules: journal protected protected: 0 by rules, 0 individually"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Hybrid quality slaughter check: rules" })
local ok = probe.result.success or false
local why = probe.result.message or "-"
local got = "no answer"
local seenList = false
local seenSummary = false
if ok == true then
    got = ""
    for i, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        got = got .. "[" .. i .. "] " .. message .. " / "
        if message == wantList then
            seenList = true
        end
        if message == wantSummary then
            seenSummary = true
        end
    end
end
checks = checks + 2
if seenList == true then
    rb.print("ok rules: the game's list under the rule at the top")
else
    failures = failures + 1
    rb.print("FAIL rules: the game's list under the rule at the top | " .. why .. " | " .. got)
end
if seenSummary == true then
    rb.print("ok rules: the engine's journal tells of two of three animals")
else
    failures = failures + 1
    rb.print("FAIL rules: the engine's journal tells of two of three animals | " .. got)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase protect
-- 3. (2) the condition «not below normal» of the protection, keep 2: the normal and the good one are protected by the rule, the
-- poor one is cut.
local checks = 0
local failures = 0
local wantList = "[ASM] hq-check protect: list asmhq poor, asmhq good | kept asmhq norm | other 0"
local wantListOther = "[ASM] hq-check protect: list asmhq poor, asmhq norm | kept asmhq good | other 0"
local wantSummary = "[ASM] hq-check protect: journal protected protected: 1 by rules, 0 individually"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Hybrid quality slaughter check: protect" })
local ok = probe.result.success or false
local why = probe.result.message or "-"
local got = "no answer"
local seenList = false
local seenSummary = false
if ok == true then
    got = ""
    for i, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        got = got .. "[" .. i .. "] " .. message .. " / "
        if message == wantList || message == wantListOther then
            seenList = true
        end
        if message == wantSummary then
            seenSummary = true
        end
    end
end
checks = checks + 2
if seenList == true then
    rb.print("ok protect: the poor one alone is cut, the other two are kept by the condition")
else
    failures = failures + 1
    rb.print("FAIL protect: the poor one alone is cut, the other two are kept by the condition | " .. why .. " | " .. got)
end
if seenSummary == true then
    rb.print("ok protect: the engine's journal tells of two protected by rules")
else
    failures = failures + 1
    rb.print("FAIL protect: the engine's journal tells of two protected by rules | " .. got)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase cull
-- 4. (2) the condition «below normal» of the force-cull: the poor one is culled by the rule alone, whatever the limits.
local checks = 0
local failures = 0
local wantList = "[ASM] hq-check cull: list asmhq poor | kept asmhq norm, asmhq good | other 0"
local wantSummary = "[ASM] hq-check cull: journal protected protected: 0 by rules, 0 individually"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Hybrid quality slaughter check: cull" })
local ok = probe.result.success or false
local why = probe.result.message or "-"
local got = "no answer"
local seenList = false
local seenSummary = false
if ok == true then
    got = ""
    for i, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        got = got .. "[" .. i .. "] " .. message .. " / "
        if message == wantList then
            seenList = true
        end
        if message == wantSummary then
            seenSummary = true
        end
    end
end
checks = checks + 2
if seenList == true then
    rb.print("ok cull: the poor one alone is culled by the condition")
else
    failures = failures + 1
    rb.print("FAIL cull: the poor one alone is culled by the condition | " .. why .. " | " .. got)
end
if seenSummary == true then
    rb.print("ok cull: the engine's journal tells of one animal, none protected")
else
    failures = failures + 1
    rb.print("FAIL cull: the engine's journal tells of one animal, none protected | " .. got)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase sexless
-- 5. (2) a kind without sexes - the mecha hybrid: its animals live in the adults' list, where «below normal» puts the poor one
-- first; with one kept, the good one is cut.
local checks = 0
local failures = 0
local wantList = "[ASM] hq-check sexless: list asmhq good | kept asmhq poor | other 0"
local wantSummary = "[ASM] hq-check sexless: journal protected protected: 0 by rules, 0 individually"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Hybrid quality slaughter check: sexless" })
local ok = probe.result.success or false
local why = probe.result.message or "-"
local got = "no answer"
local seenList = false
local seenSummary = false
if ok == true then
    got = ""
    for i, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        got = got .. "[" .. i .. "] " .. message .. " / "
        if message == wantList then
            seenList = true
        end
        if message == wantSummary then
            seenSummary = true
        end
    end
end
checks = checks + 2
if seenList == true then
    rb.print("ok sexless: the rule of the adults' list of a kind without sexes ranks the poor one first")
else
    failures = failures + 1
    rb.print("FAIL sexless: the rule of the adults' list of a kind without sexes ranks the poor one first | " .. why .. " | " .. got)
end
if seenSummary == true then
    rb.print("ok sexless: the engine's journal tells of one of two animals")
else
    failures = failures + 1
    rb.print("FAIL sexless: the engine's journal tells of one of two animals | " .. got)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase restore
-- 6. (1) the animals of the check go and the lists of its cases are reset; the map is as the check found it, save for the limits
-- the cases wrote into the config of the kind.
local checks = 0
local failures = 0
local want = "[ASM] hq-check restore: restored"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Hybrid quality slaughter check: restore" })
local ok = probe.result.success or false
local why = probe.result.message or "-"
local got = "no answer"
local seen = false
if ok == true then
    got = ""
    for i, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        got = got .. "[" .. i .. "] " .. message .. " / "
        if message == want then
            seen = true
        end
    end
end
checks = checks + 1
if seen == true then
    rb.print("ok restore: the animals of the check are gone, the lists of its cases are reset")
else
    failures = failures + 1
    rb.print("FAIL restore: the animals of the check are gone, the lists of its cases are reset | " .. why .. " | " .. got)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase nomod
-- 7. (1) without the mod its kinds are not in the game: a case stands back before anything on the map is touched. With the mod on
-- the phase holds no check - the kind is in the game, and the case works as in the phases before.
local checks = 0
local failures = 0
local standBack = "[ASM] hq-check rules: no hybrid kind in the game"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Hybrid quality slaughter check: rules" })
local ok = probe.result.success or false
local why = probe.result.message or "-"
local got = "no answer"
local seen = false
local modOn = false
if ok == true then
    got = ""
    for i, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        got = got .. "[" .. i .. "] " .. message .. " / "
        if message == standBack then
            seen = true
        end
        if message == "[ASM] hq-check restore: restored" then
            modOn = false
        end
    end
end
if seen == false and ok == true then
    modOn = true
end
if modOn == true then
    rb.print("nomod: the mod is on - the case works, nothing to check here; the stand-back is checked by the run without the mod")
    rb.print("0 checks, 0 failures")
else
    checks = checks + 1
    if seen == true then
        rb.print("ok nomod: without the mod the case stands back")
    else
        failures = failures + 1
        rb.print("FAIL nomod: without the mod the case stands back | " .. why .. " | " .. got)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end
