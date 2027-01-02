-- slaughter-grouping.lua - live probe of slaughter manager grouping modes (Specs/slaughter-manager-window.md,
-- spec 10; ASM-0144): switcher row at top left, dropdown menu order, By type, By resource, By mod, immediate
-- persistence to the mod settings file, persistence across window reopen, and reset via "Reset mod settings".
-- Manual scenario (outside DEFAULT_SCENARIOS), run with Dragons Descent:
--   node Checks/run-game-check.mjs --version 1.6|1.7 --scenario slaughter-grouping.lua --extra-mods onyxae.dragonsdescent
-- Needs the English game language (ASCII literals only; Cyrillic literals do not pass the bridge).
-- Steps that depend on rendered UI frames or scrolled-visible rows print SKIP when unavailable and do not fail.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures` per phase.
local checks = 0
local failures = 0
local mod = "vesilya.animalslaughtermanager"
local MGR_WIN = "ASM.Dialog_SlaughterManager"
local SET_WIN = "RimWorld.Dialog_ModSettings"
local FIELD = "slaughterGroupingMode"

-- @phase start
local start = rb.call("rimworld/start_debug_game_ready", { readiness = "playable", pauseIfNeeded = true })
local started = false
local playable = false
if start.result ~= nil then
    started = start.result.success or false
    if started == true and start.result.state ~= nil then
        playable = start.result.state.playable or false
    end
end
local pause = rb.call("rimworld/pause_game", {})
local paused = false
if pause.result ~= nil then
    paused = pause.result.paused or false
end
if paused == false then
    pause = rb.call("rimworld/pause_game", {})
    if pause.result ~= nil then
        paused = pause.result.paused or false
    end
end
checks = checks + 1
if playable == true and paused == true then
    rb.print("ok map: debug game playable, paused")
else
    failures = failures + 1
    rb.print("FAIL map: playable " .. (playable and "true" or "false") .. ", paused " .. (paused and "true" or "false"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase map
rb.call("rimworld/set_debug_setting", { path = "Settings\\Enable Storyteller", enabled = false })
local origMode = "None"
local stg = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
if stg.result ~= nil and stg.result.success == true and stg.result.root ~= nil then
    for _, f in ipairs(stg.result.root.children or {}) do
        if f.name == FIELD and f.value ~= nil then
            origMode = f.value
        end
    end
end
local col = rb.call("rimworld/list_colonists", { currentMapOnly = true })
local colCount = 0
if col.result ~= nil then
    colCount = col.result.count or 0
end
if colCount > 0 then
    local first = col.result.colonists[1]
    local cx = first.position.x
    local cz = first.position.z
    local kinds = { "Cow", "Chicken", "Dog", "Rat" }
    local spawned = 0
    for i, defName in ipairs(kinds) do
        local near = rb.call("rimworld/find_random_cell_near", { x = cx + 4 + i, z = cz, startingSearchRadius = 1, maxSearchRadius = 5, requireWalkable = true, requireStandable = true })
        local sx = cx + 4 + i
        local sz = cz
        if near.result ~= nil and (near.result.success or false) and near.result.cell ~= nil then
            sx = near.result.cell.x
            sz = near.result.cell.z
        end
        local sp = rb.call("rimworld/spawn_thing", { defName = defName, x = sx, z = sz })
        if sp.result ~= nil and (sp.result.success or false) then
            spawned = spawned + 1
        end
    end
    checks = checks + 1
    if spawned == 4 then
        rb.print("ok map: spawned Cow, Chicken, Dog, Rat near colonist")
    else
        failures = failures + 1
        rb.print("FAIL map: spawned " .. spawned .. " of 4 animals")
    end
else
    failures = failures + 1
    rb.print("FAIL map: no colonists on debug map")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase open
local tab = rb.call("rimworld/open_main_tab", { mainTabId = "Animals" })
local tabOk = false
if tab.result ~= nil then
    tabOk = tab.result.success or false
end
if tabOk == false then
    rb.print("SKIP open: open_main_tab Animals failed")
    rb.print(checks .. " checks, " .. failures .. " failures")
else
    local layTab = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local mgrBtn = nil
    if layTab.result ~= nil and layTab.result.surfaces ~= nil then
        for _, sv in ipairs(layTab.result.surfaces) do
            for _, el in ipairs(sv.elements or {}) do
                if mgrBtn == nil and el.label == "Slaughter manager" then
                    mgrBtn = el.targetId
                end
            end
        end
    end
    if mgrBtn == nil then
        rb.print("SKIP open: Slaughter manager button not found in UI layout")
        rb.print(checks .. " checks, " .. failures .. " failures")
    else
        local clk = rb.call("rimworld/click_ui_target", { targetId = mgrBtn, timeoutMs = 12000 })
        local clkOk = false
        if clk.result ~= nil then
            clkOk = clk.result.success or false
        end
        if clkOk == false then
            rb.print("SKIP open: click Slaughter manager failed")
            rb.print(checks .. " checks, " .. failures .. " failures")
        else
            local layMgr = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
            local mgrFound = false
            local ddTarget = nil
            local ddLabel = nil
            if layMgr.result ~= nil and layMgr.result.surfaces ~= nil then
                for _, sv in ipairs(layMgr.result.surfaces) do
                    if sv.type == MGR_WIN then
                        mgrFound = true
                        for _, el in ipairs(sv.elements or {}) do
                            if ddTarget == nil and el.label == "No groups" then
                                ddTarget = el.targetId
                                ddLabel = el.label
                            end
                        end
                    end
                end
            end
            if mgrFound == false then
                rb.print("SKIP open: ASM.Dialog_SlaughterManager surface not present in layout")
            elseif ddTarget == nil then
                checks = checks + 1
                failures = failures + 1
                rb.print("FAIL open: manager window opened but No groups switcher button not found")
            else
                checks = checks + 1
                rb.print("ok open: manager window opened, switcher shows " .. ddLabel)
            end
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase by-type
local lay1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local dd1 = nil
if lay1.result ~= nil and lay1.result.surfaces ~= nil then
    for _, sv in ipairs(lay1.result.surfaces) do
        if sv.type == MGR_WIN then
            for _, el in ipairs(sv.elements or {}) do
                if dd1 == nil and el.label == "No groups" then
                    dd1 = el.targetId
                end
            end
        end
    end
end
if dd1 == nil then
    rb.print("SKIP by-type: No groups switcher button not found")
    rb.print(checks .. " checks, " .. failures .. " failures")
else
    rb.call("rimworld/set_hover_target", { targetId = dd1, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = dd1, timeoutMs = 12000 })
    local menu = rb.call("rimworld/get_context_menu_options", {})
    local menuOk = false
    if menu.result ~= nil then
        menuOk = menu.result.success or false
    end
    if menuOk == false then
        rb.print("SKIP by-type: context menu did not open")
        rb.print(checks .. " checks, " .. failures .. " failures")
    else
        local o1 = ""
        local o2 = ""
        local o3 = ""
        local o4 = ""
        local opts = menu.result.options or {}
        local oCount = menu.result.optionCount or 0
        if opts[1] ~= nil then o1 = opts[1].label or "" end
        if opts[2] ~= nil then o2 = opts[2].label or "" end
        if opts[3] ~= nil then o3 = opts[3].label or "" end
        if opts[4] ~= nil then o4 = opts[4].label or "" end
        checks = checks + 1
        if oCount == 4 and o1 == "No groups" and o2 == "By mod" and o3 == "By type" and o4 == "By resource" then
            rb.print("ok menu: 4 options in order: " .. o1 .. " | " .. o2 .. " | " .. o3 .. " | " .. o4)
        else
            failures = failures + 1
            rb.print("FAIL menu: count " .. oCount .. ", options " .. o1 .. " | " .. o2 .. " | " .. o3 .. " | " .. o4)
        end
        rb.call("rimworld/execute_context_menu_option", { optionIndex = 3 })
        local lay2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
        local btnAfter = nil
        local headers = ""
        local lastRank = 0
        local orderBad = ""
        local curGroup = ""
        local seenLines = ""
        if lay2.result ~= nil and lay2.result.surfaces ~= nil then
            for _, sv in ipairs(lay2.result.surfaces) do
                if sv.type == MGR_WIN then
                    for _, el in ipairs(sv.elements or {}) do
                        local lbl = el.label or ""
                        if btnAfter == nil and (lbl == "No groups" or lbl == "By mod" or lbl == "By type" or lbl == "By resource") then
                            btnAfter = lbl
                        end
                        local matchedRank = 0
                        local matchedName = ""
                        local n = 1
                        while n <= 80 do
                            local suf = " (" .. n .. ")"
                            if matchedRank == 0 and lbl == "Dragons" .. suf then matchedRank = 1; matchedName = "Dragons" end
                            if matchedRank == 0 and lbl == "Insects" .. suf then matchedRank = 2; matchedName = "Insects" end
                            if matchedRank == 0 and lbl == "Birds" .. suf then matchedRank = 3; matchedName = "Birds" end
                            if matchedRank == 0 and lbl == "Gatherable resources" .. suf then matchedRank = 4; matchedName = "Gatherable resources" end
                            if matchedRank == 0 and lbl == "Trainable" .. suf then matchedRank = 5; matchedName = "Trainable" end
                            if matchedRank == 0 and lbl == "Other" .. suf then matchedRank = 6; matchedName = "Other" end
                            n = n + 1
                        end
                        if matchedRank > 0 then
                            curGroup = matchedName
                            if headers == "" then headers = lbl else headers = headers .. " | " .. lbl end
                            if matchedRank < lastRank and orderBad == "" then
                                orderBad = lbl
                            end
                            lastRank = matchedRank
                        elseif curGroup ~= "" and (lbl == "Dragon" or lbl == "Drake" or lbl == "Megascarab" or lbl == "Chicken" or lbl == "Cow" or lbl == "Dog" or lbl == "Rat" or lbl == "Locust") then
                            if seenLines == "" then seenLines = lbl .. "@" .. curGroup else seenLines = seenLines .. ", " .. lbl .. "@" .. curGroup end
                        end
                    end
                end
            end
        end
        checks = checks + 1
        if btnAfter == "By type" then
            rb.print("ok by-type switcher: button shows By type")
        else
            failures = failures + 1
            rb.print("FAIL by-type switcher: button shows " .. (btnAfter or "nil") .. ", expected By type")
        end
        checks = checks + 1
        if headers ~= "" and orderBad == "" then
            rb.print("ok by-type headers: " .. headers .. " | visible sample: " .. (seenLines ~= "" and seenLines or "none"))
        else
            failures = failures + 1
            rb.print("FAIL by-type headers: " .. (headers ~= "" and headers or "none") .. ", out of order: " .. (orderBad ~= "" and orderBad or "none"))
        end
        local ms1 = rb.call("rimworld/get_mod_settings", { modId = mod, maxDepth = 2 })
        local memVal = nil
        if ms1.result ~= nil and ms1.result.success == true and ms1.result.root ~= nil then
            for _, f in ipairs(ms1.result.root.children or {}) do
                if f.name == FIELD then memVal = f.value end
            end
        end
        local ms2 = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
        local fileVal = nil
        if ms2.result ~= nil and ms2.result.success == true and ms2.result.root ~= nil then
            for _, f in ipairs(ms2.result.root.children or {}) do
                if f.name == FIELD then fileVal = f.value end
            end
        end
        checks = checks + 1
        if memVal == "ByType" and fileVal == "ByType" then
            rb.print("ok by-type persist: memory ByType and file ByType after reload")
        else
            failures = failures + 1
            rb.print("FAIL by-type persist: memory " .. (memVal or "nil") .. ", file " .. (fileVal or "nil"))
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase reopen
rb.call("rimworld/close_window", { windowType = MGR_WIN })
local layTab2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local mgrBtn2 = nil
if layTab2.result ~= nil and layTab2.result.surfaces ~= nil then
    for _, sv in ipairs(layTab2.result.surfaces) do
        for _, el in ipairs(sv.elements or {}) do
            if mgrBtn2 == nil and el.label == "Slaughter manager" then
                mgrBtn2 = el.targetId
            end
        end
    end
end
if mgrBtn2 == nil then
    rb.print("SKIP reopen: Slaughter manager button not found")
    rb.print(checks .. " checks, " .. failures .. " failures")
else
    rb.call("rimworld/click_ui_target", { targetId = mgrBtn2, timeoutMs = 12000 })
    local layRe = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local btnRe = nil
    if layRe.result ~= nil and layRe.result.surfaces ~= nil then
        for _, sv in ipairs(layRe.result.surfaces) do
            if sv.type == MGR_WIN then
                for _, el in ipairs(sv.elements or {}) do
                    if btnRe == nil and (el.label == "No groups" or el.label == "By mod" or el.label == "By type" or el.label == "By resource") then
                        btnRe = el.label
                    end
                end
            end
        end
    end
    if btnRe == nil then
        rb.print("SKIP reopen: switcher not found in reopened window")
    else
        checks = checks + 1
        if btnRe == "By type" then
            rb.print("ok reopen: reopened window kept By type")
        else
            failures = failures + 1
            rb.print("FAIL reopen: reopened window shows " .. btnRe .. ", expected By type")
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase by-resource
local layR1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local ddR = nil
if layR1.result ~= nil and layR1.result.surfaces ~= nil then
    for _, sv in ipairs(layR1.result.surfaces) do
        if sv.type == MGR_WIN then
            for _, el in ipairs(sv.elements or {}) do
                if ddR == nil and el.label == "By type" then
                    ddR = el.targetId
                end
            end
        end
    end
end
if ddR == nil then
    rb.print("SKIP by-resource: By type switcher button not found")
    rb.print(checks .. " checks, " .. failures .. " failures")
else
    rb.call("rimworld/set_hover_target", { targetId = ddR, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = ddR, timeoutMs = 12000 })
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 4 })
    local layR2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local btnR = nil
    local headersR = ""
    local lastRankR = 0
    local orderBadR = ""
    local curR = ""
    local seenR = ""
    if layR2.result ~= nil and layR2.result.surfaces ~= nil then
        for _, sv in ipairs(layR2.result.surfaces) do
            if sv.type == MGR_WIN then
                for _, el in ipairs(sv.elements or {}) do
                    local lbl = el.label or ""
                    if btnR == nil and (lbl == "No groups" or lbl == "By mod" or lbl == "By type" or lbl == "By resource") then
                        btnR = lbl
                    end
                    local mr = 0
                    local mn = ""
                    local n = 1
                    while n <= 80 do
                        local suf = " (" .. n .. ")"
                        if mr == 0 and lbl == "Milk" .. suf then mr = 1; mn = "Milk" end
                        if mr == 0 and lbl == "Wool" .. suf then mr = 2; mn = "Wool" end
                        if mr == 0 and lbl == "Eggs" .. suf then mr = 3; mn = "Eggs" end
                        if mr == 0 and lbl == "Other body resources" .. suf then mr = 4; mn = "Other body resources" end
                        if mr == 0 and lbl == "Other" .. suf then mr = 5; mn = "Other" end
                        n = n + 1
                    end
                    if mr > 0 then
                        curR = mn
                        if headersR == "" then headersR = lbl else headersR = headersR .. " | " .. lbl end
                        if mr < lastRankR and orderBadR == "" then orderBadR = lbl end
                        lastRankR = mr
                    elseif curR ~= "" and (lbl == "Cow" or lbl == "Muffalo" or lbl == "Sheep" or lbl == "Chicken" or lbl == "Cobra" or lbl == "Dragon" or lbl == "Drake" or lbl == "Dog" or lbl == "Rat") then
                        if seenR == "" then seenR = lbl .. "@" .. curR else seenR = seenR .. ", " .. lbl .. "@" .. curR end
                    end
                end
            end
        end
    end
    checks = checks + 1
    if btnR == "By resource" then
        rb.print("ok by-resource switcher: button shows By resource")
    else
        failures = failures + 1
        rb.print("FAIL by-resource switcher: button shows " .. (btnR or "nil"))
    end
    checks = checks + 1
    if headersR ~= "" and orderBadR == "" then
        rb.print("ok by-resource headers: " .. headersR .. " | visible sample: " .. (seenR ~= "" and seenR or "none"))
    else
        failures = failures + 1
        rb.print("FAIL by-resource headers: " .. (headersR ~= "" and headersR or "none") .. ", out of order: " .. (orderBadR ~= "" and orderBadR or "none"))
    end
    local msR = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local fileR = nil
    if msR.result ~= nil and msR.result.success == true and msR.result.root ~= nil then
        for _, f in ipairs(msR.result.root.children or {}) do
            if f.name == FIELD then fileR = f.value end
        end
    end
    checks = checks + 1
    if fileR == "ByResource" then
        rb.print("ok by-resource persist: ByResource written to file")
    else
        failures = failures + 1
        rb.print("FAIL by-resource persist: file " .. (fileR or "nil"))
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase by-mod
local layM1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local ddM = nil
if layM1.result ~= nil and layM1.result.surfaces ~= nil then
    for _, sv in ipairs(layM1.result.surfaces) do
        if sv.type == MGR_WIN then
            for _, el in ipairs(sv.elements or {}) do
                if ddM == nil and el.label == "By resource" then
                    ddM = el.targetId
                end
            end
        end
    end
end
if ddM == nil then
    rb.print("SKIP by-mod: By resource switcher button not found")
    rb.print(checks .. " checks, " .. failures .. " failures")
else
    rb.call("rimworld/set_hover_target", { targetId = ddM, settleMs = 300, durationMs = 60000 })
    rb.call("rimworld/click_ui_target", { targetId = ddM, timeoutMs = 12000 })
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 2 })
    local layM2 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local btnM = nil
    local headersM = ""
    local lastRankM = 0
    local orderBadM = ""
    if layM2.result ~= nil and layM2.result.surfaces ~= nil then
        for _, sv in ipairs(layM2.result.surfaces) do
            if sv.type == MGR_WIN then
                for _, el in ipairs(sv.elements or {}) do
                    local lbl = el.label or ""
                    if btnM == nil and (lbl == "No groups" or lbl == "By mod" or lbl == "By type" or lbl == "By resource") then
                        btnM = lbl
                    end
                    local mr = 0
                    local n = 1
                    while n <= 120 do
                        local suf = " (" .. n .. ")"
                        if mr == 0 and lbl == "Core" .. suf then mr = 1 end
                        if mr == 0 and (lbl == "Odyssey" .. suf or lbl == "RimWorld - Odyssey" .. suf) then mr = 2 end
                        if mr == 0 and lbl == "Dragons Descent" .. suf then mr = 3 end
                        if mr == 0 and lbl == "Other" .. suf then mr = 4 end
                        n = n + 1
                    end
                    if mr > 0 then
                        if headersM == "" then headersM = lbl else headersM = headersM .. " | " .. lbl end
                        if mr < lastRankM and orderBadM == "" then orderBadM = lbl end
                        lastRankM = mr
                    end
                end
            end
        end
    end
    checks = checks + 1
    if btnM == "By mod" then
        rb.print("ok by-mod switcher: button shows By mod")
    else
        failures = failures + 1
        rb.print("FAIL by-mod switcher: button shows " .. (btnM or "nil"))
    end
    checks = checks + 1
    if headersM ~= "" and orderBadM == "" then
        rb.print("ok by-mod headers: " .. headersM)
    else
        failures = failures + 1
        rb.print("FAIL by-mod headers: " .. (headersM ~= "" and headersM or "none") .. ", out of order: " .. (orderBadM ~= "" and orderBadM or "none"))
    end
    local msM = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
    local fileM = nil
    if msM.result ~= nil and msM.result.success == true and msM.result.root ~= nil then
        for _, f in ipairs(msM.result.root.children or {}) do
            if f.name == FIELD then fileM = f.value end
        end
    end
    checks = checks + 1
    if fileM == "ByMod" then
        rb.print("ok by-mod persist: ByMod written to file")
    else
        failures = failures + 1
        rb.print("FAIL by-mod persist: file " .. (fileM or "nil"))
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase reset
rb.call("rimworld/close_window", { windowType = MGR_WIN })
local opSet = rb.call("rimworld/open_mod_settings", { modId = mod })
local opSetOk = false
if opSet.result ~= nil then
    opSetOk = opSet.result.success or false
end
if opSetOk == false then
    rb.print("SKIP reset: open_mod_settings failed")
    rb.print(checks .. " checks, " .. failures .. " failures")
else
    local laySet = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local rstBtn = nil
    if laySet.result ~= nil and laySet.result.surfaces ~= nil then
        for _, sv in ipairs(laySet.result.surfaces) do
            if sv.type == SET_WIN then
                for _, el in ipairs(sv.elements or {}) do
                    if rstBtn == nil and el.label == "Reset mod settings" then
                        rstBtn = el.targetId
                    end
                end
            end
        end
    end
    if rstBtn == nil then
        rb.print("SKIP reset: Reset mod settings button not found in UI layout")
        rb.call("rimworld/close_window", { windowType = SET_WIN })
        rb.print(checks .. " checks, " .. failures .. " failures")
    else
        rb.call("rimworld/set_hover_target", { targetId = rstBtn, settleMs = 300, durationMs = 60000 })
        rb.call("rimworld/click_ui_target", { targetId = rstBtn, timeoutMs = 12000 })
        local layDlg = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
        local confBtn = nil
        if layDlg.result ~= nil and layDlg.result.surfaces ~= nil then
            for _, sv in ipairs(layDlg.result.surfaces) do
                for _, el in ipairs(sv.elements or {}) do
                    if confBtn == nil and el.label == "Confirm" then
                        confBtn = el.targetId
                    end
                end
            end
        end
        if confBtn == nil then
            rb.print("SKIP reset: Confirm button not found in confirmation dialog")
            rb.call("rimworld/close_window", { windowType = SET_WIN })
            rb.print(checks .. " checks, " .. failures .. " failures")
        else
            rb.call("rimworld/click_ui_target", { targetId = confBtn, timeoutMs = 12000 })
            rb.call("rimworld/close_window", { windowType = SET_WIN })
            local msAfter = rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
            local fileAfter = nil
            if msAfter.result ~= nil and msAfter.result.success == true and msAfter.result.root ~= nil then
                for _, f in ipairs(msAfter.result.root.children or {}) do
                    if f.name == FIELD then fileAfter = f.value end
                end
            end
            if fileAfter == nil then
                fileAfter = "None"
            end
            checks = checks + 1
            if fileAfter == "None" then
                rb.print("ok reset: Reset mod settings restored slaughterGroupingMode to None and wrote file")
            else
                failures = failures + 1
                rb.print("FAIL reset: after reset and settings close file holds " .. fileAfter .. ", expected None")
            end
            if origMode ~= "None" then
                rb.call("rimworld/update_mod_settings", { modId = mod, values = { slaughterGroupingMode = origMode }, write = true, maxDepth = 2 })
                rb.call("rimworld/reload_mod_settings", { modId = mod, maxDepth = 2 })
            end
        end
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")
