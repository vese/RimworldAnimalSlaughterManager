-- age-threshold-slaughter.lua - the age threshold in the window of a kind's settings (ASM-0145): the item "Age threshold" of the
-- add menu of the first priority list, the rule row it adds - its label, the switch of the direction by a click on the label and
-- back, the text of its field; the item in the add-condition menus of the two special lists and the protection row it adds
-- (Specs/kind-settings.md: the rule row of the age threshold and the menu item of the age threshold; Specs/special-rules.md:
-- the condition of the age threshold). ASCII only, comments included: the bridge takes no Cyrillic.
-- Self-contained: the window is opened by navigation - the debug map, the Animals tab, "Slaughter manager", "Configure" of the first
-- kind row, the "Priorities" tab - and every button is looked up by its label in a fresh layout; no parameters are taken.
-- Needs the English game language: the labels are looked up by their English text (Cyrillic literals do not pass the bridge).
-- The bridge stops one script after 60 s and every click waits for a frame: one navigation per phase, the layout taken anew before
-- every click (it goes stale between frames), timeoutMs = 12000 on every click and layout, and a click on a menu button is preceded
-- by its own hover (a FloatMenu lives only while the virtual hover lives). Menu options are numbered from 1. The kind dialog's
-- surface is told by its window type. Where the bridge gives no frame the phase prints FAIL with the bridge's answer.
-- The live layout holds the rule's label on more than one line of the window: the rule's own line is the one with its threshold
-- field (an element with the text 1 to the right of the label on the same line), and the click goes to the actionable element
-- right before the label - the invisible label button of the row.
-- Not checked here, seen by hand: the item for a kind without a sex (another window), typing into the field (3, an emptied field,
-- "99999"), the drawing of the field, the cursor and the tips, the replace-condition menu, the count "Keep" 1 and the lists' counters,
-- the row of the slaughter manager's table.
-- Phases: map, tab, manager, configure, priorities, menu, row, back, field, special, protect, cull.
--   node Checks/run-game-check.mjs --version 1.6|1.7 --scenario age-threshold-slaughter.lua
-- A manual scenario (--scenario), outside DEFAULT_SCENARIOS of the runner. The rows the phases add stay in the window: the hand
-- closes it without saving.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.

local checks = 0
local failures = 0
local item = "Age threshold"
local notLess = "Age 1 years or more"
local under = "Age under 1 years"

-- @phase map
local start = rb.call("rimworld/start_debug_game_ready", { readiness = "playable", pauseIfNeeded = true })
local started = start.result.success or false
local pause = rb.call("rimworld/pause_game", {})
local paused = pause.result.paused or false
checks = checks + 1
if started == true and paused == true then
    rb.print("ok map: started and paused")
