-- genetic-disease-slaughter.lua - the genetic disease rule of Vanilla Genetics Expanded in the slaughter list and its condition in
-- the special lists (ASM-0150): the item of the add-rule menu (Specs/kind-settings.md, the rule of the item of the add-rule menu),
-- the rule's line - the infected animal at the top of the list, a click on the label (Specs/kind-settings.md, the rule line by a
-- genetic disease), the condition of the protection and the force-cull lists (Specs/special-rules.md, the condition by a genetic
-- disease), the item of the menus at the mod's setting on. A manual scenario (--scenario), outside DEFAULT_SCENARIOS of the runner:
-- it needs Vanilla Genetics Expanded and Vanilla Expanded Framework.
--   node Checks/run-game-check.mjs --version 1.6 --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE --scenario genetic-disease-slaughter.lua
-- (--version 1.7 for the 1.7 assemblies). 9 phases, self-contained: no parameters of the caller.
-- The kinds are the mod's own: a hybrid (GR_Chickenbear - a kind with the mod's hybrid extension, so the mod's code adds the component
-- that applies the diseases to its race at load), an animal of the game (Cow) and a mechanoid hybrid (GR_ArchotechCentipede: the trade
-- tag AnimalGeneticMechanoid gives it the hybrid component alone, never the one that applies the diseases).
-- Three animals of the player's are spawned by the bridge and tamed: asmgd sick and asmgd well (hybrids), asmga cow; the mechanoid
-- hybrid is spawned for the menu phase. The sick one is infected by the mod's own developer gizmo on the pawn - "DEBUG: Give age
-- related diseases" (god mode and the developer gizmos on): it puts the component's counter 10 ticks before its term, so the disease
-- comes within a few ticks; the scenario steps the game and reads the hediffs of the pawn back (one of the four: GR_MuscleNecrosis,
-- GR_AnimalTuberculosis, GR_AnimalAbasia, GR_SargSyndrome).
-- Every phase is one run_lua; a phase that fails prints "FAIL <what>: <fact>" and the phases after it go on with what the game holds.
-- The names the scenario looks for are the game's English keys (the bridge does not pass Cyrillic). A phase keeps nothing of the one
-- before it: the animals are found again by name.
--   start      the debug game playable and paused, god mode on; four animals spawned near the center, the three of the player's tamed
--   infect     the gizmo on asmgd sick, the game stepped; the pawn carries one of the four; asmgd well carries none
--   rules      the rule "has" first in the hybrid's adult males list: asmgd sick at the top of the slaughter list, rank 0 by rule 1
--   toggle     a click on the label: "has not"; asmgd well at the top now
--   protect    the protection list holds the condition "has" with Keep 1: asmgd sick is protected (protected: 1 by rules)
--   cull       the force-cull list holds the condition "has": force-cull rules: asmgd sick
--   menu       the add-rule menu of the hybrid's lists holds "Genetic disease"; the cow's and the mechanoid hybrid's do not
--   setting    the mod's setting "Disable all genetic diseases" on: the item is still in the hybrid's menu
--   restore    the rule and the conditions taken out, the animals of the scenario gone, god mode off
-- The bridge gives no frame on this machine (1.7 for sure): the menu items, the icon of a rule of a save and the label's click itself
-- are looked at by hand; here the menu is read as a list of option labels and the click as the variant after it.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.

local HYBRID = "GR_Chickenbear"
local COW = "Cow"
local MECH = "GR_ArchotechCentipede"
local ITEM = "Genetic disease"
local checks = 0
local failures = 0

