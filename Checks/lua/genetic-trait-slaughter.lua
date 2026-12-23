-- genetic-trait-slaughter.lua - the genetic traits of Animal Genetics in the slaughter list, with values set by the mod's
-- own developer action (ASM-0108): a priority rule by a genetic trait (Specs/kind-settings.md, the rule line by a genetic
-- trait), the rank and the journal line of every animal (Specs/slaughter-list.md, the rank, the layout of the choice), the
-- condition of the special lists (Specs/special-rules.md, the condition by a genetic trait) and the signals of the
-- sort (Specs/slaughter-list.md, the signals by genetic traits).
--   node Checks/run-game-check.mjs --version 1.6 --ag --scenario genetic-trait-slaughter.lua          the run: 5 phases, 20 checks
-- (--version 1.7 for the 1.7 assemblies). A manual scenario (--scenario), outside DEFAULT_SCENARIOS of the runner: it
-- needs Animal Genetics. Without --ag the run does not go on: one line "FAIL run: ..." and "1 checks, 1 failures".
-- Three cows of the player's - asmgt low (70 %), asmgt norm (100 %), asmgt high (130 %) - get every genetic trait the mod
-- counts set to its share by the developer action "Genetic trait slaughter check: <case>" (category ASM is a caption, not a
-- folder of the path); the action sets the case of the kind's settings, reads the game's slaughter list back and writes
-- one line per fact to the log. The lines are the same for the same state and the bridge reads them back: the scenario
-- compares whole lines. A journal line carries the facts of the animal's line of the selection journal - its rank by the
-- bucket's rules, its signals, what became of it - without the journal's indentation; the journal itself goes to the
-- game's log too. In FAIL lines the whole answer of the bridge is printed after "got".
-- The expected lines (Checks/README.md names the cases):
--   every case   [ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3
--   rules        the bucket's list is [Health above 100 %, Health below 100 %], the females' limit 1
--                [ASM] gt-check rules: list asmgt norm, asmgt low | kept asmgt high | other 0
--                [ASM] gt-check rules: journal asmgt norm - rank 1 (no rule); signals: 0.00 (genetic traits 0.00); culled
--                [ASM] gt-check rules: journal asmgt low - rank 0.5 (rule 2 of 2); signals: -0.21 (genetic traits -0.21); culled
--                [ASM] gt-check rules: journal asmgt high - rank 0 (rule 1 of 2); signals: 0.23 (genetic traits 0.23); kept
--   protect      the protection list is [Health above 100 %] for 2 animals, no priority rules, the females' limit 1
--                [ASM] gt-check protect: list asmgt low, asmgt norm | kept asmgt high | other 0
--                [ASM] gt-check protect: journal asmgt high - rank 1 (no rules); signals: 0.23 (genetic traits 0.23); kept
--                [ASM] gt-check protect: journal asmgt low - rank 1 (no rules); signals: -0.21 (genetic traits -0.21); culled
--                [ASM] gt-check protect: journal asmgt norm - rank 1 (no rules); signals: 0.00 (genetic traits 0.00); culled
--   cull         the force-cull list is [Health below 100 %], no limits
--                [ASM] gt-check cull: list asmgt low | kept asmgt norm, asmgt high | other 0
--                [ASM] gt-check cull: journal asmgt low - rank 1 (no rules); signals: -0.21 (genetic traits -0.21); culled
--                [ASM] gt-check cull: summary 1 of 3; protected 0 by rules
--   signals      one rank for all three (a rule every animal matches), the females' limit 2: the 70 % one goes before the
--                oldest one at 100 %
--                [ASM] gt-check signals: list asmgt low | kept asmgt norm, asmgt high | other 0
--                [ASM] gt-check signals: journal asmgt low - rank 0 (rule 1 of 1); signals: -0.21 (genetic traits -0.21); culled
--                [ASM] gt-check signals: journal asmgt norm - rank 0 (rule 1 of 1); signals: 0.00 (genetic traits 0.00); kept
--                [ASM] gt-check signals: journal asmgt high - rank 0 (rule 1 of 1); signals: 0.23 (genetic traits 0.23); kept
-- What it does not check: the selection journal as the mod writes it under its "verbose logging" setting (the map's name
-- in its first line, the indented lines - the game's log holds them, the scenario compares the facts), the window of the
-- kind's settings (the label's click and the threshold field), an animal without a record of the genetic trait and a
-- value that is not a finite number. "other N" in a list line counts cows of the player's the action did not make: with
-- N above 0 the case's limits count them too and the line differs.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.

-- @phase start
-- 1. (1) the debug game starts (28 to 59 s on the machine) playable and is paused at once; without Animal Genetics
-- (no --ag) the phase ends here and the others hold no check.
local checks = 0
local failures = 0
local ag = params.ag or false
local started = false
local playable = false
local paused = false
local why = ""
if ag == true then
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
end
checks = checks + 1
if ag == false then
    failures = failures + 1
    rb.print("FAIL run: the scenario needs Animal Genetics - run it with --ag (params.ag is not true)")
elseif playable == true and paused == true then
    rb.print("ok map: debug game playable, paused")
else
    failures = failures + 1
    rb.print("FAIL map: playable " .. (playable and "true" or "false") .. ", paused " .. (paused and "true" or "false") .. why)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase rules
-- 2. (5) the values read back; with both rules in the bucket's list the slaughter list is asmgt norm, asmgt low; the
-- journal: high - the top rule, low - the second one, norm - no rule (the value at the threshold is neither below nor
-- above it).
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check rules: list asmgt norm, asmgt low | kept asmgt high | other 0"
local wantNorm = "[ASM] gt-check rules: journal asmgt norm - rank 1 (no rule); signals: 0.00 (genetic traits 0.00); culled"
local wantLow = "[ASM] gt-check rules: journal asmgt low - rank 0.5 (rule 2 of 2); signals: -0.21 (genetic traits -0.21); culled"
local wantHigh = "[ASM] gt-check rules: journal asmgt high - rank 0 (rule 1 of 2); signals: 0.23 (genetic traits 0.23); kept"
local ok = false
local why = "-"
local got = "no answer"
if ag == true then
    local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: rules" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            got = got .. "[" .. i .. "] " .. (entry.message or "no message") .. " / "
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    local found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantValues then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok rules values")
    else
        failures = failures + 1
        rb.print("FAIL rules values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantList then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok rules list")
    else
        failures = failures + 1
        rb.print("FAIL rules list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantNorm then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok rules journal: asmgt norm")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: asmgt norm: got " .. got .. " (bridge: " .. why .. "), expected " .. wantNorm)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantLow then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok rules journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantHigh then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok rules journal: asmgt high")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: asmgt high: got " .. got .. " (bridge: " .. why .. "), expected " .. wantHigh)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase protect
