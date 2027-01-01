-- age-threshold-slaughter.lua - the age threshold in the windows of the kind's settings (ASM-0145): the item «Порог возраста» of the
-- add menu of a priority list and of the add menu of the special lists, the rule row by it - its label, the switch of the
-- direction by a click on the label, the number in the field of the row (Specs/kind-settings.md, «Строка правила по порогу
-- возраста», «Пункт «Порог возраста» меню добавления»; Specs/special-rules.md, «Условие по порогу возраста»).
-- A manual scenario (Checks/README.md, the probes): the window of a kind's settings is open on the «Приоритеты» tab when
-- the phase menu starts, and its first list is empty - the rule the phase adds becomes its first row. The bridge draws no
-- frames on every machine, and the tools of the window wait for a frame: where they time out the phase prints FAIL with
-- the answer of the bridge, and what the window shows is looked at by hand (the field, the cursor, the tips).
--   node Checks/run-game-check.mjs --manual --scenario age-threshold-slaughter.lua --param surfaceId=<id> [--param lang=en]
--        [--param addButton=<targetId>] [--param protectButton=<targetId>] [--param cullButton=<targetId>]
-- --param lang=en reads the English texts (the default is Russian); addButton is the target of the «Добавить правило» button
-- of the first list (the default is the id the probe add-rule.lua takes); protectButton and cullButton are the targets of the
-- «Добавить условие» buttons of the two special lists (the tab «Особые правила», the window of the same kind): with them the
-- phase special reads the item in both menus and the row of the protection list.
-- The phases go in order and each is one call of the bridge: menu (the item, the row it adds), row (two clicks on the label),
-- field (the text of the field in the layout), special (the two special lists). The rows the phases add stay in the window:
-- the hand closes the window without saving. The table of the slaughter manager with the rule's row is looked at by hand.
-- Prints `FAIL <what>: <fact>` and, last, `N checks, M failures`.

local checks = 0
local failures = 0
local lang = params.lang or "ru"
local item = "Порог возраста"
local notLess = "Возраст не меньше 1 г."
local under = "Возраст меньше 1 г."
if lang == "en" then
    item = "Age threshold"
    notLess = "Age 1 years or more"
    under = "Age under 1 years"
end

-- @phase menu
-- 1. the add menu of the first list holds the item «Порог возраста» once; chosen, it adds the rule «Возраст не меньше 1 г.»
-- as the first row of the list.
local addButton = params.addButton or "ui-element:1:1:36"
local hover = rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
local click = rb.call("rimworld/click_ui_target", { targetId = addButton })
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
checks = checks + 1
if found == 1 then
    rb.print("ok menu: the item «" .. item .. "» once among " .. (options.result.optionCount or 0) .. ": " .. labels)
else
    failures = failures + 1
    rb.print("FAIL menu: the item «" .. item .. "» " .. found .. " times among " .. (options.result.optionCount or 0) .. ": " .. labels .. " | click: " .. (click.result.message or (click.message or "no message")))
end
if found == 1 then
    local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = index })
    local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
    local surface = layout.result.surfaces[1]
    local seen = 0
    for i, e in ipairs(surface.elements or {}) do
        if (e.label or "") == notLess then
            seen = seen + 1
        end
    end
    checks = checks + 1
    if seen >= 1 then
        rb.print("ok menu: the item adds the rule «" .. notLess .. "»")
    else
        failures = failures + 1
        rb.print("FAIL menu: no row «" .. notLess .. "» after the item was chosen: " .. (layout.result.message or (layout.message or "no message")))
    end
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase row
-- 2. the row of the rule: a click on its label switches the direction and keeps the number; the second click returns it.
local layout0 = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local surface0 = layout0.result.surfaces[1]
local target0 = ""
local seen0 = 0
local prev0 = nil
for i, e in ipairs(surface0.elements or {}) do
    if (e.label or "") == notLess then
        seen0 = seen0 + 1
        target0 = prev0.targetId
    end
    prev0 = e
end
checks = checks + 1
if seen0 == 1 then
    rb.call("rimworld/click_ui_target", { targetId = target0 })
    local layout1 = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
    local surface1 = layout1.result.surfaces[1]
    local seen1 = 0
    for i, e in ipairs(surface1.elements or {}) do
        if (e.label or "") == under then
            seen1 = seen1 + 1
        end
    end
    if seen1 == 1 then
        rb.print("ok row: a click on the label makes it «" .. under .. "»")
    else
        failures = failures + 1
        rb.print("FAIL row: after the click the label «" .. under .. "» " .. seen1 .. " times")
    end
