-- Returns the target ids of the rule rows of the first list (Adult males) of the kind settings window:
-- the row label buttons (click = next variant) and the label texts, up to eight rows. The element indexes are
-- static on purpose: run_lua v1 accepts only literal indexes; a row n starts at element 40 + 5 * (n - 1)
-- (handle, label button, label, two icons) while the list holds five rows, and the rows added after it
-- shift the following lists down.
--   run_lua_file { scriptPath, parameters = { surfaceId, first = 41 } }
local layout = rb.call("rimworld/get_ui_layout", { surfaceId = params.surfaceId })
local result = layout.result
local surface = result.surfaces[1]
local elements = surface.elements
local b1 = elements[41]
local l1 = elements[42]
local b2 = elements[46]
local l2 = elements[47]
local b3 = elements[51]
local l3 = elements[52]
local b4 = elements[56]
local l4 = elements[57]
local b5 = elements[61]
local l5 = elements[62]
local b6 = elements[66]
local l6 = elements[67]
local b7 = elements[71]
local l7 = elements[72]
local b8 = elements[76]
local l8 = elements[77]
return {
    button1 = b1.targetId, label1 = l1.label,
    button2 = b2.targetId, label2 = l2.label,
    button3 = b3.targetId, label3 = l3.label,
    button4 = b4.targetId, label4 = l4.label,
    button5 = b5.targetId, label5 = l5.label,
    button6 = b6.targetId, label6 = l6.label,
    button7 = b7.targetId, label7 = l7.label,
    button8 = b8.targetId, label8 = l8.label
}
