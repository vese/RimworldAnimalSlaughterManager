-- dragon-genome.lua - the dragon genome rule of the priority lists (Specs/kind-settings.md, the add-rule menu entry and
-- the rule "Dragon genome") and the dragon genome condition of the special lists (Specs/special-rules.md, the add-condition
-- menu entry and the condition "Dragon genome") in the live game with Dragon Genetics, Vanilla Genetics Expanded, Vanilla
-- Expanded Framework and Dragons Descent (ASM-0136). Needs the English game language: the labels are looked up by their
-- English text. A manual scenario, outside DEFAULT_SCENARIOS of the runner; the mods come with --extra-mods, in the load
-- order:
--   node Checks/run-game-check.mjs --version 1.6 --scenario dragon-genome.lua --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE,onyxae.dragonsdescent,Hol.DragonGenetics
-- The phases with clicks and rows (2-6) are for 1.6 alone: the bridge of 1.7 draws no frames. Every phase takes the layout
-- anew (timeoutMs = 12000) and a click on a menu button is preceded by its own hover: a FloatMenu lives only while the
-- virtual hover lives. A kind's row in the manager is found by the kind's label and its Configure button is the first one
-- after the label; params.dragonLabel (default dracowolf, the kind label of Dragon Genetics) and params.cowLabel (default Cow) name them - fix the defaults
-- by a trial layout if the table shows other labels. A menu that is only read is closed without a choice (close_window).
-- Phases: start (the map, the four mods, three animals), manager (the Animals tab, the manager), cow-rules (the cow's
-- add-rule menu holds no Dragon genome entry), dragon-rules (the dracowolf's add-rule menu holds it and it adds the rule),
-- dragon-row (the row reads Dragon genome; a click on the label turns it to No dragon genome and back), dragon-conditions
-- (the entry in the add-condition menu of the protection list and of the force-cull list), counters (the rows of the three
-- kinds in the manager's table with the rule on top of the dracowolf's list - the labels are printed for the hand).
-- What stays for the hand: the tip of the notice, the look of the rows on 1.7, the notice of a rule from a save after
-- Dragon Genetics is switched off.
local checks = 0
local failures = 0

-- @phase start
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
local mods = rb.call("rimworld/list_mods", { includeInactive = false })
local vef = false
local vge = false
local dd = false
local dg = false
for i, m in ipairs(mods.result.mods) do
    local id = m.packageId or ""
    local shown = m.packageIdPlayerFacing or ""
    if id == "oskarpotocki.vanillafactionsexpanded.core" or shown == "OskarPotocki.VanillaFactionsExpanded.Core" then
        vef = true
    elseif id == "vanillaexpanded.vgeneticse" or shown == "VanillaExpanded.VGeneticsE" then
        vge = true
    elseif id == "onyxae.dragonsdescent" or shown == "onyxae.dragonsdescent" then
        dd = true
    elseif id == "hol.dragongenetics" or shown == "Hol.DragonGenetics" then
        dg = true
    end
end
checks = checks + 1
if vef == true and vge == true and dd == true and dg == true then
    rb.print("ok mods: Vanilla Expanded Framework, Vanilla Genetics Expanded, Dragons Descent, Dragon Genetics")
else
    failures = failures + 1
    rb.print("FAIL mods: VEF " .. (vef and "true" or "false") .. ", VGE " .. (vge and "true" or "false") .. ", Dragons Descent " .. (dd and "true" or "false") .. ", Dragon Genetics " .. (dg and "true" or "false"))
end
local col = rb.call("rimworld/list_colonists", { currentMapOnly = true })
local spawned = 0
if col.result.count > 0 then
    local first = col.result.colonists[1]
    local cx = first.position.x
    local cz = first.position.z
    local defs = { "GR_Dracowolf", "GR_Aviagon", "Cow" }
    for i, defName in ipairs(defs) do
        local near = rb.call("rimworld/find_random_cell_near", { x = cx + 6, z = cz + i - 1, startingSearchRadius = 1, maxSearchRadius = 4, requireWalkable = true, requireStandable = true })
        local sx = cx + 6
        local sz = cz + i - 1
        if near.result.success or false then
            sx = near.result.cell.x
            sz = near.result.cell.z
        end
        local sp = rb.call("rimworld/spawn_thing", { defName = defName, x = sx, z = sz })
        if sp.result.success or false then
            spawned = spawned + 1
        else
            rb.print("spawn " .. defName .. ": " .. (sp.result.message or (sp.message or "spawn failed")))
        end
    end
end
checks = checks + 1
if spawned == 3 then
    rb.print("ok animals: GR_Dracowolf (the genome secondary), GR_Aviagon (dominant), Cow (no extension) spawned")
else
    failures = failures + 1
    rb.print("FAIL animals: spawned " .. spawned .. ", expected 3")
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { started = started, spawned = spawned }

-- @phase manager
local opened = rb.call("rimworld/open_main_tab", { mainTabId = "Animals" })
local osuccess = opened.result.success or false
checks = checks + 1
if osuccess == true then
    rb.print("ok tab: Animals open")
else
    failures = failures + 1
    rb.print("FAIL tab: open_main_tab " .. (opened.result.message or opened.message or "no message"))
end
local lay = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local target = nil
for si, sv in ipairs(lay.result.surfaces) do
    for i, el in ipairs(sv.elements) do
        if target == nil and (el.label or "") == "Slaughter manager" then
            target = el.targetId
        end
    end
end
checks = checks + 1
if target ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = target, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = target, timeoutMs = 12000 })
    rb.print("ok manager: click " .. (click.result.success and "ok" or "FAIL"))
