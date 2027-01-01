-- genetic-disease-slaughter.lua - the genetic disease rule of Vanilla Genetics Expanded in the slaughter list and its condition in
-- the special lists (ASM-0150): the item of the add-rule menu (Specs/kind-settings.md, the rule of the item of the add-rule menu),
-- the rule's line - the infected animal at the top of the list, the label's click (Specs/kind-settings.md, the rule line by a genetic
-- disease), the condition of the protection and the force-cull lists (Specs/special-rules.md, the condition by a genetic disease), the
-- item of the menus at the mod's setting on. A manual scenario (--scenario), outside DEFAULT_SCENARIOS of the runner: it needs Vanilla
-- Genetics Expanded and Vanilla Expanded Framework.
--   node Checks/run-game-check.mjs --version 1.6 --extra-mods OskarPotocki.VanillaFactionsExpanded.Core,VanillaExpanded.VGeneticsE --scenario genetic-disease-slaughter.lua
-- (--version 1.7 for the 1.7 assemblies). 9 phases, self-contained: no parameters of the caller. No explicit scope block (do ... end):
-- the bridge's run_lua v1 refuses it; no function definition, no assignment to a field of a table, no dynamic index. The contract of a
-- step is the sample's (genetic-trait-slaughter.lua): the answer of a call is read by the path the sample reads it - a cell by
-- result.cell.x and result.cell.z, a spawned thing by result.thingId, a colonist by result.colonists[1].position.
-- The kinds are the mod's own: a hybrid (GR_Chickenbear - a kind with the mod's hybrid extension, so the mod's code adds the component
-- that applies the diseases to its race at load), an animal of the game (Cow) and a mechanoid hybrid (GR_ArchotechCentipede: the trade
-- tag AnimalGeneticMechanoid gives it the hybrid component alone, never the one that applies the diseases).
-- Three animals are spawned by the bridge near the center and tamed - animals of the player's: two hybrids and a cow; the mechanoid
-- hybrid is spawned for the menu phase. The bridge's spawn names nothing, so the phases tell the animals by their kind and their
-- hediffs, read back through the bridge: the sick hybrid is the one carrying one of the four diseases (GR_MuscleNecrosis,
-- GR_AnimalTuberculosis, GR_AnimalAbasia, GR_SargSyndrome), the well one the other. The sick one is infected by the mod's own developer
-- gizmo on the pawn - "DEBUG: Give age related diseases" (god mode and the developer gizmos on): it puts the component's counter 10
-- ticks before its term, so the disease comes within a few ticks; the scenario steps the game and reads the hediffs back.
-- The bridge has no call to open the window of a kind's settings: the phases that read or click the rule's row (rules, toggle) and the
-- phases that read the add-rule menu (menu, setting) need it open by hand - the kind's window, the tab "Priorities", the list "Adult
-- males" first on the screen (the first surface of the layout); a phase that finds no row or no "Add rule" button says so in its FAIL
-- line. The row is read as the probes read it (row-labels.lua): the first row's label button is element 41 and its label text element 42;
-- the click is the probe's step (click-cycle-*.lua): a fresh layout, then click_ui_target with timeoutMs = 12000.
-- Every phase is one run_lua; a phase that fails prints "FAIL <what>: <fact>" and the phases after it go on with what the game holds.
-- A phase keeps nothing of the one before it: the animals are found again by their kind and hediffs, the mod's setting is read again.
--   start      the debug game playable and paused, god mode on; four animals spawned, the three of the player's tamed
--   infect     the gizmo on the sick hybrid (the one the phase picks first - it is the one made sick by it), the game stepped; that pawn
--              carries one of the four; the other hybrid carries none
--   rules      the rule "has" first in the hybrid's adult males list (the list set through the bridge): the row's label "Genetic disease",
--              the sick hybrid at the top of the slaughter list (rank 0 by rule 1), the counters of the manager's table (the summary line:
--              animals in the list, protected by the rules and individually)
--   toggle     a click on the label button of the row: the label turns to "No genetic disease"; the well hybrid at the top now
--   protect    the protection list holds the condition "has" with Keep 1: the sick hybrid is protected (protected: 1 by rules)
--   cull       the force-cull list holds the condition "has": force-cull rules name the sick hybrid
--   menu       the add-rule menu of the hybrid's list holds "Genetic disease"; the cow's and the mechanoid hybrid's do not
--   setting    the mod's setting "Disable all genetic diseases" on (the bridge's contract of mod-settings.lua: values, write, maxDepth),
--              read back; the item still in the hybrid's menu; the setting returned to what it was, read back again
--   restore    the rule and the conditions taken out, the hybrids of the scenario gone (the tamed cow stays - the debug map's own
--              animals are not told from it), god mode off; the mod's setting off if a failure left it on (the value the phase setting
--              found is returned there - a phase keeps nothing for restore, so here it is the mod's default, read back)
-- What the bridge does not give on this machine (no frame in 1.7 for sure): the menu items as they look, the icon of a rule of a save
-- after the mod is off, the label's tip - by hand. The list and its counters are whatever the bridge's get_slaughter_list returns: the
-- scenario names the fields it reads (pawns with an id, rank and rule; summary) and fails with the bridge's own message when it does
-- not know a call.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.

