-- Opens the «Add condition» menu of the first list (Adult males) of the kind settings window and executes
-- one of its options. The FloatMenu lives only while the virtual hover lives, so the hover is set right
-- before the click. Returns the executed label and the options of the submenu the option may open.
--   run_lua_file { scriptPath, parameters = { surfaceId, optionIndex } }
local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local layoutResult = layout.result
local surface = layoutResult.surfaces[1]
local element = surface.elements[36]
local button = element.targetId
rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
local click = rb.call("rimworld/click_ui_target", { targetId = button })
local done = rb.call("rimworld/execute_context_menu_option", { optionIndex = params.optionIndex })
local options = rb.call("rimworld/get_context_menu_options", {})
return { button = button, done = done.result, options = options.result }