else
    failures = failures + 1
    rb.print("FAIL manager: no Slaughter manager label")
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { manager = target }

-- @phase cow-rules
local lay0 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local cowLabel = params.cowLabel or "Cow"
local conf = nil
for si, sv in ipairs(lay0.result.surfaces) do
    if conf == nil then
        local afterLabel = false
        for i, el in ipairs(sv.elements) do
            if afterLabel == false and (el.label or "") == cowLabel then
                afterLabel = true
            elseif afterLabel == true and (el.label or "") == "Configure" then
                conf = el.targetId
            end
        end
    end
end
checks = checks + 1
if conf ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = conf, timeoutMs = 12000 })
    rb.print("ok cow configure: click " .. (click.result.success and "ok" or "FAIL"))
else
    failures = failures + 1
    rb.print("FAIL cow configure: no Configure after the label " .. cowLabel)
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { conf = conf }

-- @phase cow-menu
local lay1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addButton = nil
for si, sv in ipairs(lay1.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" and addButton == nil then
        for i, el in ipairs(sv.elements) do
            if addButton == nil and (el.label or "") == "Add rule" then
                addButton = el.targetId
            end
        end
    end
end
checks = checks + 1
if addButton ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addButton, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = addButton, timeoutMs = 12000 })
    local addOptions = rb.call("rimworld/get_context_menu_options", {})
    if addOptions.result.success then
        local dragon = false
        local labels = ""
        for i, opt in ipairs(addOptions.result.options) do
            labels = labels .. (opt.label or "") .. "; "
            if (opt.label or "") == "Dragon genome" then
                dragon = true
            end
        end
        if dragon == false then
            rb.print("ok cow menu: no Dragon genome entry | options " .. addOptions.result.optionCount .. ": " .. labels)
        else
            failures = failures + 1
            rb.print("FAIL cow menu: a Dragon genome entry in the menu of the kind without the genome | " .. labels)
        end
        rb.call("rimworld/close_window", { windowType = "Verse.FloatMenu" })
    else
        failures = failures + 1
        rb.print("FAIL cow menu: no menu: " .. addOptions.result.message)
    end
else
    failures = failures + 1
    rb.print("FAIL cow menu: no Add rule button of the cow's dialog")
end
rb.call("rimworld/close_window", { windowType = "ASM.Dialog_KindSlaughterSettings" })
rb.print(checks .. " checks, " .. failures .. " failures")
return { cowMenu = "done" }

-- @phase dragon-rules
local lay2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local dragonLabel = params.dragonLabel or "dracowolf"
local conf2 = nil
for si, sv in ipairs(lay2.result.surfaces) do
    if conf2 == nil then
        local afterLabel = false
        for i, el in ipairs(sv.elements) do
            if afterLabel == false and (el.label or "") == dragonLabel then
                afterLabel = true
            elseif afterLabel == true and (el.label or "") == "Configure" then
                conf2 = el.targetId
            end
        end
    end