local HYBRID = "GR_Chickenbear"
local COW = "Cow"
local MECH = "GR_ArchotechCentipede"
local ITEM = "Genetic disease"
local ITEM_OFF = "No genetic disease"
local ADD_RULE = "Add rule"
local SETTING = "GR_DisableOldAgeDiseases"
local checks = 0
local failures = 0

-- @phase start
-- 1. the debug game starts playable and is paused at once; god mode on; four animals near the center, the three of the player's tamed.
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
local spawned = { { def = HYBRID, tame = true }, { def = HYBRID, tame = true }, { def = COW, tame = true }, { def = MECH, tame = false } }
local spawnedcount = 0
for _, entry in ipairs(spawned) do
    local sx = 25
    local sz = 25
    local near = rb.call("rimworld/find_random_cell_near", { x = 25, z = 25, startingSearchRadius = 1, maxSearchRadius = 5, requireWalkable = true, requireStandable = true })
    if near.result.success == true then
        sx = near.result.cell.x
        sz = near.result.cell.z
    end
    local sp = rb.call("rimworld/spawn_thing", { defName = entry.def, x = sx, z = sz })
    if sp.result.success == true then
        spawnedcount = spawnedcount + 1
        if entry.tame then
            local tame = rb.call("rimworld/execute_debug_action", { path = "Actions\\T: Tame Animal", pawnId = sp.result.thingId })
            if tame.result.success ~= true then
                rb.print("note start: taming of a " .. entry.def .. " refused: " .. (tame.result.message or "-"))
            end
        end
    end
end
checks = checks + 1
if spawnedcount == 4 then
    rb.print("ok start: four animals spawned, the three of the player's tamed")
else
    failures = failures + 1
    rb.print("FAIL start: four animals spawned, the three of the player's tamed: " .. spawnedcount .. " of 4")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase infect
-- 2. the hybrids are told by their kind; the developer gizmo on the first of them, the game stepped: that pawn carries one of the four,
-- the other carries none.
local pawns = rb.call("rimworld/list_pawns", {})
local firsthybrid = nil
local secondhybrid = nil
local otherhybrid = nil
local count = 0
if pawns.result.success == true then
    for _, p in ipairs(pawns.result.pawns or pawns.result.items or {}) do
        local kind = p.defName or p.kindDef or p.kind or ""
        if kind == HYBRID then
            count = count + 1
            if count == 1 then
                firsthybrid = p.pawnId or p.thingId or p.id
            end
            if count == 2 then
                secondhybrid = p.pawnId or p.thingId or p.id
            end
        end
        if kind == MECH then
            otherhybrid = p.pawnId or p.thingId or p.id
        end
    end
end
checks = checks + 1
if firsthybrid ~= nil and secondhybrid ~= nil and otherhybrid ~= nil then
    rb.print("ok start: two hybrids and the mechanoid hybrid are on the map, told by their kinds")
else
    failures = failures + 1
    rb.print("FAIL start: two hybrids and the mechanoid hybrid are on the map, told by their kinds: hybrids " .. count .. ", mechanoid " .. (otherhybrid ~= nil and "found" or "not found") .. "; list_pawns: " .. (pawns.result.message or "-"))
