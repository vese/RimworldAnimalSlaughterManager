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
local layR = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local surface = nil
for si, sv in ipairs(layR.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        surface = sv
    end
end
local targetR = ""
local seenR = 0
local prevR = nil
if surface ~= nil then
    for i, e in ipairs(surface.elements or {}) do
        if (e.label or "") == notLess then
            seenR = seenR + 1
            if e.actionable == true then
                targetR = e.targetId
            elseif prevR ~= nil then
                targetR = prevR.targetId
            end
        end
        prevR = e
    end
end
checks = checks + 1
if seenR == 1 then
    local click = rb.call("rimworld/click_ui_target", { targetId = targetR, timeoutMs = 12000 })
    if click.result.success == true then
        rb.print("ok row: the label button of the rule clicked " .. targetR)
    else
        failures = failures + 1
        rb.print("FAIL row: the click on the label " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL row: the label " .. seenR .. " times in the layout: " .. (layR.result.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase back
local layB = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local surfaceB = nil
for si, sv in ipairs(layB.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        surfaceB = sv
    end
end
local seenSwitched = 0
local targetB = ""
local prevB = nil
if surfaceB ~= nil then
    for i, e in ipairs(surfaceB.elements or {}) do
        if (e.label or "") == under then
            seenSwitched = seenSwitched + 1
            if e.actionable == true then
                targetB = e.targetId
            elseif prevB ~= nil then
                targetB = prevB.targetId
            end
        end
        prevB = e
    end
end
checks = checks + 1
if seenSwitched == 1 then
    local click = rb.call("rimworld/click_ui_target", { targetId = targetB, timeoutMs = 12000 })
    if click.result.success == true then
        rb.print("ok row: a click on the label made it " .. under .. "; the second click on it done")
    else
        failures = failures + 1
        rb.print("FAIL row: the label switched, the second click " .. (click.result.message or "no message"))
    end
else
    failures = failures + 1
    rb.print("FAIL row: after the click the label " .. under .. " " .. seenSwitched .. " times")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase field
local layF = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local surfaceF = nil
for si, sv in ipairs(layF.result.surfaces or {}) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        surfaceF = sv
    end
end
local seenBack = 0
local backRect = nil
if surfaceF ~= nil then
    for i, e in ipairs(surfaceF.elements or {}) do
        if (e.label or "") == notLess then
            seenBack = seenBack + 1
            backRect = e.screenRect
        end
    end
end
-- The threshold field of the rule's row: an element with the text 1 on the label's line, to the right of it - not the
-- "1" of some other window's row. If the bridge gives no field of its own there, the phase fails and stays for the hand.
local fieldOnRow = 0
if backRect ~= nil then
    for i, e in ipairs(surfaceF.elements or {}) do
        local r = e.screenRect
        if r ~= nil and (e.label or "") == "1" and r.x > backRect.x and r.y + r.height > backRect.y and r.y < backRect.y + backRect.height then
            fieldOnRow = fieldOnRow + 1
        end
    end
end
checks = checks + 1
if seenBack == 1 and fieldOnRow == 1 then
    rb.print("ok field: the label is back to " .. notLess .. "; the field of its row holds the text 1")
else
    failures = failures + 1
    rb.print("FAIL field: the label " .. notLess .. " " .. seenBack .. " times, the field of its row with the text 1 " .. fieldOnRow .. " times")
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