end
checks = checks + 1
if conf2 ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = conf2, timeoutMs = 12000 })
    rb.print("ok dragon configure: click " .. (click.result.success and "ok" or "FAIL"))
else
    failures = failures + 1
    rb.print("FAIL dragon configure: no Configure after the label " .. dragonLabel)
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { conf = conf2 }

-- @phase dragon-menu
local lay3 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addButton2 = nil
for si, sv in ipairs(lay3.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" and addButton2 == nil then
        for i, el in ipairs(sv.elements) do
            if addButton2 == nil and (el.label or "") == "Add rule" then
                addButton2 = el.targetId
            end
        end
    end
end
checks = checks + 1
if addButton2 ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addButton2, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = addButton2, timeoutMs = 12000 })
    local addOptions = rb.call("rimworld/get_context_menu_options", {})
    if addOptions.result.success then
        local dragonIndex = 0
        for i, opt in ipairs(addOptions.result.options) do
            if dragonIndex == 0 and (opt.label or "") == "Dragon genome" then
                dragonIndex = i
            end
        end
        if dragonIndex > 0 then
            rb.call("rimworld/execute_context_menu_option", { optionIndex = dragonIndex })
            rb.print("ok dragon menu: the Dragon genome entry is option " .. dragonIndex .. " of " .. addOptions.result.optionCount .. ", taken")
        else
            failures = failures + 1
            rb.print("FAIL dragon menu: no Dragon genome entry among " .. addOptions.result.optionCount .. " options")
            rb.call("rimworld/close_window", { windowType = "Verse.FloatMenu" })
        end
    else
        failures = failures + 1
        rb.print("FAIL dragon menu: no menu: " .. addOptions.result.message)
    end
else
    failures = failures + 1
    rb.print("FAIL dragon menu: no Add rule button of the dracowolf's dialog")
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { dragonMenu = "done" }

-- @phase dragon-row
local lay4 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local rowLabel = nil
for si, sv in ipairs(lay4.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" and rowLabel == nil then
        for i, el in ipairs(sv.elements) do
            if rowLabel == nil and (el.label or "") == "Dragon genome" then
                rowLabel = el.targetId
            end
        end
    end
end
checks = checks + 1
if rowLabel ~= nil then
    rb.print("ok dragon row: the added rule reads Dragon genome")
else
    failures = failures + 1
    rb.print("FAIL dragon row: no row labeled Dragon genome")
end
if rowLabel ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = rowLabel, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = rowLabel, timeoutMs = 12000 })
    local lay5 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local turned = nil
    for si, sv in ipairs(lay5.result.surfaces) do
        if sv.type == "ASM.Dialog_KindSlaughterSettings" and turned == nil then
            for i, el in ipairs(sv.elements) do
                if turned == nil and (el.label or "") == "No dragon genome" then
                    turned = el.targetId
                end
            end
        end
    end
    checks = checks + 1
    if turned ~= nil then
        rb.print("ok dragon row: a click on the label turns it to No dragon genome")
    else
        failures = failures + 1
        rb.print("FAIL dragon row: the label did not turn to No dragon genome")
    end
    if turned ~= nil then
        rb.call("rimworld/set_hover_target", { targetId = turned, settleMs = 300, durationMs = 60000 })
        rb.call("rimworld/click_ui_target", { targetId = turned, timeoutMs = 12000 })
        local lay6 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
        local back = false
        for si, sv in ipairs(lay6.result.surfaces) do
            if sv.type == "ASM.Dialog_KindSlaughterSettings" then
                for i, el in ipairs(sv.elements) do
                    if (el.label or "") == "Dragon genome" then
                        back = true
                    end
                end
            end
        end
        checks = checks + 1
        if back == true then
            rb.print("ok dragon row: the second click turns it back to Dragon genome")
        else
            failures = failures + 1
            rb.print("FAIL dragon row: the label did not turn back to Dragon genome")
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { dragonRow = rowLabel }