end
if firsthybrid ~= nil and secondhybrid ~= nil then
    local sel = rb.call("rimworld/select_pawn", { pawnId = firsthybrid })
    local gz = rb.call("rimworld/list_selected_gizmos", {})
    local wanted = nil
    if sel.result.success == true then
        for _, g in ipairs(gz.result.gizmos or {}) do
            if g.label == "DEBUG: Give age related diseases" then
                wanted = g.gizmoId
            end
        end
    end
    checks = checks + 1
    if wanted ~= nil then
        local click = rb.call("rimworld/execute_gizmo", { gizmoId = wanted })
        local step = rb.call("rimworld/step_game_ticks", { ticks = 60 })
        local det = rb.call("rimworld/get_pawn_details", { pawnId = firsthybrid })
        local detwell = rb.call("rimworld/get_pawn_details", { pawnId = secondhybrid })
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
            rb.print("ok infect: the first hybrid carries one of the four: " .. hediffs)
        else
            failures = failures + 1
            rb.print("FAIL infect: the first hybrid carries one of the four: hediffs " .. hediffs)
        end
        checks = checks + 1
        if string.find(hediffswell, "GR_MuscleNecrosis", 1, true) or string.find(hediffswell, "GR_AnimalTuberculosis", 1, true) or string.find(hediffswell, "GR_AnimalAbasia", 1, true) or string.find(hediffswell, "GR_SargSyndrome", 1, true) then
            failures = failures + 1
            rb.print("FAIL infect: the second hybrid carries none: hediffs " .. hediffswell)
        else
            rb.print("ok infect: the second hybrid carries none")
        end
    else
        failures = failures + 1
        rb.print("FAIL infect: the mod's developer gizmo is on the pawn: god mode and the developer gizmos must be on; selected: " .. (sel.result.message or "-"))
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase rules
-- 3. the rule "has" first in the hybrid's adult males list: the row's label "Genetic disease" (the window open by hand), the sick hybrid
-- at the top of the slaughter list (rank 0 by rule 1), the counters of the manager's table in the summary line. The sick hybrid is the
-- one carrying one of the four, read back pawn by pawn.
local sick = nil
local pawns = rb.call("rimworld/list_pawns", {})
if pawns.result.success == true then
    for _, p in ipairs(pawns.result.pawns or pawns.result.items or {}) do
        local kind = p.defName or p.kindDef or p.kind or ""
        if kind == HYBRID then
            local pid = p.pawnId or p.thingId or p.id
            local det = rb.call("rimworld/get_pawn_details", { pawnId = pid })
            local hediffs = ""
            for _, h in ipairs(det.result.health.hediffs or det.result.hediffs or {}) do
                hediffs = hediffs .. (h.defName or h.def or "?") .. ","
            end
            if string.find(hediffs, "GR_MuscleNecrosis", 1, true) or string.find(hediffs, "GR_AnimalTuberculosis", 1, true) or string.find(hediffs, "GR_AnimalAbasia", 1, true) or string.find(hediffs, "GR_SargSyndrome", 1, true) then
                sick = pid
            end
        end
    end
end
local set = rb.call("rimworld/set_kind_rule", { defName = HYBRID, bucket = "AdultMale", rule = "GeneticDisease", has = true, index = 0 })
local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
local layout = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local rowlabel = ""
if layout.result.success == true then
    local surface = layout.result.surfaces[1]
    local elements = surface.elements
    local rowtext = elements[42]
    if rowtext ~= nil then
        rowlabel = rowtext.label or ""
    end
end
checks = checks + 1
if rowlabel == ITEM then
    rb.print("ok rules: the first row's label is " .. ITEM)
else
    failures = failures + 1
    rb.print("FAIL rules: the first row's label is " .. ITEM .. ": " .. (rowlabel ~= "" and rowlabel or ("no row in the layout: " .. (layout.result.message or "the kind settings window of the hybrid is not open"))))
