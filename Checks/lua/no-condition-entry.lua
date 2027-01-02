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
-- with slow frames), so the scenario is split into phases; every phase takes the layout anew and a click on a menu
-- button is preceded by its own hover (a FloatMenu lives only while the virtual hover lives). The tooltip of the
-- condition label and the value of the count field are not returned by the layout (seen by hand only). Every phase
-- compares what it reads with the expected values and ends with its own summary line, so the runner runs the scenario
-- (it is in the runner's default set DEFAULT_SCENARIOS: a run without --scenario plays it after smoke.lua):
--   node Checks/run-game-check.mjs --version 1.6|1.7 --scenario no-condition-entry.lua
-- Compared with the expected, a mismatch prints FAIL and goes into the phase's summary: the first option of the add
-- menu and of the replace menu is "No condition"; in the added row (25 is the condition button, 26 its label, 27 the
-- replace button, 28 the count field, 29 the age button, 30 the sex button) the label reads "No condition" and the age
-- button "Any", the sex button reads "Any" and its menu holds three options with "Any" first. The literal indexes are
-- guarded by these comparisons and by existence checks: a moved element fails the scenario instead of reading a wrong
-- one. The sexless parameter skips the sex button and its menu (for a kind without a sex); the test mod set has no
-- such kind, so that branch has never run.
-- The force-cull list ("Force slaughter"), drawn below the protection one, gets the same three phases (ASM-0157): addcull
-- clicks the first "Add rule" after the list's caption and takes the first option; cullrow reads the row it added -- 43 is
-- the condition button, 44 its label, 45 the replace button, 46 the age button, 47 the sex button, no count field between
-- the replace and the age buttons (the literals are from a trial layout too); cullreplace opens the replace menu by the
-- button at 45. The first option of both menus is "No condition"; the row reads "No condition", "Any" and "Any".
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
    failures = failures + 1
    rb.print("FAIL tabs: no Special rules tab in " .. round .. " captures")
else
    checks = checks + 1
    local click3 = rb.call("rimworld/click_ui_target", { targetId = tabTarget, timeoutMs = 12000 })
    if click3.result.success then
        rb.print("ok tabs: Special rules open")
    else
        failures = failures + 1
        rb.print("FAIL tabs: click " .. click3.result.message)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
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
    failures = failures + 1
    rb.print("FAIL add: no Add rule button of the dialog")
else
    rb.call("rimworld/set_hover_target", { targetId = addButton, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = addButton, timeoutMs = 12000 })
    local addOptions = rb.call("rimworld/get_context_menu_options", {})
    if addOptions.result.success then
        checks = checks + 1
        local first = addOptions.result.options[1]
        if first ~= nil and first.label == "No condition" then
            rb.print("ok add: click " .. (click.result.success and "ok" or "FAIL") .. " | options " .. addOptions.result.optionCount .. " | first: " .. first.label)
        else
            failures = failures + 1
            rb.print("FAIL add: the first option is " .. (first ~= nil and (first.label or "") or "nil") .. ", expected No condition")
        end
    else
        failures = failures + 1
        rb.print("FAIL add: no menu: " .. addOptions.result.message)
    end
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
end
rb.print(checks .. " checks, " .. failures .. " failures")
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
    failures = failures + 1
    rb.print("FAIL row: no kind settings dialog in the layout")
else
    checks = checks + 1
    if after[25] ~= nil and after[28] ~= nil then
        rb.print("ok row: the row stands at 25-30")
    else
        failures = failures + 1
        rb.print("FAIL row: no condition button at 25 or no count field at 28")
    end
    checks = checks + 1
    if after[26] ~= nil and (after[26].label or "") == "No condition" then
        rb.print("ok row: condition label No condition")
    else
        failures = failures + 1
        rb.print("FAIL row: the label at 26 is " .. (after[26] ~= nil and (after[26].label or "") or "nil") .. ", expected No condition")
    end
    checks = checks + 1
    if after[29] ~= nil and (after[29].label or "") == "Any" then
        rb.print("ok row: age button [" .. (after[29].label or "") .. "]")
    else
        failures = failures + 1
        rb.print("FAIL row: the age button at 29 is " .. (after[29] ~= nil and (after[29].label or "") or "nil") .. ", expected Any")
    end
    local sexless = (params.sexless == true) or (params.sexless == "true")
    if not sexless then
        checks = checks + 1
        if after[30] ~= nil and (after[30].label or "") == "Any" then
            rb.print("ok sex: button [" .. (after[30].label or "") .. "]")
        else
            failures = failures + 1
            rb.print("FAIL sex: the button at 30 is " .. (after[30] ~= nil and (after[30].label or "") or "nil") .. ", expected Any")
        end
        if after[30] ~= nil then
            rb.call("rimworld/set_hover_target", { targetId = after[30].targetId, settleMs = 300, durationMs = 60000 })
            local sex = rb.call("rimworld/click_ui_target", { targetId = after[30].targetId, timeoutMs = 12000 })
            local menu = rb.call("rimworld/get_context_menu_options", {})
            checks = checks + 1
            if menu.result.success then
                checks = checks + 1
                local first = menu.result.options[1]
                if menu.result.optionCount == 3 then
                    rb.print("ok sex: options " .. menu.result.optionCount)
                else
                    failures = failures + 1
                    rb.print("FAIL sex: options " .. menu.result.optionCount .. ", expected 3")
                end
                checks = checks + 1
                if first ~= nil and first.label == "Any" then
                    rb.print("ok sex: first: " .. first.label)
                else
                    failures = failures + 1
                    rb.print("FAIL sex: the first option is " .. (first ~= nil and (first.label or "") or "nil") .. ", expected Any")
                end
            else
                failures = failures + 1
                rb.print("FAIL sex: no menu: " .. menu.result.message)
            end
            rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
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
    failures = failures + 1
    rb.print("FAIL replace: no kind settings dialog in the layout")
else
    checks = checks + 1
    if after2[27] ~= nil then
        rb.call("rimworld/set_hover_target", { targetId = after2[27].targetId, settleMs = 300, durationMs = 60000 })
        local replaceClick = rb.call("rimworld/click_ui_target", { targetId = after2[27].targetId, timeoutMs = 12000 })
        local replaceMenu = rb.call("rimworld/get_context_menu_options", {})
        checks = checks + 1
        if replaceMenu.result.success then
            checks = checks + 1
            local first = replaceMenu.result.options[1]
            if first ~= nil and first.label == "No condition" then
                rb.print("ok replace: click " .. (replaceClick.result.success and "ok" or "FAIL") .. " | options " .. replaceMenu.result.optionCount .. " | first: " .. first.label)
            else
                failures = failures + 1
                rb.print("FAIL replace: the first option is " .. (first ~= nil and (first.label or "") or "nil") .. ", expected No condition")
            end
        else
            failures = failures + 1
            rb.print("FAIL replace: no menu: " .. replaceMenu.result.message)
        end
        rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
    else
        failures = failures + 1
        rb.print("FAIL replace: no replace button at 27")
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { replace = "done" }

-- @phase addcull
-- The force-cull list ("Force slaughter") is drawn below the protection one: its add button is the first "Add rule" of the
-- dialog's layout after the list's caption. The first option of its menu is "No condition" as well, and it adds a row to
-- that list -- the list of the rule without a count.
local lay3 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local cullAddButton = nil
for si, sv in ipairs(lay3.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        local afterCaption = false
        for i, el in ipairs(sv.elements) do
            if el.label == "Force slaughter" then
                afterCaption = true
            elseif afterCaption and cullAddButton == nil and el.label == "Add rule" then
                cullAddButton = el.targetId
            end
        end
    end
end
if cullAddButton == nil then
    failures = failures + 1
    rb.print("FAIL addcull: no Add rule button of the force-cull list")
else
    rb.call("rimworld/set_hover_target", { targetId = cullAddButton, settleMs = 300, durationMs = 60000 })
    local cullClick = rb.call("rimworld/click_ui_target", { targetId = cullAddButton, timeoutMs = 12000 })
    local cullOptions = rb.call("rimworld/get_context_menu_options", {})
    if cullOptions.result.success then
        checks = checks + 1
        local cullFirst = cullOptions.result.options[1]
        if cullFirst ~= nil and cullFirst.label == "No condition" then
            rb.print("ok addcull: click " .. (cullClick.result.success and "ok" or "FAIL") .. " | options " .. cullOptions.result.optionCount .. " | first: " .. cullFirst.label)
        else
            failures = failures + 1
            rb.print("FAIL addcull: the first option is " .. (cullFirst ~= nil and (cullFirst.label or "") or "nil") .. ", expected No condition")
        end
    else
        failures = failures + 1
        rb.print("FAIL addcull: no menu: " .. cullOptions.result.message)
    end
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { addcull = "done" }

-- @phase cullrow
-- The row the force-cull list got: 43 is the condition button, 44 its label, 45 the replace button, 46 the age button, 47
-- the sex button -- the literals are from a trial layout, like 25-30 of the protection row, which is drawn first and
-- does not move them. The row has no count field: the age button stands right after the replace button, and the guard
-- for that is the age button read at 46.
local layout3 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local after3 = nil
for si, sv in ipairs(layout3.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        after3 = sv.elements
    end
end
if after3 == nil then
    failures = failures + 1
    rb.print("FAIL cullrow: no kind settings dialog in the layout")
else
    checks = checks + 1
    if after3[43] ~= nil and after3[46] ~= nil then
        rb.print("ok cullrow: the row stands at 43-47")
    else
        failures = failures + 1
        rb.print("FAIL cullrow: no condition button at 43 or no age button at 46")
    end
    checks = checks + 1
    if after3[44] ~= nil and (after3[44].label or "") == "No condition" then
        rb.print("ok cullrow: condition label No condition")
    else
        failures = failures + 1
        rb.print("FAIL cullrow: the label at 44 is " .. (after3[44] ~= nil and (after3[44].label or "") or "nil") .. ", expected No condition")
    end
    checks = checks + 1
    if after3[46] ~= nil and (after3[46].label or "") == "Any" then
        rb.print("ok cullrow: age button [" .. (after3[46].label or "") .. "]")
    else
        failures = failures + 1
        rb.print("FAIL cullrow: the age button at 46 is " .. (after3[46] ~= nil and (after3[46].label or "") or "nil") .. ", expected Any")
    end
    local sexless3 = (params.sexless == true) or (params.sexless == "true")
    if not sexless3 then
        checks = checks + 1
        if after3[47] ~= nil and (after3[47].label or "") == "Any" then
            rb.print("ok cullrow: sex button [" .. (after3[47].label or "") .. "]")
        else
            failures = failures + 1
            rb.print("FAIL cullrow: the sex button at 47 is " .. (after3[47] ~= nil and (after3[47].label or "") or "nil") .. ", expected Any")
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { cullrow = "done" }

-- @phase cullreplace
-- The replace menu of the force-cull row, by its replace button (45), as the replace phase does for the protection row.
local layout4 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local after4 = nil
for si, sv in ipairs(layout4.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        after4 = sv.elements
    end
end
if after4 == nil then
    failures = failures + 1
    rb.print("FAIL cullreplace: no kind settings dialog in the layout")
else
    checks = checks + 1
    if after4[45] ~= nil then
        rb.call("rimworld/set_hover_target", { targetId = after4[45].targetId, settleMs = 300, durationMs = 60000 })
        local cullReplaceClick = rb.call("rimworld/click_ui_target", { targetId = after4[45].targetId, timeoutMs = 12000 })
        local cullReplaceMenu = rb.call("rimworld/get_context_menu_options", {})
        checks = checks + 1
        if cullReplaceMenu.result.success then
            checks = checks + 1
            local cullReplaceFirst = cullReplaceMenu.result.options[1]
            if cullReplaceFirst ~= nil and cullReplaceFirst.label == "No condition" then
                rb.print("ok cullreplace: click " .. (cullReplaceClick.result.success and "ok" or "FAIL") .. " | options " .. cullReplaceMenu.result.optionCount .. " | first: " .. cullReplaceFirst.label)
            else
                failures = failures + 1
                rb.print("FAIL cullreplace: the first option is " .. (cullReplaceFirst ~= nil and (cullReplaceFirst.label or "") or "nil") .. ", expected No condition")
            end
        else
            failures = failures + 1
            rb.print("FAIL cullreplace: no menu: " .. cullReplaceMenu.result.message)
        end
        rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
    else
        failures = failures + 1
        rb.print("FAIL cullreplace: no replace button at 45")
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { cullreplace = "done" }
