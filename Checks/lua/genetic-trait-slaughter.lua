-- genetic-trait-slaughter.lua - the genetic traits of Animal Genetics in the slaughter list, with values set by the mod's
-- own developer action (ASM-0108): a priority rule by a genetic trait (Specs/kind-settings.md, the rule line by a genetic
-- trait), the rank and the journal line of every animal (Specs/slaughter-list.md, the rank, the layout of the choice), the
-- condition of the special lists (Specs/special-rules.md, the condition by a genetic trait) and the signals of the
-- sort (Specs/slaughter-list.md, the signals by genetic traits).
--   node Checks/run-game-check.mjs --version 1.6 --ag --scenario genetic-trait-slaughter.lua          the run: 6 phases, 31 checks
-- (--version 1.7 for the 1.7 assemblies). A manual scenario (--scenario), outside DEFAULT_SCENARIOS of the runner: it
-- needs Animal Genetics. Without --ag the phase start prints one line "FAIL run: ..." and "1 checks, 1 failures", the
-- map is not started, and the runner does not run the phases after it.
-- Three cows of the player's - asmgt low (70 %), asmgt norm (100 %), asmgt high (130 %) - get every genetic trait the mod
-- counts set to its share by the developer action "Genetic trait slaughter check: <case>" (category ASM is a caption, not a
-- folder of the path). The action sets the case of the kind's settings, builds the list with the engine's own
-- SlaughterListBuilder and a journal, writes the journal to the game's log, and then gives every line of that journal
-- to the log again as one message "[ASM] gt-check <case>: journal <line>": the engine's text, only the indentation cut and
-- the dash between an animal's name and its facts (U+2014) as a hyphen - the text of a scenario is ASCII. The lines are
-- the same for the same state and the bridge reads them back: the scenario compares whole lines. Every FAIL line prints
-- the whole answer of the bridge after "got".
-- Before the first change on a map the action keeps what the map had - the kind's priority rules of every bucket and
-- its special lists, the game's config of the kind - once per map, and remembers the animals it made; "Genetic trait
-- slaughter check: restore" puts it all back and takes those animals out. A case never takes an animal by its name: an
-- animal of anyone's that carries one of the check's names is not touched.
-- The expected lines (the journal of the engine: its summary, its line of the bucket, its line of every candidate):
--   every case   [ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3
--   rules        the bucket's list is [Health above 100 %, Health below 100 %], the females' limit 1
--                [ASM] gt-check rules: list asmgt low, asmgt norm | kept asmgt high | other 0
--                [ASM] gt-check rules: game list asmgt norm, asmgt low
--                [ASM] gt-check rules: journal Slaughter list: 2 of 4 animals; protected: 0 by rules, 0 individually
--                [ASM] gt-check rules: journal females: limit 1 (0 protected) - 3 candidates, culled 2: asmgt norm, asmgt low; pregnant deferred: none
--                [ASM] gt-check rules: journal 1. asmgt norm - rank 1 (no rule); signals: 0.00 (genetic traits 0.00), not sick; age 4.0; culled
--                [ASM] gt-check rules: journal 2. asmgt low - rank 0.5 (rule 2 of 2); signals: -0.21 (genetic traits -0.21), not sick; age 2.0; culled
--                [ASM] gt-check rules: journal 3. asmgt high - rank 0 (rule 1 of 2); signals: 0.23 (genetic traits 0.23), not sick; age 3.0; kept
--   protect      the protection list is [Health above 100 %] for 2 animals, no priority rules, the females' limit 1: the
--                protected animal is out of the buckets, so the journal has no line of its own for it
--                [ASM] gt-check protect: list asmgt low, asmgt norm | kept asmgt high | other 0
--                [ASM] gt-check protect: game list asmgt low, asmgt norm
--                [ASM] gt-check protect: journal Slaughter list: 2 of 4 animals; protected: 1 by rules, 0 individually
--                [ASM] gt-check protect: journal females: limit 1 (1 protected) - 2 candidates, culled 2: asmgt low, asmgt norm; pregnant deferred: none
--                [ASM] gt-check protect: journal 1. asmgt low - rank 1 (no rules); signals: -0.21 (genetic traits -0.21), not sick; age 2.0; culled
--                [ASM] gt-check protect: journal 2. asmgt norm - rank 1 (no rules); signals: 0.00 (genetic traits 0.00), not sick; age 4.0; culled
--   cull         the force-cull list is [Health below 100 %], no limits: no bucket line, the rule's line and the summary
--                [ASM] gt-check cull: list asmgt low | kept asmgt norm, asmgt high | other 0
--                [ASM] gt-check cull: journal force-cull rules: asmgt low
--                [ASM] gt-check cull: journal Slaughter list: 1 of 4 animals; protected: 0 by rules, 0 individually
--   signals      one rank for all three (a rule every animal matches), the females' limit 2: the 70 % one goes before the
--                oldest one at 100 %
--                [ASM] gt-check signals: list asmgt low | kept asmgt norm, asmgt high | other 0
--                [ASM] gt-check signals: journal Slaughter list: 1 of 4 animals; protected: 0 by rules, 0 individually
--                [ASM] gt-check signals: journal females: limit 2 (0 protected) - 3 candidates, culled 1: asmgt low; pregnant deferred: none
--                [ASM] gt-check signals: journal 1. asmgt low - rank 0 (rule 1 of 1); signals: -0.21 (genetic traits -0.21), not sick; age 2.0; culled
--                [ASM] gt-check signals: journal 2. asmgt norm - rank 0 (rule 1 of 1); signals: 0.00 (genetic traits 0.00), not sick; age 4.0; kept
--                [ASM] gt-check signals: journal 3. asmgt high - rank 0 (rule 1 of 1); signals: 0.23 (genetic traits 0.23), not sick; age 3.0; kept
--   restore       the map as it was before the first case - the check's animals gone, the kind's rules and special lists
--                back to none, the game's config of the kind back to what it held before the first case (on the debug map
--                the game's default: it gives every kind of animal a config when a map is loaded), the game's list empty
--                [ASM] gt-check restore: state restored | priority 0 | protect 0 | cull 0
--                [ASM] gt-check restore: config total -1, males -1, males young -1, females -1, females young -1, bonded False, pregnant False | before config total -1, males -1, males young -1, females -1, females young -1, bonded False, pregnant False
--                [ASM] gt-check restore: game list none
--                [ASM] gt-check restore: animals 0 | named 0
-- The summary line counts every animal of the player's on the map, of any kind: with other animals there the line differs
-- (the first live run with the action: "of 4 animals" - three of the check's and one more; the diagnostic line "other animals"
-- names them). The head line - "Slaughter list: N of M animals; protected: ..." - the engine writes together with the lines
-- under it, one message; the action gives the head line to the check the same way: it listens to the game's log callback
-- (Application.logMessageReceived) around the engine's build and takes the first line of that message.
-- The list line names the animals in a fixed order (low, norm, high), whatever the order of the game's list. The order
-- is checked twice: by the journal's lines ("1. asmgt norm", "2. asmgt low") and by "game list" - the game's own list in
-- its own order - in rules and protect (in cull and signals that list holds one animal). "other animals" is a diagnostic
-- line the scenario does not compare.
-- "of 4 animals" is the literal of the debug start: three cows of the check and its one starting pet (Monkey (Vladimir)).
-- Should the composition of the debug start change, "journal: summary" goes red and the literal is renewed.
-- What it does not check: the journal as the mod writes it to the game's log under its "verbose logging" setting (the
-- map's name in its first line, the indented lines - by the game's log), the window of the kind's settings (the label's
-- click and the threshold field), an animal without a record of the genetic trait and a value that is not a finite
-- number. "other N" in a list line counts cows of the player's the action did not make: with N above 0 the case's limits
-- count them too and the lines differ.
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
-- 2. (8) the values read back; the game's list and its own order; the engine's journal with both rules in the bucket's list: the summary,
-- the bucket's line, and a line of every animal - high by the top rule, low by the second one, norm by no rule (the
-- value at the threshold is neither below nor above it).
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check rules: list asmgt low, asmgt norm | kept asmgt high | other 0"
local wantGameList = "[ASM] gt-check rules: game list asmgt norm, asmgt low"
local wantSummary = "[ASM] gt-check rules: journal Slaughter list: 2 of 4 animals; protected: 0 by rules, 0 individually"
local wantFemales = "[ASM] gt-check rules: journal females: limit 1 (0 protected) - 3 candidates, culled 2: asmgt norm, asmgt low; pregnant deferred: none"
local wantNorm = "[ASM] gt-check rules: journal 1. asmgt norm - rank 1 (no rule); signals: 0.00 (genetic traits 0.00), not sick; age 4.0; culled"
local wantLow = "[ASM] gt-check rules: journal 2. asmgt low - rank 0.5 (rule 2 of 2); signals: -0.21 (genetic traits -0.21), not sick; age 2.0; culled"
local wantHigh = "[ASM] gt-check rules: journal 3. asmgt high - rank 0 (rule 1 of 2); signals: 0.23 (genetic traits 0.23), not sick; age 3.0; kept"
local probe = nil
local ok = false
local why = "-"
local got = "no answer"
local seenValues = false
local seenList = false
local seenGameList = false
local seenSummary = false
local seenFemales = false
local seenNorm = false
local seenLow = false
local seenHigh = false
if ag == true then
    probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: rules" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            local message = entry.message or "no message"
            got = got .. "[" .. i .. "] " .. message .. " / "
            if message == wantValues then
                seenValues = true
            end
            if message == wantList then
                seenList = true
            end
            if message == wantGameList then
                seenGameList = true
            end
            if message == wantSummary then
                seenSummary = true
            end
            if message == wantFemales then
                seenFemales = true
            end
            if message == wantNorm then
                seenNorm = true
            end
            if message == wantLow then
                seenLow = true
            end
            if message == wantHigh then
                seenHigh = true
            end
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    checks = checks + 1
    if seenValues == true then
        rb.print("ok rules values")
    else
        failures = failures + 1
        rb.print("FAIL rules values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    checks = checks + 1
    if seenList == true then
        rb.print("ok rules list")
    else
        failures = failures + 1
        rb.print("FAIL rules list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    checks = checks + 1
    if seenGameList == true then
        rb.print("ok rules game list")
    else
        failures = failures + 1
        rb.print("FAIL rules game list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantGameList)
    end
    checks = checks + 1
    if seenSummary == true then
        rb.print("ok rules journal: summary")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: summary: got " .. got .. " (bridge: " .. why .. "), expected " .. wantSummary)
    end
    checks = checks + 1
    if seenFemales == true then
        rb.print("ok rules journal: females")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: females: got " .. got .. " (bridge: " .. why .. "), expected " .. wantFemales)
    end
    checks = checks + 1
    if seenNorm == true then
        rb.print("ok rules journal: asmgt norm")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: asmgt norm: got " .. got .. " (bridge: " .. why .. "), expected " .. wantNorm)
    end
    checks = checks + 1
    if seenLow == true then
        rb.print("ok rules journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    checks = checks + 1
    if seenHigh == true then
        rb.print("ok rules journal: asmgt high")
    else
        failures = failures + 1
        rb.print("FAIL rules journal: asmgt high: got " .. got .. " (bridge: " .. why .. "), expected " .. wantHigh)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase protect
-- 3. (7) the protection list is [Health above 100 %] for 2: only asmgt high meets it - protected, so out of the buckets
-- and kept, though it takes the place of the limit; the journal's summary counts it protected; the other two go by the
-- signals.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check protect: list asmgt low, asmgt norm | kept asmgt high | other 0"
local wantGameList = "[ASM] gt-check protect: game list asmgt low, asmgt norm"
local wantSummary = "[ASM] gt-check protect: journal Slaughter list: 2 of 4 animals; protected: 1 by rules, 0 individually"
local wantFemales = "[ASM] gt-check protect: journal females: limit 1 (1 protected) - 2 candidates, culled 2: asmgt low, asmgt norm; pregnant deferred: none"
local wantLow = "[ASM] gt-check protect: journal 1. asmgt low - rank 1 (no rules); signals: -0.21 (genetic traits -0.21), not sick; age 2.0; culled"
local wantNorm = "[ASM] gt-check protect: journal 2. asmgt norm - rank 1 (no rules); signals: 0.00 (genetic traits 0.00), not sick; age 4.0; culled"
local probe = nil
local ok = false
local why = "-"
local got = "no answer"
local seenValues = false
local seenList = false
local seenGameList = false
local seenSummary = false
local seenFemales = false
local seenLow = false
local seenNorm = false
if ag == true then
    probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: protect" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            local message = entry.message or "no message"
            got = got .. "[" .. i .. "] " .. message .. " / "
            if message == wantValues then
                seenValues = true
            end
            if message == wantList then
                seenList = true
            end
            if message == wantGameList then
                seenGameList = true
            end
            if message == wantSummary then
                seenSummary = true
            end
            if message == wantFemales then
                seenFemales = true
            end
            if message == wantLow then
                seenLow = true
            end
            if message == wantNorm then
                seenNorm = true
            end
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    checks = checks + 1
    if seenValues == true then
        rb.print("ok protect values")
    else
        failures = failures + 1
        rb.print("FAIL protect values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    checks = checks + 1
    if seenList == true then
        rb.print("ok protect list")
    else
        failures = failures + 1
        rb.print("FAIL protect list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    checks = checks + 1
    if seenGameList == true then
        rb.print("ok protect game list")
    else
        failures = failures + 1
        rb.print("FAIL protect game list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantGameList)
    end
    checks = checks + 1
    if seenSummary == true then
        rb.print("ok protect journal: summary")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: summary: got " .. got .. " (bridge: " .. why .. "), expected " .. wantSummary)
    end
    checks = checks + 1
    if seenFemales == true then
        rb.print("ok protect journal: females")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: females: got " .. got .. " (bridge: " .. why .. "), expected " .. wantFemales)
    end
    checks = checks + 1
    if seenLow == true then
        rb.print("ok protect journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    checks = checks + 1
    if seenNorm == true then
        rb.print("ok protect journal: asmgt norm")
    else
        failures = failures + 1
        rb.print("FAIL protect journal: asmgt norm: got " .. got .. " (bridge: " .. why .. "), expected " .. wantNorm)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase cull
-- 4. (4) the force-cull list is [Health below 100 %], the limits off: asmgt low goes whatever the limits - the journal's
-- line of the rules names it alone; no animal is protected.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check cull: list asmgt low | kept asmgt norm, asmgt high | other 0"
local wantForceCull = "[ASM] gt-check cull: journal force-cull rules: asmgt low"
local wantSummary = "[ASM] gt-check cull: journal Slaughter list: 1 of 4 animals; protected: 0 by rules, 0 individually"
local probe = nil
local ok = false
local why = "-"
local got = "no answer"
local seenValues = false
local seenList = false
local seenForceCull = false
local seenSummary = false
if ag == true then
    probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: cull" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            local message = entry.message or "no message"
            got = got .. "[" .. i .. "] " .. message .. " / "
            if message == wantValues then
                seenValues = true
            end
            if message == wantList then
                seenList = true
            end
            if message == wantForceCull then
                seenForceCull = true
            end
            if message == wantSummary then
                seenSummary = true
            end
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    checks = checks + 1
    if seenValues == true then
        rb.print("ok cull values")
    else
        failures = failures + 1
        rb.print("FAIL cull values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    checks = checks + 1
    if seenList == true then
        rb.print("ok cull list")
    else
        failures = failures + 1
        rb.print("FAIL cull list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    checks = checks + 1
    if seenForceCull == true then
        rb.print("ok cull journal: force-cull")
    else
        failures = failures + 1
        rb.print("FAIL cull journal: force-cull: got " .. got .. " (bridge: " .. why .. "), expected " .. wantForceCull)
    end
    checks = checks + 1
    if seenSummary == true then
        rb.print("ok cull journal: summary")
    else
        failures = failures + 1
        rb.print("FAIL cull journal: summary: got " .. got .. " (bridge: " .. why .. "), expected " .. wantSummary)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase signals
-- 5. (7) no rule tells the animals apart, the females' limit 2: of one rank the one with the worse genetic traits goes
-- first - asmgt low, though asmgt norm is the oldest.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantValues = "[ASM] gt-check: values | asmgt low 0.7 | asmgt norm 1 | asmgt high 1.3"
local wantList = "[ASM] gt-check signals: list asmgt low | kept asmgt norm, asmgt high | other 0"
local wantSummary = "[ASM] gt-check signals: journal Slaughter list: 1 of 4 animals; protected: 0 by rules, 0 individually"
local wantFemales = "[ASM] gt-check signals: journal females: limit 2 (0 protected) - 3 candidates, culled 1: asmgt low; pregnant deferred: none"
local wantLow = "[ASM] gt-check signals: journal 1. asmgt low - rank 0 (rule 1 of 1); signals: -0.21 (genetic traits -0.21), not sick; age 2.0; culled"
local wantNorm = "[ASM] gt-check signals: journal 2. asmgt norm - rank 0 (rule 1 of 1); signals: 0.00 (genetic traits 0.00), not sick; age 4.0; kept"
local wantHigh = "[ASM] gt-check signals: journal 3. asmgt high - rank 0 (rule 1 of 1); signals: 0.23 (genetic traits 0.23), not sick; age 3.0; kept"
local probe = nil
local ok = false
local why = "-"
local got = "no answer"
local seenValues = false
local seenList = false
local seenSummary = false
local seenFemales = false
local seenLow = false
local seenNorm = false
local seenHigh = false
if ag == true then
    probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: signals" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            local message = entry.message or "no message"
            got = got .. "[" .. i .. "] " .. message .. " / "
            if message == wantValues then
                seenValues = true
            end
            if message == wantList then
                seenList = true
            end
            if message == wantSummary then
                seenSummary = true
            end
            if message == wantFemales then
                seenFemales = true
            end
            if message == wantLow then
                seenLow = true
            end
            if message == wantNorm then
                seenNorm = true
            end
            if message == wantHigh then
                seenHigh = true
            end
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    checks = checks + 1
    if seenValues == true then
        rb.print("ok signals values")
    else
        failures = failures + 1
        rb.print("FAIL signals values: got " .. got .. " (bridge: " .. why .. "), expected " .. wantValues)
    end
    checks = checks + 1
    if seenList == true then
        rb.print("ok signals list")
    else
        failures = failures + 1
        rb.print("FAIL signals list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantList)
    end
    checks = checks + 1
    if seenSummary == true then
        rb.print("ok signals journal: summary")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: summary: got " .. got .. " (bridge: " .. why .. "), expected " .. wantSummary)
    end
    checks = checks + 1
    if seenFemales == true then
        rb.print("ok signals journal: females")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: females: got " .. got .. " (bridge: " .. why .. "), expected " .. wantFemales)
    end
    checks = checks + 1
    if seenLow == true then
        rb.print("ok signals journal: asmgt low")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: asmgt low: got " .. got .. " (bridge: " .. why .. "), expected " .. wantLow)
    end
    checks = checks + 1
    if seenNorm == true then
        rb.print("ok signals journal: asmgt norm")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: asmgt norm: got " .. got .. " (bridge: " .. why .. "), expected " .. wantNorm)
    end
    checks = checks + 1
    if seenHigh == true then
        rb.print("ok signals journal: asmgt high")
    else
        failures = failures + 1
        rb.print("FAIL signals journal: asmgt high: got " .. got .. " (bridge: " .. why .. "), expected " .. wantHigh)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase restore
-- 6. (4) the map as it was before the first case: no priority rules and no special lists of the kind, the game's config of
-- the kind as at the start (the game's default on the debug map), the game's list for the kind empty, the animals gone.
local checks = 0
local failures = 0
local ag = params.ag or false
local wantState = "[ASM] gt-check restore: state restored | priority 0 | protect 0 | cull 0"
local wantConfig = "[ASM] gt-check restore: config total -1, males -1, males young -1, females -1, females young -1, bonded False, pregnant False | before config total -1, males -1, males young -1, females -1, females young -1, bonded False, pregnant False"
local wantGameList = "[ASM] gt-check restore: game list none"
local wantAnimals = "[ASM] gt-check restore: animals 0 | named 0"
local probe = nil
local ok = false
local why = "-"
local got = "no answer"
local seenState = false
local seenConfig = false
local seenGameList = false
local seenAnimals = false
if ag == true then
    probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Genetic trait slaughter check: restore" })
    ok = probe.result.success or false
    why = probe.result.message or "-"
    got = ""
    if ok == true then
        for i, entry in ipairs(probe.result.effects.logs) do
            local message = entry.message or "no message"
            got = got .. "[" .. i .. "] " .. message .. " / "
            if message == wantState then
                seenState = true
            end
            if message == wantConfig then
                seenConfig = true
            end
            if message == wantGameList then
                seenGameList = true
            end
            if message == wantAnimals then
                seenAnimals = true
            end
        end
    end
end
if ag == false then
    rb.print("0 checks, 0 failures")
else
    checks = checks + 1
    if seenState == true then
        rb.print("ok restore state")
    else
        failures = failures + 1
        rb.print("FAIL restore state: got " .. got .. " (bridge: " .. why .. "), expected " .. wantState)
    end
    checks = checks + 1
    if seenConfig == true then
        rb.print("ok restore config")
    else
        failures = failures + 1
        rb.print("FAIL restore config: got " .. got .. " (bridge: " .. why .. "), expected " .. wantConfig)
    end
    checks = checks + 1
    if seenGameList == true then
        rb.print("ok restore game list")
    else
        failures = failures + 1
        rb.print("FAIL restore game list: got " .. got .. " (bridge: " .. why .. "), expected " .. wantGameList)
    end
    checks = checks + 1
    if seenAnimals == true then
        rb.print("ok restore animals")
    else
        failures = failures + 1
        rb.print("FAIL restore animals: got " .. got .. " (bridge: " .. why .. "), expected " .. wantAnimals)
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end