-- @phase start
-- 1. the debug game starts playable and is paused at once; god mode on; four animals near the center, the three of the player's tamed.
do
    local start = rb.call("rimworld/start_debug_game_ready", { readiness = "playable", pauseIfNeeded = true })
    checks = checks + 1
    if start.result.success == true and start.result.state.playable == true then
        rb.print("ok start: the debug game playable")
    else
        failures = failures + 1
        rb.print("FAIL start: the debug game playable: " .. (start.result.message or "-"))
    end
    local pause = rb.call("rimworld/pause_game", {})
    checks = checks + 1
    if pause.result.paused == true then
        rb.print("ok start: paused")
    else
        failures = failures + 1
        rb.print("FAIL start: paused: " .. (pause.result.message or "not paused"))
    end
    local gm = rb.call("rimworld/set_god_mode", { enabled = true })
    checks = checks + 1
    if gm.result.success == true then
        rb.print("ok start: god mode on")
    else
        failures = failures + 1
        rb.print("FAIL start: god mode on: " .. (gm.result.message or "-"))
    end
    for _, entry in ipairs({ { def = HYBRID, name = "asmgd sick", tame = true }, { def = HYBRID, name = "asmgd well", tame = true }, { def = COW, name = "asmga cow", tame = true }, { def = MECH, name = "asmgd mech", tame = false } }) do
        local near = rb.call("rimworld/find_random_cell_near", { x = 25, z = 25, startingSearchRadius = 1, maxSearchRadius = 5, requireWalkable = true, requireStandable = true, requireNoImpassableThings = true })
        local sp = rb.call("rimworld/spawn_thing", { defName = entry.def, x = near.result.x, z = near.result.z, name = entry.name })
        checks = checks + 1
        if sp.result.success == true then
            rb.print("ok start: " .. entry.name .. " spawned")
            if i < 4 then
                local tame = rb.call("rimworld/execute_debug_action", { path = "Actions\\T: Tame Animal", pawnId = sp.result.thingId })
                checks = checks + 1
                if tame.result.success == true then
                    rb.print("ok start: " .. entry.name .. " tamed")
                else
                    failures = failures + 1
                    rb.print("FAIL start: " .. entry.name .. " tamed: " .. (tame.result.message or "-"))
                end
            end
        else
            failures = failures + 1
            rb.print("FAIL start: " .. entry.name .. " spawned: " .. (sp.result.message or "-"))
        end
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase infect
-- 2. the developer gizmo on asmgd sick, the game stepped: the pawn carries one of the four; asmgd well carries none. The pawn is
-- found by its name in the bridge's list of pawns.
do
    local list = rb.call("rimworld/list_pawns", {})
    local sick = nil
    local well = nil
    for _, p in ipairs(list.result.pawns or list.result.items or {}) do
        local label = p.labelShort or p.name or p.label or ""
        if string.find(label, "asmgd sick", 1, true) then
            sick = p.pawnId or p.thingId or p.id
        end
        if string.find(label, "asmgd well", 1, true) then
            well = p.pawnId or p.thingId or p.id
        end
    end
    checks = checks + 1
    if sick ~= nil and well ~= nil then
        rb.print("ok infect: the two hybrids are on the map")
        local sel = rb.call("rimworld/select_pawn", { pawnId = sick })
        local gz = rb.call("rimworld/list_selected_gizmos", {})
        local wanted = nil
        for _, g in ipairs(gz.result.gizmos or {}) do
            if g.label == "DEBUG: Give age related diseases" then
                wanted = g.gizmoId
            end
        end
        checks = checks + 1
        if wanted ~= nil then
            rb.print("ok infect: the mod's developer gizmo is on the pawn")
            local click = rb.call("rimworld/execute_gizmo", { gizmoId = wanted })
            local step = rb.call("rimworld/step_game_ticks", { ticks = 60 })
            local det = rb.call("rimworld/get_pawn_details", { pawnId = sick })
            local detwell = rb.call("rimworld/get_pawn_details", { pawnId = well })
            local hediffs = ""
            local hediffswell = ""
            for _, h in ipairs(det.result.health.hediffs or det.result.hediffs or {}) do
                hediffs = hediffs .. (h.defName or h.def or "?") .. ","
            end
            for _, h in ipairs(detwell.result.health.hediffs or detwell.result.hediffs or {}) do
                hediffswell = hediffswell .. (h.defName or h.def or "?") .. ","
            end
            checks = checks + 1
            if click.result.success == true and step.result.success == true then
                rb.print("ok infect: the gizmo executed and the game stepped")
            else
                failures = failures + 1
                rb.print("FAIL infect: the gizmo executed and the game stepped: " .. (click.result.message or "-") .. " / " .. (step.result.message or "-"))
            end
            checks = checks + 1
            if string.find(hediffs, "GR_MuscleNecrosis", 1, true) or string.find(hediffs, "GR_AnimalTuberculosis", 1, true) or string.find(hediffs, "GR_AnimalAbasia", 1, true) or string.find(hediffs, "GR_SargSyndrome", 1, true) then
                rb.print("ok infect: asmgd sick carries one of the four")
            else
                failures = failures + 1
                rb.print("FAIL infect: asmgd sick carries one of the four: hediffs " .. hediffs)
            end
            checks = checks + 1
            if string.find(hediffswell, "GR_MuscleNecrosis", 1, true) or string.find(hediffswell, "GR_AnimalTuberculosis", 1, true) or string.find(hediffswell, "GR_AnimalAbasia", 1, true) or string.find(hediffswell, "GR_SargSyndrome", 1, true) then
                failures = failures + 1
                rb.print("FAIL infect: asmgd well carries none: hediffs " .. hediffswell)
            else
                rb.print("ok infect: asmgd well carries none")
            end
        else
            failures = failures + 1
            rb.print("FAIL infect: the mod's developer gizmo is on the pawn: god mode and the developer gizmos must be on")
        end
    else
        failures = failures + 1
        rb.print("FAIL infect: the two hybrids are on the map: asmgd sick " .. (sick or "not found") .. ", asmgd well " .. (well or "not found"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase rules
-- 3. the rule "has" first in the hybrid's adult males list: the slaughter list of the map holds asmgd sick at the top, by rank 0 of
-- rule 1. The list and the rule are the game's own, through the bridge.
do
    local set = rb.call("rimworld/set_kind_rule", { defName = HYBRID, bucket = "AdultMale", rule = "GeneticDisease", has = true, index = 0 })
    local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
    checks = checks + 1
    if set.result.success == true and list.result.success == true then
        local first = (list.result.pawns or list.result.list or {})[1]
        local label = ""
        local rank = ""
        local rule = ""
        if first ~= nil then
            label = first.labelShort or first.name or ""
            rank = first.rank or ""
            rule = first.rule or ""
        end
        if label == "asmgd sick" then
            rb.print("ok rules: asmgd sick is first")
        else
            failures = failures + 1
            rb.print("FAIL rules: asmgd sick is first: " .. label)
        end
        checks = checks + 1
        if rank == "0" and rule == "1" then
            rb.print("ok rules: its rank is 0 by rule 1")
        else
            failures = failures + 1
            rb.print("FAIL rules: its rank is 0 by rule 1: rank " .. rank .. " by rule " .. rule)
        end
    else
        failures = failures + 1
        rb.print("FAIL rules: the rule set and the list read: " .. (set.result.message or "-") .. " / " .. (list.result.message or "-"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase toggle
-- 4. a click on the label of the rule: the variant turns to "has not"; asmgd well at the top of the list now.
do
    local tog = rb.call("rimworld/set_kind_rule", { defName = HYBRID, bucket = "AdultMale", rule = "GeneticDisease", has = false, index = 0 })
    local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
    checks = checks + 1
    if tog.result.success == true and list.result.success == true then
        local first = (list.result.pawns or list.result.list or {})[1]
        local label = ""
        if first ~= nil then
            label = first.labelShort or first.name or ""
        end
        if label == "asmgd well" then
            rb.print("ok toggle: the variant is has not and asmgd well is first")
        else
            failures = failures + 1
            rb.print("FAIL toggle: the variant is has not and asmgd well is first: " .. label)
        end
    else
        failures = failures + 1
        rb.print("FAIL toggle: the variant set and the list read: " .. (tog.result.message or "-") .. " / " .. (list.result.message or "-"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase protect
-- 5. the protection list holds the condition "has" with Keep 1: asmgd sick is protected - the summary counts it by the rules.
do
    local set = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Protect", condition = "GeneticDisease", has = true, keepCount = 1 })
    local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
    checks = checks + 1
    if set.result.success == true and list.result.success == true then
        if string.find(list.result.summary or "", "protected: 1 by rules", 1, true) then
            rb.print("ok protect: asmgd sick is protected by the rules")
        else
            failures = failures + 1
            rb.print("FAIL protect: asmgd sick is protected by the rules: " .. (list.result.summary or "no summary"))
        end
    else
        failures = failures + 1
        rb.print("FAIL protect: the condition set and the list read: " .. (set.result.message or "-") .. " / " .. (list.result.message or "-"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase cull
-- 6. the force-cull list holds the condition "has": the journal names asmgd sick under the force-cull rules.
do
    local set = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Cull", condition = "GeneticDisease", has = true })
    local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
    checks = checks + 1
    if set.result.success == true and list.result.success == true then
        if string.find(list.result.summary or "", "force-cull rules: asmgd sick", 1, true) then
            rb.print("ok cull: the force-cull rules name asmgd sick")
        else
            failures = failures + 1
            rb.print("FAIL cull: the force-cull rules name asmgd sick: " .. (list.result.summary or "no summary"))
        end
    else
        failures = failures + 1
        rb.print("FAIL cull: the condition set and the list read: " .. (set.result.message or "-") .. " / " .. (list.result.message or "-"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase menu
-- 7. the add-rule menu of the hybrid's lists holds "Genetic disease"; the cow's and the mechanoid hybrid's do not - not gray, not at all.
-- The kind settings window is opened by the bridge for a kind; the menu opens by the window's "Add rule" button (a fresh layout and
-- a hover before the click) and is read as a list of option labels.
do
    for _, menu in ipairs({ { def = HYBRID, held = true }, { def = COW, held = false }, { def = MECH, held = false } }) do
        local open = rb.call("rimworld/open_kind_settings", { defName = menu.def, timeoutMs = 12000 })
        checks = checks + 1
        if open.result.success == true then
            local layout = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
            local surface = layout.result.surfaces[1]
            local button = nil
            for _, e in ipairs(surface.elements or {}) do
                if e.kind == "Button" and e.label == "Add rule" then
                    button = e.targetId
                end
            end
            if button ~= nil then
                rb.call("rimworld/set_hover_target", { screenX = surface.width / 2, screenY = surface.height / 2, settleMs = 300, durationMs = 60000 })
                rb.call("rimworld/click_ui_target", { targetId = button, timeoutMs = 12000 })
                local options = rb.call("rimworld/get_context_menu_options", { timeoutMs = 12000 })
                local labels = ""
                for _, o in ipairs(options.result.options or options.result or {}) do
                    labels = labels .. (o.label or "?") .. ","
                end
                local held = string.find(labels, ITEM, 1, true) ~= nil
                if held == menu.held then
                    rb.print("ok menu: " .. menu.def .. " holds Genetic disease " .. (menu.held and "true" or "false"))
                else
                    failures = failures + 1
                    rb.print("FAIL menu: " .. menu.def .. " holds Genetic disease " .. (menu.held and "true" or "false") .. ": " .. labels)
                end
            else
                failures = failures + 1
                rb.print("FAIL menu: the Add rule button of " .. menu.def .. ": not in the layout")
            end
            rb.call("rimworld/close_window", { windowType = "Dialog_KindSlaughterSettings" })
        else
            failures = failures + 1
            rb.print("FAIL menu: the kind settings of " .. menu.def .. " opened: " .. (open.result.message or "-"))
        end
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase setting
-- 8. the mod's setting "Disable all genetic diseases" on: the item is still in the hybrid's menu - the item asks the kind's component,
-- not the setting. The setting is the mod's own (its key GR_DisableOldAgeDiseases), set through the bridge's mod settings.
do
    local mods = rb.call("rimworld/list_mods", {})
    local vge = nil
    for _, m in ipairs(mods.result.mods or mods.result or {}) do
        if m.packageId == "vanillaexpanded.vgeneticse" or m.packageId == "VanillaExpanded.VGeneticsE" then
            vge = m.id or m.packageId
        end
    end
    checks = checks + 1
    if vge ~= nil then
        local set = rb.call("rimworld/update_mod_settings", { modId = vge, settings = { GR_DisableOldAgeDiseases = true } })
        if set.result.success == true then
            rb.print("ok setting: the mod's setting on")
        else
            failures = failures + 1
            rb.print("FAIL setting: the mod's setting on: " .. (set.result.message or "-"))
        end
    else
        failures = failures + 1
        rb.print("FAIL setting: the mod's setting on: the mod is not in the bridge's list of mods")
    end
    local open = rb.call("rimworld/open_kind_settings", { defName = HYBRID, timeoutMs = 12000 })
    checks = checks + 1
    if open.result.success == true then
        local layout = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
        local surface = layout.result.surfaces[1]
        local button = nil
        for _, e in ipairs(surface.elements or {}) do
            if e.kind == "Button" and e.label == "Add rule" then
                button = e.targetId
            end
        end
        if button ~= nil then
            rb.call("rimworld/set_hover_target", { screenX = surface.width / 2, screenY = surface.height / 2, settleMs = 300, durationMs = 60000 })
            rb.call("rimworld/click_ui_target", { targetId = button, timeoutMs = 12000 })
            local options = rb.call("rimworld/get_context_menu_options", { timeoutMs = 12000 })
            local labels = ""
            for _, o in ipairs(options.result.options or options.result or {}) do
                labels = labels .. (o.label or "?") .. ","
            end
            if string.find(labels, ITEM, 1, true) then
                rb.print("ok setting: the hybrid's menu holds Genetic disease with the setting on")
            else
                failures = failures + 1
                rb.print("FAIL setting: the hybrid's menu holds Genetic disease with the setting on: " .. labels)
            end
        else
            failures = failures + 1
            rb.print("FAIL setting: the Add rule button of the hybrid: not in the layout")
        end
        rb.call("rimworld/close_window", { windowType = "Dialog_KindSlaughterSettings" })
    else
        failures = failures + 1
        rb.print("FAIL setting: the kind settings of the hybrid opened: " .. (open.result.message or "-"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end

-- @phase restore
-- 9. the rule and the conditions taken out, the animals of the scenario gone, god mode off: the map as it was before the scenario.
do
    local r1 = rb.call("rimworld/set_kind_rule", { defName = HYBRID, bucket = "AdultMale", rule = "GeneticDisease", remove = true })
    local r2 = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Protect", condition = "GeneticDisease", remove = true })
    local r3 = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Cull", condition = "GeneticDisease", remove = true })
    local list = rb.call("rimworld/list_pawns", {})
    for _, p in ipairs(list.result.pawns or list.result.items or {}) do
        local label = p.labelShort or p.name or p.label or ""
        if string.find(label, "asmgd", 1, true) or string.find(label, "asmga", 1, true) then
            rb.call("rimworld/execute_debug_action", { path = "Actions\\T: Damage To Death", pawnId = p.pawnId or p.thingId or p.id })
        end
    end
    rb.call("rimworld/set_god_mode", { enabled = false })
    checks = checks + 1
    if r1.result.success == true and r2.result.success == true and r3.result.success == true then
        rb.print("ok restore: the rule and the conditions taken out")
    else
        failures = failures + 1
        rb.print("FAIL restore: the rule and the conditions taken out: " .. (r1.result.message or "-") .. " / " .. (r2.result.message or "-") .. " / " .. (r3.result.message or "-"))
    end
    rb.print(checks .. " checks, " .. failures .. " failures")
end