-- 3. (5) the protection list is [Health above 100 %] for 2: only asmgt high meets it - it is protected and kept, though it
-- takes the place of the limit; the other two go, by the signals.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check protect: list asmgt low, asmgt norm | kept asmgt high | other 0"
local wantHigh = "[ASM] gt-check protect: journal asmgt high - rank 1 (no rules); signals: 0.23 (genetic traits 0.23); kept"
local wantLow = "[ASM] gt-check protect: journal asmgt low - rank 1 (no rules); signals: -0.21 (genetic traits -0.21); culled"
local wantNorm = "[ASM] gt-check protect: journal asmgt norm - rank 1 (no rules); signals: 0.00 (genetic traits 0.00); culled"
local ok = false
local why = "-"
local got = "no answer"
if ag == true then
    local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: protect" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            got = got .. "[" .. i .. "] " .. (entry.message or "no message") .. " / "
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    local found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantValues then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok protect values")
    else
        failures = failures + 1
        rb.print("FAIL protect values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantList then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok protect list")
    else
        failures = failures + 1
        rb.print("FAIL protect list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantHigh then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok protect journal: asmgt high")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: asmgt high: got " .. got .. " (bridge: " .. why .. "), expected " .. wantHigh)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantLow then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok protect journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantNorm then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok protect journal: asmgt norm")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: asmgt norm: got " .. got .. " (bridge: " .. why .. "), expected " .. wantNorm)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase cull
-- 4. (4) the force-cull list is [Health below 100 %], the limits off: asmgt low goes whatever the limits; no animal is
-- protected.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check cull: list asmgt low | kept asmgt norm, asmgt high | other 0"
local wantLow = "[ASM] gt-check cull: journal asmgt low - rank 1 (no rules); signals: -0.21 (genetic traits -0.21); culled"
local wantSummary = "[ASM] gt-check cull: summary 1 of 3; protected 0 by rules"
local ok = false
local why = "-"
local got = "no answer"
if ag == true then
    local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: cull" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            got = got .. "[" .. i .. "] " .. (entry.message or "no message") .. " / "
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    local found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantValues then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok cull values")
    else
        failures = failures + 1
        rb.print("FAIL cull values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantList then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok cull list")
    else
        failures = failures + 1
        rb.print("FAIL cull list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantLow then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok cull journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL cull journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantSummary then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok cull journal: summary")
    else
        failures = failures + 1
        rb.print("FAIL cull journal: summary: got " .. got .. " (bridge: " .. why .. "), expected " .. wantSummary)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase signals
-- 5. (5) no rule tells the animals apart, the females' limit 2: of one rank the one with the worse genetic traits goes
-- first - asmgt low, though asmgt norm is the oldest.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check signals: list asmgt low | kept asmgt norm, asmgt high | other 0"
local wantLow = "[ASM] gt-check signals: journal asmgt low - rank 0 (rule 1 of 1); signals: -0.21 (genetic traits -0.21); culled"
local wantNorm = "[ASM] gt-check signals: journal asmgt norm - rank 0 (rule 1 of 1); signals: 0.00 (genetic traits 0.00); kept"
local wantHigh = "[ASM] gt-check signals: journal asmgt high - rank 0 (rule 1 of 1); signals: 0.23 (genetic traits 0.23); kept"
local ok = false
local why = "-"
local got = "no answer"
if ag == true then
    local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: signals" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            got = got .. "[" .. i .. "] " .. (entry.message or "no message") .. " / "
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    local found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantValues then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok signals values")
    else
        failures = failures + 1
        rb.print("FAIL signals values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantList then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok signals list")
    else
        failures = failures + 1
        rb.print("FAIL signals list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantLow then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok signals journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantNorm then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok signals journal: asmgt norm")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: asmgt norm: got " .. got .. " (bridge: " .. why .. "), expected " .. wantNorm)
    end
    found = false
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            if (entry.message or "no message") == wantHigh then
                found = true
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok signals journal: asmgt high")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: asmgt high: got " .. got .. " (bridge: " .. why .. "), expected " .. wantHigh)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end