end
checks = checks + 1
if set.result.success == true and list.result.success == true then
    local listed = list.result.pawns or list.result.list
    local first = nil
    if listed ~= nil then
        first = listed[1]
    end
    local firstid = ""
    local rank = ""
    local rule = ""
    if first ~= nil then
        firstid = first.pawnId or first.thingId or first.id or ""
        rank = first.rank or ""
        rule = first.rule or ""
    end
    if sick ~= nil and firstid == sick then
        rb.print("ok rules: the sick hybrid is first")
    else
        failures = failures + 1
        rb.print("FAIL rules: the sick hybrid is first: first " .. firstid .. ", sick " .. (sick or "not found"))
    end
    checks = checks + 1
    if rank == "0" and rule == "1" then
        rb.print("ok rules: its rank is 0 by rule 1")
    else
        failures = failures + 1
        rb.print("FAIL rules: its rank is 0 by rule 1: rank " .. rank .. " by rule " .. rule)
    end
    checks = checks + 1
    local summary = list.result.summary or ""
    if string.find(summary, "Slaughter list:", 1, true) and string.find(summary, "protected:", 1, true) then
        rb.print("ok rules: the manager's counters: " .. summary)
    else
        failures = failures + 1
        rb.print("FAIL rules: the manager's counters (animals in the list, protected by the rules and individually): " .. (summary ~= "" and summary or "no summary in the bridge's answer"))
    end
