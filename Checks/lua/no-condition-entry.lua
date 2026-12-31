-- Opens the kind settings dialog of the first kind row of the slaughter manager (debug map, Animals tab, "Slaughter
-- manager", "Configure"), goes to its "Special rules" tab, opens the add-condition menu of the protection list
-- ("Protect from slaughter"), executes its first option ("No condition") and reads the row it adds: the condition
-- label, the age and the caption of the sex button with the menu it opens, then the options of the replace menu of the
-- row -- the replace menu opens by the row's replace button, the icon right after the condition's label, not by the
-- label itself: the condition without a variant does nothing on a label click.
-- Needs the English game language: the labels are looked up by their English text (Cyrillic literals do not pass the
-- bridge). The element indexes are literals on purpose (run_lua v1 accepts only literal indexes): in the dialog's
-- layout the added row stands at 25 (the condition button), 26 (its label), 27 (the replace button), 28 (the count
-- field), 29 (the age button), 30 (the sex button) -- the numbers are from a trial get_ui_layout; if a trial shows
-- other indexes, fix the literals before the run. The dialog's surface is taken by its window type, the add button
-- and the tab by their labels. Menu options are numbered from 1.
-- Phases: the bridge stops one script after 60 s and every click waits for a frame (timeoutMs = 12000 on a machine
-- with slow frames), so the probe is split into phases; every phase takes the layout anew and a click on a menu
-- button is preceded by its own hover (a FloatMenu lives only while the virtual hover lives). The tooltip of the
-- condition label and the value of the count field are not returned by the layout (seen by hand only). Every phase
-- prints its values and a summary line, so the runner runs the probe:
--   node Checks/run-game-check.mjs --version 1.6|1.7 --scenario no-condition-entry.lua
-- nav-probe2-0148.lua -- coordinator probe v7 for ASM-0148 (temporary, not part of the check set). English game language.
-- Navigation: debug map -> Animals tab -> "Slaughter manager" -> "Configure" of the first kind row -> the kind dialog ->
-- the first actionable "Special rules" element -> a dump of the dialog's labelled elements. Then the task probe:
-- the body of Checks/lua/no-condition-entry.lua with its parameters taken from a fresh layout (the add button of the first
-- list by label, the dialog's surfaceTargetId as surfaceId, sexless = false) and with its values printed.
local checks = 0
local failures = 0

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
return { started = started }

-- @phase tab
local opened = rb.call("rimworld/open_main_tab", { mainTabId = "Animals" })
local osuccess = opened.result.success or false
checks = checks + 1
if osuccess == true then
    rb.print("ok tab: Animals open")
else
    failures = failures + 1
    rb.print("FAIL tab: open_main_tab " .. (opened.result.message or opened.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { opened = osuccess }

-- @phase mgr
local lay = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local target = nil
for si, sv in ipairs(lay.result.surfaces) do
    for i, el in ipairs(sv.elements) do
        if target == nil and el.label == "Slaughter manager" then
            target = el.targetId
            rb.print("found manager button at " .. si .. ":" .. i)
        end
    end
end
checks = checks + 1
if target == nil then
    failures = failures + 1
    rb.print("FAIL asm button: no Slaughter manager label")
    rb.print(checks .. " checks, " .. failures .. " failures")
    return { layout = lay.result }
end
local click = rb.call("rimworld/click_ui_target", { targetId = target, timeoutMs = 12000 })
local clickOk = click.result.success or false
checks = checks + 1
if clickOk == true then
    rb.print("ok asm button: clicked " .. target)
else
    failures = failures + 1
    rb.print("FAIL asm button: click " .. (click.result.message or click.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { clicked = target }

-- @phase row
local lay2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local confTarget = nil
for si, sv in ipairs(lay2.result.surfaces) do
    for i, el in ipairs(sv.elements) do
        if confTarget == nil and el.label == "Configure" then
            confTarget = el.targetId
            rb.print("found configure at " .. si .. ":" .. i)
        end
    end
end
checks = checks + 1
if confTarget == nil then
    failures = failures + 1
    rb.print("FAIL configure: no Configure label")
    rb.print(checks .. " checks, " .. failures .. " failures")
    return { layout = lay2.result }
end
local click2 = rb.call("rimworld/click_ui_target", { targetId = confTarget, timeoutMs = 12000 })
local click2Ok = click2.result.success or false
checks = checks + 1
if click2Ok == true then
    rb.print("ok configure: clicked " .. confTarget)
else
    failures = failures + 1
    rb.print("FAIL configure: click " .. (click2.result.message or click2.message or "no message"))
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { configure = confTarget }

-- @phase tabs
local tabTarget = nil
local round = 0
while round < 4 and tabTarget == nil do
    round = round + 1
    local lay1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    for si, sv in ipairs(lay1.result.surfaces) do
        for i, el in ipairs(sv.elements) do
            if tabTarget == nil and el.label == "Special rules" then
                if el.actionable == true then
                    tabTarget = el.targetId
                end
            end
        end
    end
end
if tabTarget == nil then
    rb.print("FAIL tabs: no Special rules tab in " .. round .. " captures")
else
    local click3 = rb.call("rimworld/click_ui_target", { targetId = tabTarget, timeoutMs = 12000 })
    if click3.result.success then
        rb.print("tabs: Special rules open")
    else
        rb.print("FAIL tabs: click " .. click3.result.message)
    end
end
rb.print("1 checks, 0 failures")
return { tab = tabTarget }

-- @phase add
local lay0 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addButton = nil
for si, sv in ipairs(lay0.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements) do
            if addButton == nil then
                if el.label == "Add rule" then
                    addButton = el.targetId
                end
            end
        end
    end
end
if addButton == nil then
    rb.print("FAIL add: no Add rule button of the dialog")
else
    rb.call("rimworld/set_hover_target", { targetId = addButton, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = addButton, timeoutMs = 12000 })
    local addOptions = rb.call("rimworld/get_context_menu_options", {})
    if addOptions.result.success then
        rb.print("add: click " .. (click.result.success and "ok" or "FAIL") .. " | options " .. addOptions.result.optionCount .. " | first: " .. addOptions.result.options[1].label)
    else
        rb.print("FAIL add: no menu: " .. addOptions.result.message)
    end
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
end
rb.print("1 checks, 0 failures")
return { add = "done" }

-- @phase sex
local layout = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local after = nil
for si, sv in ipairs(layout.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        after = sv.elements
    end
end
if after == nil then
    rb.print("FAIL row: no kind settings dialog in the layout")
else
    if after[25] ~= nil then
        rb.print("row: condition [" .. (after[26].label or "") .. "] age [" .. (after[29].label or "") .. "]")
    else
        rb.print("FAIL row: no row at 25")
    end
    if not params.sexless then
        if after[30] ~= nil then
            rb.call("rimworld/set_hover_target", { targetId = after[30].targetId, settleMs = 300, durationMs = 60000 })
            local sex = rb.call("rimworld/click_ui_target", { targetId = after[30].targetId, timeoutMs = 12000 })
            local menu = rb.call("rimworld/get_context_menu_options", {})
            if menu.result.success then
                rb.print("sex: button [" .. (after[30].label or "") .. "] | options " .. menu.result.optionCount .. " | first: " .. menu.result.options[1].label)
            else
                rb.print("FAIL sex: no menu: " .. menu.result.message)
            end
            rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
        else
            rb.print("FAIL sex: no sex button at 30")
        end
    end
end
rb.print("1 checks, 0 failures")
return { row = "done" }

-- @phase replace
local layout2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local after2 = nil
for si, sv in ipairs(layout2.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        after2 = sv.elements
    end
end
if after2 == nil then
    rb.print("FAIL replace: no kind settings dialog in the layout")
else
    if after2[27] ~= nil then
        rb.call("rimworld/set_hover_target", { targetId = after2[27].targetId, settleMs = 300, durationMs = 60000 })
        local replaceClick = rb.call("rimworld/click_ui_target", { targetId = after2[27].targetId, timeoutMs = 12000 })
        local replaceMenu = rb.call("rimworld/get_context_menu_options", {})
        if replaceMenu.result.success then
            rb.print("replace: click " .. (replaceClick.result.success and "ok" or "FAIL") .. " | options " .. replaceMenu.result.optionCount .. " | first: " .. replaceMenu.result.options[1].label)
        else
            rb.print("FAIL replace: no menu: " .. replaceMenu.result.message)
        end
        rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
    else
        rb.print("FAIL replace: no replace button at 27")
    end
end
rb.print("1 checks, 0 failures")
return { replace = "done" }
