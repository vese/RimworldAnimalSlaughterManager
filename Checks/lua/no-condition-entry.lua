-- Opens the add-condition menu of the protection list of the special-rules tab, executes its first option
-- ("No condition") and reads the row it adds: the condition button's label, the age, the sex button with
-- the menu it opens, and the options of the row's replace menu - it opens by the row's replace button
-- (the Rename icon at the right end of the condition), not by the condition's label: the condition
-- without a variant does nothing on a label click. For a kind without sexes pass sexless = true: the row
-- has no sex button. Menu options are numbered from 1, so every execute_context_menu_option here passes
-- optionIndex = 1. The row the entry adds stands first in the protection list; its element indexes are
-- literals on purpose (run_lua v1 accepts only literal indexes): 25 the condition button, 26 the label,
-- 27 the replace button, 28 the count, 29 the age, 30 the sex button - the numbers are from the trial
-- get_ui_layout of the same run; if the trial showed other indexes, fix the literals before the run.
-- Hovers go by the button's targetId, not screen coordinates; clicks and layouts pass timeoutMs = 12000
-- (frames can take 9-10 s here); the condition tooltip and the count value are not readable through the
-- bridge layout - check them by hand in the game. The add button's target comes from the same trial
-- (params.addButton).
--   run_lua_file { scriptPath, parameters = { surfaceId, addButton, sexless } }
rb.call("rimworld/set_hover_target", { targetId = params.addButton, settleMs = 300, durationMs = 60000 })
local click = rb.call("rimworld/click_ui_target", { targetId = params.addButton, timeoutMs = 12000 })
local addOptions = rb.call("rimworld/get_context_menu_options", {})
local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId, timeoutMs = 12000 })
local after = layout.result.surfaces[1].elements
local rowCondition = after[26]
local rowAge = after[29]
local sexLabel = nil
local sexOptions = nil
if not params.sexless then
    local sex = after[30]
    sexLabel = sex.label
    rb.call("rimworld/click_ui_target", { targetId = sex.targetId, timeoutMs = 12000 })
    local menu = rb.call("rimworld/get_context_menu_options", {})
    sexOptions = menu.result
    rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
end
local replaceClick = rb.call("rimworld/click_ui_target", { targetId = after[27].targetId, timeoutMs = 12000 })
local replaceMenu = rb.call("rimworld/get_context_menu_options", {})
rb.call("rimworld/execute_context_menu_option", { optionIndex = 1 })
return { click = click.result, addOptions = addOptions.result, done = done.result,
    rowCondition = { label = rowCondition.label },
    rowAge = rowAge.label, sexLabel = sexLabel, sexOptions = sexOptions,
    replaceClick = replaceClick.result, replaceOptions = replaceMenu.result }