else
    failures = failures + 1
    rb.print("FAIL map: started " .. (started and "true" or "false") .. ", paused " .. (paused and "true" or "false"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase tab
local opened = rb.call("rimworld/open_main_tab", { mainTabId = "Animals" })
checks = checks + 1
if opened.result.success == true then
    rb.print("ok tab: Animals open")
else
    failures = failures + 1
    rb.print("FAIL tab: open_main_tab " .. (opened.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase manager
local lay = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local target = nil
for si, sv in ipairs(lay.result.surfaces or {}) do
    for i, el in ipairs(sv.elements or {}) do
        if target == nil and el.label == "Slaughter manager" and el.actionable == true then
            target = el.targetId
        end
    end
end
checks = checks + 1
if target ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = target, timeoutMs = 12000 })
    if click.result.success == true then
        rb.print("ok manager: Slaughter manager clicked " .. target)
    else
        failures = failures + 1
        rb.print("FAIL manager: click " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL manager: no Slaughter manager button in the layout: " .. (lay.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase configure
local lay2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local confTarget = nil
for si, sv in ipairs(lay2.result.surfaces or {}) do
    for i, el in ipairs(sv.elements or {}) do
        if confTarget == nil and el.label == "Configure" and el.actionable == true then
            confTarget = el.targetId
        end
    end
end
checks = checks + 1
if confTarget ~= nil then
    local click2 = rb.call("rimworld/click_ui_target", { targetId = confTarget, timeoutMs = 12000 })
    if click2.result.success == true then
        rb.print("ok configure: the kind of the first row clicked " .. confTarget)
    else
        failures = failures + 1
        rb.print("FAIL configure: click " .. (click2.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL configure: no Configure button in the layout: " .. (lay2.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase priorities
local lay1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local tabTarget = nil
for si, sv in ipairs(lay1.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements or {}) do
            if tabTarget == nil and el.label == "Priorities" and el.actionable == true then
                tabTarget = el.targetId
            end
        end
    end
end
checks = checks + 1
if tabTarget ~= nil then
    local click3 = rb.call("rimworld/click_ui_target", { targetId = tabTarget, timeoutMs = 12000 })
    if click3.result.success == true then
        rb.print("ok priorities: the tab open")
    else
        failures = failures + 1
        rb.print("FAIL priorities: click " .. (click3.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL priorities: no Priorities tab of the kind dialog in the layout: " .. (lay1.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase menu
-- The add button of the priorities tab is labelled "Add condition"; the button is taken by its label in the dialog open now.
local lay0 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addButton = nil
for si, sv in ipairs(lay0.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements or {}) do
            if addButton == nil and (el.label == "Add condition" or el.label == "Add rule") and el.actionable == true then
                addButton = el.targetId
            end
        end
    end
end
checks = checks + 1
if addButton ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addButton, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = addButton, timeoutMs = 12000 })
    local options = rb.call("rimworld/get_context_menu_options", {})
    local found = 0
    local index = -1
    local labels = ""
    for i, o in ipairs(options.result.options or {}) do
        local text = o.label or "?"
        if text == item then
            found = found + 1
            index = i
        end
        labels = labels .. "[" .. i .. "] " .. text .. " "
    end
    if found == 1 then
        local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = index })
        checks = checks + 1
        if done.result.success == true then
            rb.print("ok menu: the item once among " .. (options.result.optionCount or 0) .. " and chosen: " .. labels)
        else
            failures = failures + 1
            rb.print("FAIL menu: the item once among " .. (options.result.optionCount or 0) .. ", the choice failed: " .. labels)
        end
    else
        failures = failures + 1
        rb.print("FAIL menu: the item " .. found .. " times among " .. (options.result.optionCount or 0) .. ": " .. labels .. " | click: " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL menu: no add button (Add condition) of the priorities tab in the kind dialog: " .. (lay0.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase row
-- The rule row of the first list. The live layout holds the label more than once (the row is not the only one of the
-- window with this text), so the row is told the way the field phase tells it: the rule's row is the label's line that
-- holds the threshold field - an element with the text 1 to the right of the label on the same line. The click goes to
-- the actionable element of that line - the invisible label button, the actionable element right before the label.
local layR = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local surface = nil
for si, sv in ipairs(layR.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        surface = sv
    end
end
local seenR = 0
local fRectR = nil
local sRectR = nil
local candF = nil
local candS = nil
local cand = nil
local prevTargetR = nil
if surface ~= nil then
    for i, e in ipairs(surface.elements or {}) do
        if (e.label or "") == notLess then
            seenR = seenR + 1
            if seenR == 1 then
                fRectR = e.screenRect
            end
            if seenR == 2 then
                sRectR = e.screenRect
            end
            cand = nil
            if e.actionable == true then
                cand = e.targetId
            elseif prevTargetR ~= nil then
                cand = prevTargetR
            end
            if cand ~= nil then
                if seenR == 1 and candF == nil then
                    candF = cand
                end
                if seenR == 2 and candS == nil then
                    candS = cand
                end
            end
        end
        if e.actionable == true then
            prevTargetR = e.targetId
        end
    end
end
-- which of the label lines holds the threshold field: an element with the text 1 to the right of the label on its line
local onesFirst = 0
local onesSecond = 0
if surface ~= nil then
    for i, e in ipairs(surface.elements or {}) do
        local r = e.screenRect
        if r ~= nil and (e.label or "") == "1" then
            if fRectR ~= nil and r.x > fRectR.x and r.y + r.height > fRectR.y and r.y < fRectR.y + fRectR.height then
                onesFirst = onesFirst + 1
            end
            if sRectR ~= nil and r.x > sRectR.x and r.y + r.height > sRectR.y and r.y < sRectR.y + sRectR.height then
                onesSecond = onesSecond + 1
            end
        end
    end
end
local sameLineR = false
if fRectR ~= nil and sRectR ~= nil then
    sameLineR = sRectR.y + sRectR.height > fRectR.y and sRectR.y < fRectR.y + fRectR.height
end
local targetR = nil
local howR = ""
checks = checks + 1
if onesFirst > 0 and onesSecond == 0 and candF ~= nil then
    targetR = candF
    howR = "the label line with the field"
elseif onesSecond > 0 and onesFirst == 0 and candS ~= nil then
    targetR = candS
    howR = "the second label line with the field"
elseif seenR == 1 and candF ~= nil then
    targetR = candF
    howR = "the only label line"
elseif seenR > 1 and sameLineR and candF ~= nil then
    targetR = candF
    howR = "the one label line of " .. seenR
elseif seenR > 1 and candF ~= nil then
    targetR = candF
    howR = "the first of " .. seenR .. " label lines, no field in the layout"
end
if targetR ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = targetR, timeoutMs = 12000 })
    if click.result.success == true then
        rb.print("ok row: clicked " .. howR .. " (the label " .. seenR .. " times, the text 1 on its line " .. onesFirst .. ")")
    else
        failures = failures + 1
        rb.print("FAIL row: the click on the label " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL row: the label " .. seenR .. " times, no clickable element of the line (the text 1: first line " .. onesFirst .. ", second " .. onesSecond .. ")")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase back
-- The switched label: after the first click the row's label is "Age under 1 years". Only the rule's own row says it -
-- the other lines of the window kept their labels - so the line is found and clicked the same way: the actionable
-- element right before the label.
local layB = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local surfaceB = nil
for si, sv in ipairs(layB.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        surfaceB = sv
    end
end
local seenSwitched = 0
local candB = nil
local prevTargetB = nil
if surfaceB ~= nil then
    for i, e in ipairs(surfaceB.elements or {}) do
        if (e.label or "") == under then
            seenSwitched = seenSwitched + 1
            if seenSwitched == 1 and candB == nil then
                if e.actionable == true then
                    candB = e.targetId
                elseif prevTargetB ~= nil then
                    candB = prevTargetB
                end
            end
        end
        if e.actionable == true then
            prevTargetB = e.targetId
        end
    end
end
checks = checks + 1
if seenSwitched >= 1 and candB ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = candB, timeoutMs = 12000 })
    if click.result.success == true then
        rb.print("ok row: the label switched to " .. under .. "; the second click on it done")
    else
        failures = failures + 1
        rb.print("FAIL row: the label switched, the second click " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL row: after the click the label " .. under .. " " .. seenSwitched .. " times, no clickable element of its line")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase field
-- After the two clicks the direction is back. The rule's row is told by its threshold field again: of the label lines of
-- the window, exactly one holds the text 1 on the label's line. If the layout names the text in both lines or in none,
-- the phase fails and prints the counts for the hand.
local layF = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local surfaceF = nil
for si, sv in ipairs(layF.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        surfaceF = sv
    end
end
local seenBack = 0
local fRectF = nil
local sRectF = nil
if surfaceF ~= nil then
    for i, e in ipairs(surfaceF.elements or {}) do
        if (e.label or "") == notLess then
            seenBack = seenBack + 1
            if seenBack == 1 then
                fRectF = e.screenRect
            end
            if seenBack == 2 then
                sRectF = e.screenRect
            end
        end
    end
end
local onesTotal = 0
local onesFirst = 0
local onesSecond = 0
if surfaceF ~= nil then
    for i, e in ipairs(surfaceF.elements or {}) do
        local r = e.screenRect
        if r ~= nil and (e.label or "") == "1" then
            onesTotal = onesTotal + 1
            if fRectF ~= nil and r.x > fRectF.x and r.y + r.height > fRectF.y and r.y < fRectF.y + fRectF.height then
                onesFirst = onesFirst + 1
            end
            if sRectF ~= nil and r.x > sRectF.x and r.y + r.height > sRectF.y and r.y < sRectF.y + sRectF.height then
                onesSecond = onesSecond + 1
            end
        end
    end
end
local sameLineF = false
if fRectF ~= nil and sRectF ~= nil then
    sameLineF = sRectF.y + sRectF.height > fRectF.y and sRectF.y < fRectF.y + fRectF.height
end
checks = checks + 1
if seenBack >= 1 and onesFirst > 0 and (onesSecond == 0 or sameLineF) then
    rb.print("ok field: the label is back to " .. notLess .. " (" .. seenBack .. " lines); the field of the rule's line holds the text 1")
else
    failures = failures + 1
    rb.print("FAIL field: the label " .. notLess .. " on " .. seenBack .. " lines, the text 1 " .. onesTotal .. " times on the surface (first line " .. onesFirst .. ", second " .. onesSecond .. ")")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase special
local layS = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local tabS = nil
for si, sv in ipairs(layS.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements or {}) do
            if tabS == nil and el.label == "Special rules" and el.actionable == true then
                tabS = el.targetId
            end
        end
    end
end
checks = checks + 1
if tabS ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = tabS, timeoutMs = 12000 })
    if click.result.success == true then
        rb.print("ok special: the tab open")
    else
        failures = failures + 1
        rb.print("FAIL special: the tab click " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL special: no Special rules tab of the kind dialog: " .. (layS.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase protect
local layP = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addP = nil
for si, sv in ipairs(layP.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements or {}) do
            if addP == nil and (el.label == "Add condition" or el.label == "Add rule") and el.actionable == true then
                addP = el.targetId
            end
        end
    end
end
checks = checks + 1
if addP ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addP, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = addP, timeoutMs = 12000 })
    local options = rb.call("rimworld/get_context_menu_options", {})
    local found = 0
    local index = -1
    for i, o in ipairs(options.result.options or {}) do
        if (o.label or "?") == item then
            found = found + 1
            index = i
        end
    end
    if found == 1 then
        rb.call("rimworld/execute_context_menu_option", { optionIndex = index })
        local layPR = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
        local seen = 0
        for si, sv in ipairs(layPR.result.surfaces or {}) do
            if sv.type == "ASM.Dialog_KindSlaughterSettings" then
                for i, e in ipairs(sv.elements or {}) do
                    if (e.label or "") == notLess then
                        seen = seen + 1
                    end
                end
            end
        end
        if seen >= 1 then
            rb.print("ok protect: the item once in the add menu of the protection list; it adds the rule " .. notLess)
        else
            failures = failures + 1
            rb.print("FAIL protect: the item chosen, no row " .. notLess .. ": " .. (layPR.result.message or "no message"))
        end
    else
        failures = failures + 1
        rb.print("FAIL protect: the item " .. found .. " times in the add menu of the protection list: " .. (options.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL protect: no add button of the protection list in the kind dialog: " .. (layP.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase cull
local layC = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addC = nil
local seenButtons = 0
for si, sv in ipairs(layC.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements or {}) do
            if (el.label == "Add condition" or el.label == "Add rule") and el.actionable == true then
                seenButtons = seenButtons + 1
                if seenButtons == 2 then
                    addC = el.targetId
                end
            end
        end
    end
end
checks = checks + 1
if addC ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addC, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = addC, timeoutMs = 12000 })
    local options = rb.call("rimworld/get_context_menu_options", {})
    local found = 0
    for i, o in ipairs(options.result.options or {}) do
        if (o.label or "?") == item then
            found = found + 1
        end
    end
    if found == 1 then
        rb.print("ok cull: the item once in the add menu of the force-cull list (the menu is left open)")
    else
        failures = failures + 1
        rb.print("FAIL cull: the item " .. found .. " times in the add menu of the force-cull list: " .. (options.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL cull: no second add button (the force-cull list) in the kind dialog: " .. seenButtons .. " buttons: " .. (layC.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")