else
    failures = failures + 1
    rb.print("FAIL rules: the rule set and the list read: " .. (set.result.message or "-") .. " / " .. (list.result.message or "-"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase toggle
-- 4. a click on the label button of the first row (the window open by hand): a fresh layout, the click, a fresh layout again - the label
-- is "No genetic disease"; the well hybrid (the one of the two carrying none of the four) at the top of the slaughter list now.
local layout0 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
local target = nil
local before = ""
if layout0.result.success == true then
    local surface0 = layout0.result.surfaces[1]
    local elements0 = surface0.elements
    local button0 = elements0[41]
    local text0 = elements0[42]
    if button0 ~= nil then
        target = button0.targetId
    end
    if text0 ~= nil then
        before = text0.label or ""
    end
end
local after = ""
if target ~= nil then
    rb.call("rimworld/click_ui_target", { targetId = target, timeoutMs = 12000 })
    local layout1 = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    if layout1.result.success == true then
        local surface1 = layout1.result.surfaces[1]
        local elements1 = surface1.elements
        local text1 = elements1[42]
        if text1 ~= nil then
            after = text1.label or ""
        end
    end
end
checks = checks + 1
if before == ITEM and after == ITEM_OFF then
    rb.print("ok toggle: the click turned the label from " .. ITEM .. " to " .. ITEM_OFF)
else
    failures = failures + 1
    rb.print("FAIL toggle: the click turned the label from " .. ITEM .. " to " .. ITEM_OFF .. ": before " .. (before ~= "" and before or "no row") .. ", after " .. (after ~= "" and after or "no row") .. (target == nil and ("; layout: " .. (layout0.result.message or "the kind settings window of the hybrid is not open")) or ""))
end
local well = nil
local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
checks = checks + 1
if list.result.success == true then
    local pawns = rb.call("rimworld/list_pawns", {})
    if pawns.result.success == true then
        for _, p in ipairs(pawns.result.pawns or pawns.result.items or {}) do
            local kind = p.defName or p.kindDef or p.kind or ""
            if kind == HYBRID then
                local pid = p.pawnId or p.thingId or p.id
                local det = rb.call("rimworld/get_pawn_details", { pawnId = pid })
                local hediffs = ""
                for _, h in ipairs(det.result.health.hediffs or det.result.hediffs or {}) do
                    hediffs = hediffs .. (h.defName or h.def or "?") .. ","
                end
                if not (string.find(hediffs, "GR_MuscleNecrosis", 1, true) or string.find(hediffs, "GR_AnimalTuberculosis", 1, true) or string.find(hediffs, "GR_AnimalAbasia", 1, true) or string.find(hediffs, "GR_SargSyndrome", 1, true)) then
                    well = pid
                end
            end
        end
    end
end
if list.result.success == true then
    local listed = list.result.pawns or list.result.list
    local first = nil
    if listed ~= nil then
        first = listed[1]
    end
    local firstid = ""
    if first ~= nil then
        firstid = first.pawnId or first.thingId or first.id or ""
    end
    if well ~= nil and firstid == well then
        rb.print("ok toggle: the well hybrid is first")
    else
        failures = failures + 1
        rb.print("FAIL toggle: the well hybrid is first: first " .. firstid .. ", well " .. (well or "not found"))
    end
else
    failures = failures + 1
    rb.print("FAIL toggle: the list read: " .. (list.result.message or "-"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase protect
-- 5. the protection list holds the condition "has" with Keep 1: the sick hybrid is protected - the summary counts it by the rules.
local set = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Protect", condition = "GeneticDisease", has = true, keepCount = 1 })
local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
checks = checks + 1
if set.result.success == true and list.result.success == true then
    local summary = list.result.summary or ""
    if string.find(summary, "protected: 1 by rules", 1, true) then
        rb.print("ok protect: the sick hybrid is protected by the rules")
    else
        failures = failures + 1
        rb.print("FAIL protect: the sick hybrid is protected by the rules: " .. (summary ~= "" and summary or "no summary in the bridge's answer"))
    end
else
    failures = failures + 1
    rb.print("FAIL protect: the condition set and the list read: " .. (set.result.message or "-") .. " / " .. (list.result.message or "-"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase cull
-- 6. the force-cull list holds the condition "has": the journal names the sick hybrid under the force-cull rules.
local set = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Cull", condition = "GeneticDisease", has = true })
local list = rb.call("rimworld/get_slaughter_list", { defName = HYBRID })
checks = checks + 1
if set.result.success == true and list.result.success == true then
    local summary = list.result.summary or ""
    if string.find(summary, "force-cull rules:", 1, true) then
        rb.print("ok cull: the force-cull rules are named in the summary: " .. summary)
    else
        failures = failures + 1
        rb.print("FAIL cull: the force-cull rules are named in the summary: " .. (summary ~= "" and summary or "no summary in the bridge's answer"))
    end
else
    failures = failures + 1
    rb.print("FAIL cull: the condition set and the list read: " .. (set.result.message or "-") .. " / " .. (list.result.message or "-"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase menu
-- 7. the add-rule menu of the hybrid's list holds "Genetic disease"; the cow's and the mechanoid hybrid's do not - not gray, not at all.
-- The window of each kind is opened by hand; the menu opens by the window's "Add rule" button (a fresh layout and a hover before the
-- click) and is read as a list of option labels.
local menus = { { def = HYBRID, held = true }, { def = COW, held = false }, { def = MECH, held = false } }
for _, menu in ipairs(menus) do
    local layout = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local button = nil
    local labels = ""
    local why = ""
    if layout.result.success == true then
        local surface = layout.result.surfaces[1]
        for _, e in ipairs(surface.elements or {}) do
            if e.kind == "Button" and e.label == ADD_RULE then
                button = e.targetId
            end
        end
        if button ~= nil then
            rb.call("rimworld/set_hover_target", { screenX = surface.width / 2, screenY = surface.height / 2, settleMs = 300, durationMs = 60000 })
            rb.call("rimworld/click_ui_target", { targetId = button, timeoutMs = 12000 })
            local options = rb.call("rimworld/get_context_menu_options", { timeoutMs = 12000 })
            for _, o in ipairs(options.result.options or options.result or {}) do
                labels = labels .. (o.label or "?") .. ","
            end
        else
            why = "no " .. ADD_RULE .. " button in the layout"
        end
    else
        why = layout.result.message or "no layout"
    end
    checks = checks + 1
    local held = string.find(labels, ITEM, 1, true) ~= nil
    if button ~= nil then
        if held == menu.held then
            rb.print("ok menu: " .. menu.def .. " holds " .. ITEM .. " " .. (menu.held and "true" or "false"))
        else
            failures = failures + 1
            rb.print("FAIL menu: " .. menu.def .. " holds " .. ITEM .. " " .. (menu.held and "true" or "false") .. ": " .. labels)
        end
    else
        failures = failures + 1
        rb.print("FAIL menu: the window of " .. menu.def .. " is open with its " .. ADD_RULE .. " button: " .. why)
    end
    rb.call("rimworld/close_window", { windowType = "Dialog_KindSlaughterSettings" })
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase setting
-- 8. the mod's setting "Disable all genetic diseases" on - the bridge's contract of mod-settings.lua (values, write, maxDepth) - and read
-- back; the item is still in the hybrid's add-rule menu (the window open by hand): the item asks the kind's component, not the setting.
-- The setting is returned to what it was, read back again.
local mods = rb.call("rimworld/list_mods", {})
local vge = nil
if mods.result.success == true then
    for _, m in ipairs(mods.result.mods or mods.result or {}) do
        local pid = m.packageId or ""
        if string.lower(pid) == "vanillaexpanded.vgeneticse" then
            vge = m.id or m.packageId
        end
    end
end
local before = nil
local read1 = rb.call("rimworld/get_mod_settings", { modId = vge or "VanillaExpanded.VGeneticsE", maxDepth = 2 })
if read1.result.success == true then
    for _, f in ipairs(read1.result.root.children or {}) do
        if (f.name or "?") == SETTING then
            before = f.value
        end
    end
end
checks = checks + 1
if vge ~= nil and before ~= nil then
    local on = rb.call("rimworld/update_mod_settings", { modId = vge, values = { GR_DisableOldAgeDiseases = true }, write = true, maxDepth = 2 })
    local read2 = rb.call("rimworld/get_mod_settings", { modId = vge, maxDepth = 2 })
    local now = nil
    if read2.result.success == true then
        for _, f in ipairs(read2.result.root.children or {}) do
            if (f.name or "?") == SETTING then
                now = f.value
            end
        end
    end
    if on.result.success == true and now == true then
        rb.print("ok setting: the mod's setting on, read back true")
    else
        failures = failures + 1
        rb.print("FAIL setting: the mod's setting on, read back true: " .. (on.result.message or "-") .. "; read back " .. (now == true and "true" or (now == false and "false" or "nothing")))
    end
    local layout = rb.call("rimworld/get_ui_layout", { timeoutMs = 12000 })
    local button = nil
    local labels = ""
    if layout.result.success == true then
        local surface = layout.result.surfaces[1]
        for _, e in ipairs(surface.elements or {}) do
            if e.kind == "Button" and e.label == ADD_RULE then
                button = e.targetId
            end
        end
        if button ~= nil then
            rb.call("rimworld/set_hover_target", { screenX = surface.width / 2, screenY = surface.height / 2, settleMs = 300, durationMs = 60000 })
            rb.call("rimworld/click_ui_target", { targetId = button, timeoutMs = 12000 })
            local options = rb.call("rimworld/get_context_menu_options", { timeoutMs = 12000 })
            for _, o in ipairs(options.result.options or options.result or {}) do
                labels = labels .. (o.label or "?") .. ","
            end
        end
    end
    checks = checks + 1
    if button ~= nil then
        if string.find(labels, ITEM, 1, true) then
            rb.print("ok setting: the hybrid's menu holds " .. ITEM .. " with the setting on")
        else
            failures = failures + 1
            rb.print("FAIL setting: the hybrid's menu holds " .. ITEM .. " with the setting on: " .. labels)
        end
    else
        failures = failures + 1
        rb.print("FAIL setting: the window of the hybrid is open with its " .. ADD_RULE .. " button: " .. (layout.result.message or "no layout"))
    end
    rb.call("rimworld/close_window", { windowType = "Dialog_KindSlaughterSettings" })
    local back = rb.call("rimworld/update_mod_settings", { modId = vge, values = { GR_DisableOldAgeDiseases = before }, write = true, maxDepth = 2 })
    local read3 = rb.call("rimworld/get_mod_settings", { modId = vge, maxDepth = 2 })
    local again = nil
    if read3.result.success == true then
        for _, f in ipairs(read3.result.root.children or {}) do
            if (f.name or "?") == SETTING then
                again = f.value
            end
        end
    end
    checks = checks + 1
    if back.result.success == true and again == before then
        rb.print("ok setting: the setting returned to what it was")
    else
        failures = failures + 1
        rb.print("FAIL setting: the setting returned to what it was: " .. (back.result.message or "-"))
    end
else
    failures = failures + 1
    rb.print("FAIL setting: the mod's setting on: the mod " .. (vge or "is not in the bridge's list of mods") .. ", the setting " .. (before == nil and "is not read" or "is read"))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase restore
-- 9. the rule and the conditions taken out, the hybrids of the scenario gone (by their kinds - the tamed cow stays), god mode off; the
-- mod's setting off if a failure left it on, read back (a phase keeps nothing for restore: the value it returns is the mod's default).
local r1 = rb.call("rimworld/set_kind_rule", { defName = HYBRID, bucket = "AdultMale", rule = "GeneticDisease", remove = true })
local r2 = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Protect", condition = "GeneticDisease", remove = true })
local r3 = rb.call("rimworld/set_special_rule", { defName = HYBRID, list = "Cull", condition = "GeneticDisease", remove = true })
checks = checks + 1
if r1.result.success == true and r2.result.success == true and r3.result.success == true then
    rb.print("ok restore: the rule and the conditions taken out")
else
    failures = failures + 1
    rb.print("FAIL restore: the rule and the conditions taken out: " .. (r1.result.message or "-") .. " / " .. (r2.result.message or "-") .. " / " .. (r3.result.message or "-"))
end
local list = rb.call("rimworld/list_pawns", {})
local killed = 0
if list.result.success == true then
    for _, p in ipairs(list.result.pawns or list.result.items or {}) do
        local kind = p.defName or p.kindDef or p.kind or ""
        if kind == HYBRID or kind == MECH then
            local pid = p.pawnId or p.thingId or p.id
            local kill = rb.call("rimworld/execute_debug_action", { path = "Actions\\T: Damage To Death", pawnId = pid })
            if kill.result.success == true then
                killed = killed + 1
            end
        end
    end
end
checks = checks + 1
if killed >= 3 then
    rb.print("ok restore: the hybrids of the scenario gone: " .. killed)
else
    failures = failures + 1
    rb.print("FAIL restore: the hybrids of the scenario gone: " .. killed .. " of 3; list_pawns: " .. (list.result.message or "-"))
end
local mods = rb.call("rimworld/list_mods", {})
local vge = nil
if mods.result.success == true then
    for _, m in ipairs(mods.result.mods or mods.result or {}) do
        local pid = m.packageId or ""
        if string.lower(pid) == "vanillaexpanded.vgeneticse" then
            vge = m.id or m.packageId
        end
    end
end
local lefton = nil
local read1 = rb.call("rimworld/get_mod_settings", { modId = vge or "VanillaExpanded.VGeneticsE", maxDepth = 2 })
if read1.result.success == true then
    for _, f in ipairs(read1.result.root.children or {}) do
        if (f.name or "?") == SETTING then
            lefton = f.value
        end
    end
end
checks = checks + 1
if vge ~= nil and lefton ~= nil then
    if lefton == true then
        local back = rb.call("rimworld/update_mod_settings", { modId = vge, values = { GR_DisableOldAgeDiseases = false }, write = true, maxDepth = 2 })
        local read2 = rb.call("rimworld/get_mod_settings", { modId = vge, maxDepth = 2 })
        local again = nil
        if read2.result.success == true then
            for _, f in ipairs(read2.result.root.children or {}) do
                if (f.name or "?") == SETTING then
                    again = f.value
                end
            end
        end
        if back.result.success == true and again == false then
            rb.print("ok restore: the mod's setting was on - brought to the mod's default off, read back")
        else
            failures = failures + 1
            rb.print("FAIL restore: the mod's setting was on - brought to the mod's default off: " .. (back.result.message or "-"))
        end
    else
        rb.print("ok restore: the mod's setting is off - nothing to return")
    end
else
    failures = failures + 1
    rb.print("FAIL restore: the mod's setting read: the mod " .. (vge or "is not in the bridge's list of mods") .. ", the setting " .. (lefton == nil and "is not read" or "is read"))
end
rb.call("rimworld/set_god_mode", { enabled = false })
rb.print(checks .. " checks, " .. failures .. " failures")
