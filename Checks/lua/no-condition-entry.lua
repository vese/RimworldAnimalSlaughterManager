-- Opens the add-condition menu of the protection list of the special-rules tab, executes its first option
-- («Без условия») and reads the row it adds: the condition label with its tooltip under the pointer, the
-- count, the age, the caption of the sex button and the menu it opens, and the options of the replace menu
-- of the row — the replace menu opens by the row's replace button (the Rename icon at the right end of the
-- condition), not by the condition's label: the condition without a variant does nothing on a label click.
-- For a kind without sexes pass sexless = true: the row has no sex button. The element indexes are literals
-- on purpose (run_lua v1 accepts only literal indexes): the row the first entry adds stands first in the
-- protection list, 66 is its condition's label button, 67 the label, 68 the count, 69 the age, 70 the sex
-- button, 71 the replace button — the numbers are from the trial get_ui_layout of the same run; if the trial
-- showed other indexes, fix the literals before the run. The add button's target comes from the same trial
-- (params.addButton).
--   run_lua_file { scriptPath, parameters = { surfaceId, addButton, sexless } }
rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
local click = rb.call("rimworld/click_ui_target", { targetId = params.addButton })
local addOptions = rb.call("rimworld/get_context_menu_options", {})
local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = 0 })
local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local after = layout.result.surfaces[1].elements
-- The tooltip of the row's condition label is read only under the pointer: the hover moves onto the label
-- (its targetId from this layout) and the layout is taken again with the tooltip filled.
rb.call("rimworld/set_hover_target", { targetId = after[67].targetId, settleMs = 300, durationMs = 60000 })
local hovered = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local rowCondition = hovered.result.surfaces[1].elements[67]
local rowCount = after[68]
local rowAge = after[69]
local sexLabel = nil
local sexOptions = nil
if not params.sexless then
    local sex = after[70]
    sexLabel = sex.label
    rb.call("rimworld/click_ui_target", { targetId = sex.targetId })
    local menu = rb.call("rimworld/get_context_menu_options", {})
    sexOptions = menu.result
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 0 })
end
local replaceClick = rb.call("rimworld/click_ui_target", { targetId = after[71].targetId })
local replaceMenu = rb.call("rimworld/get_context_menu_options", {})
rb.call("rimworld/execute_context_menu_option", { optionIndex = 0 })
return { click = click.result, addOptions = addOptions.result, done = done.result,
    rowCondition = { label = rowCondition.label, tooltip = rowCondition.tooltip },
    rowCount = rowCount.label, rowAge = rowAge.label, sexLabel = sexLabel, sexOptions = sexOptions,
    replaceClick = replaceClick.result, replaceOptions = replaceMenu.result }
