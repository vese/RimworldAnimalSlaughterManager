-- Opens the «Add condition» menu of the Adult males list and executes one of its options; returns the
-- options of the menu the option opens (the disease or training submenu), or nothing for a plain rule.
-- The FloatMenu lives only while the virtual hover lives, so the hover is set right before the click.
--   run_lua_file { scriptPath, parameters = { optionIndex = 4, addButton = "ui-element:1:1:36" } }
rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
local click = rb.call("rimworld/click_ui_target", { targetId = params.addButton or "ui-element:1:1:36" })
local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = params.optionIndex })
local options = rb.call("rimworld/get_context_menu_options", {})
return { click = click, done = done, options = options }
