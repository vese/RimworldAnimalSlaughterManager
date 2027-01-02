-- disease-mod-path.lua - the diseases of Vanilla Genetics Expanded come to its hybrids, and the mod's answer about
-- them is the answer the windows show (Specs/impossible-items.md, «Спека 2b: подменю болезней»; Specs/kind-settings.md,
-- «Строка правила — болезнь, которой у вида не бывает», «Подменю болезней»; Specs/special-rules.md, «Условие —
-- болезнь, которой у вида не бывает», «Подменю болезней особых списков»; ASM-0162):
--   node Checks/run-game-check.mjs --scenario disease-mod-path.lua --extra-mods OskarPotacki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE
--   (--version 1.6 or 1.7; the core of the mod first in the list -- the order of --extra-mods decides the load order)
--   without the extra mods the run checks the answer as without the mod and marks itself FAIL -- the probe of the mod
--   needs it loaded.
-- What it checks, phase by phase (every phase ends with its own "N checks, M failures"; the runner sums them):
--   start (1)  the debug game starts playable and is paused at once;
--   probe  (2)  the mod's debug action ("Actions\Log disease paths") answers, and its verdict line is the expected one
--               (HediffApplicabilityDebugActions.cs) -- the count of the mod's defs found and every fact of the check
--               as True or False, computed by the mod: the four defs in the database, a flesh kind with the mod's age
--               component, none of the mechanical hybrids with it, every such kind without a notice at the rule and at
--               the condition for the four (the flu, "Flu" of the game, a control with a notice at both), every flesh
--               animal without the component with a notice for each or the def missing; without the mod: the verdict
--               line as without the mod -- no def, no kind with the component, no hybrid, the four missing at every
--               flesh animal --, then "FAIL run: ..." marks the run red and ends the phases.
-- The contract with the action: the verdict comes as one line of its own and is compared whole with "==":
-- "[ASM] disease paths: verdict defs 4 | kinds True | mech True | hybrid True | plain True" with the mod,
-- "[ASM] disease paths: verdict defs 0 | kinds False | mech True | hybrid False | plain True" without it.
-- The other lines of the action -- "disease paths: kinds <a> | immune <b> | mech <c> | mech with comp <d>",
-- "disease paths: hybrid all <n> | the four refused <x> | the control not refused <y>",
-- "disease paths: plain all <m> | the four not refused <z>" (the counts behind the verdict),
-- "disease paths: hybrid <defName> comp Y | GR_MuscleNecrosis r- c- | ... | Flu r! c!",
-- "disease paths: plain <defName> comp N | GR_MuscleNecrosis r! c! | ... | Flu r! c!" (the mark of the rule and of
-- the condition: "-" no notice, "!" a notice, "?" the def missing; the first hybrid and the first plain animal by
-- defName, the mod's def names are its own) -- go with the line of the verdict check: a def name is not a line to compare.
-- What it does not check: the colors of the live submenu's items and the choice of a gray one -- by hand at the review
-- (the probe implant-submenu.lua, --raw, the window open of no scenario).
-- Every answer of the bridge is read only after its success is seen: a call that failed prints "FAIL ...: <the
-- bridge's message>" and the phase ends with its own total instead of the script being cut (an answer without success
-- has no "effects" node -- reading it is a bridge error).
-- The bridge runs a subset of Lua only (Checks/README.md, Tools/lua-subset-check.js): no call of a function in an
-- expression (no string.find, string.sub, tonumber), rb.call the right-hand side of an assignment alone, ipairs the
-- iterator of a for alone, strings compared whole. A missing field is an error of the bridge unless it stands left of
-- `or` or in a comparison with nil.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.
local withMod = false
for _, id in ipairs(params.extraMods or {}) do
    if id == "VanillaExpanded.VGeneticsE" then
        withMod = true
    end
end

-- @phase start
-- 1. the debug game starts (28 to 59 s on this machine): the phase holds the start and the pause only.
local checks = 0
local failures = 0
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
    rb.print("ok start: debug game playable, paused")
else
    failures = failures + 1
    rb.print("FAIL start: playable " .. (playable and "yes" or "no") .. ", paused " .. (paused and "yes" or "no") .. why)
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase probe
-- 2. the mod's debug action writes the disease paths; the bridge reads the lines back from the log: the verdict line
--    is compared whole, the other lines go with the report of the check.
local checks = 0
local failures = 0
local wantVerdict = "[ASM] disease paths: verdict defs 4 | kinds True | mech True | hybrid True | plain True"
local wantNoMod = "[ASM] disease paths: verdict defs 0 | kinds False | mech True | hybrid False | plain True"
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Log disease paths" })
local probeOk = false
local why = "-"
if probe.result ~= nil then
    probeOk = probe.result.success or false
    why = probe.result.message or "-"
end
local verdict = "no line"
local details = ""
if probeOk == true then
    for _, entry in ipairs(probe.result.effects.logs) do
        local message = entry.message or "no message"
        if message == wantVerdict or message == wantNoMod then
            verdict = message
        else
            details = details .. "[" .. message .. "] "
        end
    end
end
checks = checks + 1
if probeOk == true then
    rb.print("ok probe: the debug action answered, " .. details)
else
    failures = failures + 1
    rb.print("FAIL probe: the debug action failed (bridge: " .. why .. ")")
end
if withMod == true then
    checks = checks + 1
    if probeOk == true and verdict == wantVerdict then
        rb.print("ok verdict: " .. verdict)
    else
        failures = failures + 1
        rb.print("FAIL verdict: " .. verdict .. " (bridge: " .. why .. "), expected " .. wantVerdict)
    end
else
    checks = checks + 1
    if probeOk == true and verdict == wantNoMod then
        rb.print("ok without the mod: " .. verdict)
    else
        failures = failures + 1
        rb.print("FAIL without the mod: " .. verdict .. " (bridge: " .. why .. "), expected " .. wantNoMod)
    end
    checks = checks + 1
    failures = failures + 1
    rb.print("FAIL run: the scenario needs Vanilla Genetics Expanded - run it with --extra-mods OskarPotacki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE (params.extraMods does not name VanillaExpanded.VGeneticsE)")
end
rb.print(checks .. " checks, " .. failures .. " failures")
