-- A probe, not a check: it prints no FAIL and no summary, and prepares no state of its own — the kind settings window
-- and the list must be open (by hand, or by a scenario of the run) before it is called by --raw. Opens the add menu of
-- the rules (the priority lists) and, with step2, of the conditions (the special lists), clicks «Implant...» in each and
-- returns the options of the implant submenu: order and composition under the «show impossible items» box as the run's
-- settings file has it — possible implants first, then the impossible ones while the box is on. Which options are gray
-- is seen only in the game. Outside the game the submenus are checked by hediff-groups-check.
--   run_lua_file { scriptPath, parameters = { step1 = { button = "ui-element:1:1:36", optionIndex = 7 },
--                                             step2 = { button = "ui-element:1:1:41", optionIndex = 4 } } }
-- The button is the add button of the list (the id the window reports), optionIndex — the place of «Implant...» in the
-- menu it opens; without step1 one step is taken with addButton and optionIndex (7 by default: the rules' menu).
local step = params.step1 or params
-- The FloatMenu lives only while the virtual hover lives, so the hover is set right before the click.
rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
local click1 = rb.call("rimworld/click_ui_target", { targetId = step.button or params.addButton or "ui-element:1:1:36" })
local done1 = rb.call("rimworld/execute_context_menu_option", { optionIndex = step.optionIndex or params.optionIndex or 7 })
local options1 = rb.call("rimworld/get_context_menu_options", {})
local click2 = nil
local done2 = nil
local options2 = nil
if params.step2 then
  rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
  click2 = rb.call("rimworld/click_ui_target", { targetId = params.step2.button or "ui-element:1:1:36" })
  done2 = rb.call("rimworld/execute_context_menu_option", { optionIndex = params.step2.optionIndex })
  options2 = rb.call("rimworld/get_context_menu_options", {})
end
return { first = { click = click1, done = done1, options = options1 }, second = { click = click2, done = done2, options = options2 } }