-- @phase dragon-conditions
local lay7 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local tabTarget = nil
for si, sv in ipairs(lay7.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" and tabTarget == nil then
        for i, el in ipairs(sv.elements) do
            if tabTarget == nil and (el.label or "") == "Special rules" and el.actionable == true then
                tabTarget = el.targetId
            end
        end
    end
end
checks = checks + 1
if tabTarget ~= nil then
    local click = rb.call("rimworld/click_ui_target", { targetId = tabTarget, timeoutMs = 12000 })
    rb.print("ok conditions: Special rules open " .. (click.result.success and "ok" or "FAIL"))
else
    failures = failures + 1
    rb.print("FAIL conditions: no Special rules tab")
end
local lay8 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local addProtect = nil
local addCull = nil
for si, sv in ipairs(lay8.result.surfaces) do
    if sv.type == "ASM.Dialog_KindSlaughterSettings" then
        for i, el in ipairs(sv.elements) do
            if (el.label or "") == "Add rule" then
                if addProtect == nil then
                    addProtect = el.targetId
                elseif addCull == nil then
                    addCull = el.targetId
                end
            end
        end
    end
end
checks = checks + 1
if addProtect ~= nil and addCull ~= nil then
    rb.print("ok conditions: two Add rule buttons in the tab - protection and force cull")
else
    failures = failures + 1
    rb.print("FAIL conditions: expected two Add rule buttons in the tab (protection and force cull)")
end
if addProtect ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addProtect, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = addProtect, timeoutMs = 12000 })
    local menu = rb.call("rimworld/get_context_menu_options", {})
    checks = checks + 1
    if menu.result.success then
        local dragon = false
        for i, opt in ipairs(menu.result.options) do
            if (opt.label or "") == "Dragon genome" then
                dragon = true
            end
        end
        if dragon == true then
            rb.print("ok conditions: the Dragon genome entry is in the add-condition menu of the protection (" .. menu.result.optionCount .. " options)")
        else
            failures = failures + 1
            rb.print("FAIL conditions: no Dragon genome entry in the add-condition menu of the protection (" .. menu.result.optionCount .. " options)")
        end
        rb.call("rimworld/close_window", { windowType = "Verse.FloatMenu" })
    else
        failures = failures + 1
        rb.print("FAIL conditions: no menu for the protection's Add rule: " .. menu.result.message)
    end
end
if addCull ~= nil then
    rb.call("rimworld/set_hover_target", { targetId = addCull, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = addCull, timeoutMs = 12000 })
    local menu = rb.call("rimworld/get_context_menu_options", {})
    checks = checks + 1
    if menu.result.success then
        local dragon = false
        for i, opt in ipairs(menu.result.options) do
            if (opt.label or "") == "Dragon genome" then
                dragon = true
            end
        end
        if dragon == true then
            rb.print("ok conditions: the Dragon genome entry is in the add-condition menu of the force cull (" .. menu.result.optionCount .. " options)")
        else
            failures = failures + 1
            rb.print("FAIL conditions: no Dragon genome entry in the add-condition menu of the force cull (" .. menu.result.optionCount .. " options)")
        end
        rb.call("rimworld/close_window", { windowType = "Verse.FloatMenu" })
    else
        failures = failures + 1
        rb.print("FAIL conditions: no menu for the force cull's Add rule: " .. menu.result.message)
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { conditions = "done" }

-- @phase counters
rb.call("rimworld/close_window", { windowType = "ASM.Dialog_KindSlaughterSettings" })
local lay9 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local dragonLabel2 = params.dragonLabel or "dracowolf"
local cowLabel2 = params.cowLabel or "Cow"
for r = 1, 3 do
    local name = dragonLabel2
    if r == 2 then
        name = "aviagon"
    elseif r == 3 then
        name = cowLabel2
    end
    local cells = ""
    local found = false
    for si, sv in ipairs(lay9.result.surfaces) do
        local inside = false
        for i, el in ipairs(sv.elements) do
            local text = el.label or ""
            if inside == false and text == name then
                inside = true
                found = true
            elseif inside == true and text == "Configure" then
                inside = false
            elseif inside == true then
                cells = cells .. text .. "; "
            end
        end
    end
    checks = checks + 1
    if found == true then
        rb.print("ok counters: the row of " .. name .. " is in the table | " .. cells)
    else
        failures = failures + 1
        rb.print("FAIL counters: no row of " .. name .. " in the manager's table")
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
return { counters = "done" }