else
    failures = failures + 1
    rb.print("FAIL row: the label «" .. notLess .. "» " .. seen0 .. " times: " .. (layout0.result.message or (layout0.message or "no message")))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase back
-- 3. the second click on the label returns «Возраст не меньше 1 г.» - the direction is a switch of two, the number stays.
local layout2 = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local surface2 = layout2.result.surfaces[1]
local target2 = ""
local seen2 = 0
local prev2 = nil
for i, e in ipairs(surface2.elements or {}) do
    if (e.label or "") == under then
        seen2 = seen2 + 1
        target2 = prev2.targetId
    end
    prev2 = e
end
checks = checks + 1
if seen2 == 1 then
    rb.call("rimworld/click_ui_target", { targetId = target2 })
    local layout3 = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
    local surface3 = layout3.result.surfaces[1]
    local seen3 = 0
    for i, e in ipairs(surface3.elements or {}) do
        if (e.label or "") == notLess then
            seen3 = seen3 + 1
        end
    end
    if seen3 == 1 then
        rb.print("ok row: the second click returns «" .. notLess .. "»")
    else
        failures = failures + 1
        rb.print("FAIL row: after the second click the label «" .. notLess .. "» " .. seen3 .. " times")
    end
else
    failures = failures + 1
    rb.print("FAIL row: before the second click the label «" .. under .. "» " .. seen2 .. " times - the phase row did not switch it")
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase field
-- 4. the field of the row shows the threshold of the rule - «1». What the player types into the field (3, an emptied field,
-- «99999») is looked at by hand: the bridge gives no field to type into.
local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local surface = layout.result.surfaces[1]
local seen = 0
local near = ""
for i, e in ipairs(surface.elements or {}) do
    if (e.label or "") == "1" then
        seen = seen + 1
        near = near .. "[" .. i .. "] " .. (e.targetId or "?") .. " "
    end
end
checks = checks + 1
if seen >= 1 then
    rb.print("ok field: the text «1» in the layout " .. seen .. " times: " .. near)
else
    failures = failures + 1
    rb.print("FAIL field: no text «1» in the layout of the window: " .. (layout.result.message or (layout.message or "no message")))
end
rb.print(checks .. " checks, " .. failures .. " failures")

-- @phase special
-- 5. the special lists (the tab «Особые правила»): the item is in the add menu of the protection list and of the force-cull
-- list; chosen in the protection list, it brings the row «Возраст не меньше 1 г.».
local protectButton = params.protectButton or ""
local cullButton = params.cullButton or ""
checks = checks + 1
if protectButton ~= "" then
    local hover = rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = protectButton })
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
        local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = index })
        local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
        local surface = layout.result.surfaces[1]
        local seen = 0
        for i, e in ipairs(surface.elements or {}) do
            if (e.label or "") == notLess then
                seen = seen + 1
            end
        end
        if seen >= 1 then
            rb.print("ok special: the item in the add menu of the protection list adds the rule «" .. notLess .. "»")
        else
            failures = failures + 1
            rb.print("FAIL special: the item chosen, no row «" .. notLess .. "»: " .. (layout.result.message or (layout.message or "no message")))
        end
    else
        failures = failures + 1
        rb.print("FAIL special: the item «" .. item .. "» " .. found .. " times in the add menu of the protection list | click: " .. (click.result.message or (click.message or "no message")))
    end
else
    failures = failures + 1
    rb.print("FAIL special: no protectButton given (--param protectButton=<target of «Добавить условие» of the protection list>)")
end
checks = checks + 1
if cullButton ~= "" then
    local hover = rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
    local click = rb.call("rimworld/click_ui_target", { targetId = cullButton })
    local options = rb.call("rimworld/get_context_menu_options", {})
    local found = 0
    for i, o in ipairs(options.result.options or {}) do
        if (o.label or "?") == item then
            found = found + 1
        end
    end
    if found == 1 then
        rb.print("ok special: the item once in the add menu of the force-cull list")
    else
        failures = failures + 1
        rb.print("FAIL special: the item «" .. item .. "» " .. found .. " times in the add menu of the force-cull list | click: " .. (click.result.message or (click.message or "no message")))
    end
else
    failures = failures + 1
    rb.print("FAIL special: no cullButton given (--param cullButton=<target of «Добавить условие» of the force-cull list>)")
end
rb.print(checks .. " checks, " .. failures .. " failures")
