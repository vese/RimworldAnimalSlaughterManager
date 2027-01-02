-- disease-mod-path.lua - the diseases of Vanilla Genetics Expanded come to its hybrids, and the mod's answer about
-- them is the answer the windows show (Specs/impossible-items.md, «Спека 2b: подменю болезней»; Specs/kind-settings.md,
-- «Строка правила — болезнь, которой у вида не бывает», «Подменю болезней»; Specs/special-rules.md, «Условие —
-- болезнь, которой у вида не бывает», «Подменю болезней особых списков»; ASM-0162):
--   node Checks/run-game-check.mjs --scenario disease-mod-path.lua --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE
--   (--version 1.6 or 1.7; the core of the mod first in the list — the order of --extra-mods decides the load order)
--   without the extra mods the run checks the answer as without the mod and marks itself FAIL — the probe of the mod
--   needs it loaded.
-- What it checks, phase by phase (every phase ends with its own "N checks, M failures"; the runner sums them):
--   start (1)  the debug game starts playable and is paused at once;
--   probe  (4)  the mod's debug action ("Actions\Log disease paths") writes its lines and the bridge reads them back
--               (HediffApplicabilityDebugActions.cs): the four defs of the mod in the database; the kinds that carry
--               the mod's age component — at least one, and none of the mechanical hybrids among them; the notice of
--               the rule and of the condition («-» none, «!» a notice) at the first hybrid — the four diseases and the
--               human flu alike; the same at a plain animal — every disease of the mod a notice;
--               without the mod: three facts as without the mod — no def in the database, no kind with the component,
--               a plain animal with «?» at the four and no hybrid line —, then "FAIL run: ..." marks the run red.
-- The lines of the probe: "disease paths: defs <n>",
-- "disease paths: kinds <a> | immune <b> | mech <c> | mech with comp <d>",
-- "disease paths: hybrid <defName> comp Y | GR_MuscleNecrosis r- c- | GR_AnimalTuberculosis r- c- | GR_AnimalAbasia r- c- | GR_SargSyndrome r- c- | HumanFlu r! c!",
-- "disease paths: plain <defName> comp N | GR_MuscleNecrosis r- c- | ... | HumanFlu r! c!" —
-- the first hybrid and the first plain animal by defName (the mod's def names are its own).
-- What it does not check: the colors of the live submenu's items and the choice of a gray one — by hand at the review
-- (the probe implant-submenu.lua, --raw, the window open of no scenario).
-- Every answer of the bridge is read only after its success is seen: a call that failed prints "FAIL ...: <the
-- bridge's message>" and the phase ends with its own total instead of the script being cut (an answer without success
-- has no "effects" node — reading it is a bridge error).
-- The bridge runs a subset of Lua only (Checks/README.md, Tools/lua-subset-check.js). A missing field is an error of
-- the bridge unless it stands left of `or` or in a comparison with nil.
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
-- 2. the mod's debug action writes the disease paths; the bridge reads the lines back from the log.
local checks = 0
local failures = 0
local probe = rb.call("rimworld/execute_debug_action", { path = "Actions\\Log disease paths" })
local probeOk = probe.result ~= nil and probe.result.success or false
local bridge = probe.result ~= nil and (probe.result.message or "-") or "no result"
local defs = "no line"
local kinds = "no line"
local hybrid = "no line"
local plain = "no line"
if probeOk == true then
    for _, entry in ipairs(probe.result.effects.logs or {}) do
        local message = entry.message or ""
        if string.find(message, "disease paths: defs ", 1, true) ~= nil then
            defs = message
        end
        if string.find(message, "disease paths: kinds ", 1, true) ~= nil then
            kinds = message
        end
        if string.find(message, "disease paths: hybrid ", 1, true) ~= nil then
            hybrid = message
        end
        if string.find(message, "disease paths: plain ", 1, true) ~= nil then
            plain = message
        end
    end
else
    failures = failures + 1
    rb.print("FAIL probe: the debug action failed (bridge: " .. bridge .. ")")
end

local modTail = "comp Y | GR_MuscleNecrosis r- c- | GR_AnimalTuberculosis r- c- | GR_AnimalAbasia r- c- | GR_SargSyndrome r- c- | HumanFlu r! c!"
local plainTail = "comp N | GR_MuscleNecrosis r! c! | GR_AnimalTuberculosis r! c! | GR_AnimalAbasia r! c! | GR_SargSyndrome r! c! | HumanFlu r! c!"
local withoutModTail = "comp N | GR_MuscleNecrosis r? c? | GR_AnimalTuberculosis r? c? | GR_AnimalAbasia r? c? | GR_SargSyndrome r? c? | HumanFlu r! c!"

if withMod == true then
    checks = checks + 1
    if defs == "disease paths: defs 4" then
        rb.print("ok defs: " .. defs)
    else
        failures = failures + 1
        rb.print("FAIL defs: " .. defs .. ", expected disease paths: defs 4")
    end

    local kindsCount = nil
    local kpos = string.find(kinds, "disease paths: kinds ", 1, true)
    if kpos ~= nil then
        local sep = string.find(kinds, " |", kpos, true)
        if sep ~= nil then
            kindsCount = tonumber(string.sub(kinds, kpos + 21, sep - 1))
        end
    end
    local mechAlone = string.find(kinds, " | mech with comp 0", 1, true) ~= nil
    checks = checks + 1
    if kindsCount ~= nil and kindsCount >= 1 and mechAlone == true then
        rb.print("ok kinds: " .. kinds)
    else
        failures = failures + 1
        rb.print("FAIL kinds: " .. kinds .. ", expected kinds 1 or more, none of the mechanical hybrids with the component")
    end

    checks = checks + 1
    if string.find(hybrid, "disease paths: hybrid ", 1, true) == 1 and string.find(hybrid, modTail, 1, true) ~= nil then
        rb.print("ok hybrid: " .. hybrid)
    else
        failures = failures + 1
        rb.print("FAIL hybrid: " .. hybrid .. ", expected disease paths: hybrid <defName> " .. modTail)
    end

    checks = checks + 1
    if string.find(plain, "disease paths: plain ", 1, true) == 1 and string.find(plain, plainTail, 1, true) ~= nil then
        rb.print("ok plain: " .. plain)
    else
        failures = failures + 1
        rb.print("FAIL plain: " .. plain .. ", expected disease paths: plain <defName> " .. plainTail)
    end
else
    checks = checks + 1
    if defs == "disease paths: defs 0" then
        rb.print("ok defs: " .. defs)
    else
        failures = failures + 1
        rb.print("FAIL defs: " .. defs .. ", expected disease paths: defs 0")
    end

    checks = checks + 1
    if kinds == "disease paths: kinds 0 | immune 0 | mech 0 | mech with comp 0" then
        rb.print("ok kinds: " .. kinds)
    else
        failures = failures + 1
        rb.print("FAIL kinds: " .. kinds .. ", expected disease paths: kinds 0 | immune 0 | mech 0 | mech with comp 0")
    end

    checks = checks + 1
    if hybrid == "no line" and string.find(plain, "disease paths: plain ", 1, true) == 1 and string.find(plain, withoutModTail, 1, true) ~= nil then
        rb.print("ok without mod: " .. plain)
    else
        failures = failures + 1
        rb.print("FAIL without mod: hybrid " .. hybrid .. ", plain " .. plain .. ", expected no hybrid, plain <defName> " .. withoutModTail)
    end

    rb.print("FAIL run: the scenario needs Vanilla Genetics Expanded - run it with --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE (params.extraMods does not name VanillaExpanded.VGeneticsE)")
end
rb.print(checks .. " checks, " .. failures .. " failures")
