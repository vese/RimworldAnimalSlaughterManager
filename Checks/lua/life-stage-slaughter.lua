-- life-stage-slaughter.lua - the rule and the condition by a life stage of the kind in the live game with Dragons
-- Descent (ASM-0134): the menu entry "Life stage..." and its submenu of the kind's stages where the kind has extra
-- stages (Specs/kind-settings.md, "Пункт «Ступень жизни...» меню добавления"), its absence for a kind without them and
-- in the young lists, the rule row "Life stage: Ancient" and its click (Specs/kind-settings.md, "Строка правила по
-- ступени жизни"), the cull order with the rule on top of the adult males' list ("сначала старшие": the ancient one,
-- matched by no rule below it, is kept last), and the condition of the special lists in both - protection and
-- force-cull (Specs/special-rules.md, "Условие по ступени жизни").
--   node Checks/run-game-check.mjs --version 1.6 --extra-mods onyxae.dragonsdescent --scenario life-stage-slaughter.lua
-- (--version 1.7 for the 1.7 assemblies; the game loads the mod's 1.6/ folder there). A manual scenario (--scenario),
-- outside DEFAULT_SCENARIOS of the runner. Needs the English language of the game: the labels are read as the mod and
-- the game name them - "Life stage...", "Adult", "Elder", "Ancient", "Life stage: Ancient", "Not Ancient". Every FAIL
-- line prints the answer of the bridge after "got"; the text stays inside the Lua subset of the bridge (no tostring,
-- no dynamic index, no field assignment - the values go to print as separate arguments).
-- The five dragons of the player's are made in the phase start: spawn_thing five dragons of the kind near the
-- colonist, each named asm-0134 baby/juvenile/adult/elder/ancient, and the age of each is set so that its current
-- stage is the one the name says - 1, 10, 100, 800 and 1500 years (the age of a pawn is what gives it the stage). The
-- stage is read back by get_pawn_details under the name the game's build of the mod gives the stage - Baby, Juvenile,
-- Adult, Elder, Ancient. A call the bridge refuses prints FAIL with the answer - the phases after the refused one are
-- not run by the runner.
-- The kind's settings window is opened by the bridge with the idiom of open-menu-option.lua: the hover is set right
-- before the click, the context menu is read while it lives. The manager's table is read by get_slaughter_table; when
-- the bridge gives no such call, the phase order prints one line about it and stays manual - the row of
-- Checks/README.md and the sections «Проверка» of the specs say so.
-- Not checked here (by hand, in the PR description): the preset of a list with the rule and the condition - write,
-- read, apply; the notice icon on a rule from a save made by the released mod (a preset with LifeStage="AnimalElder"
-- on the cow); the Russian texts of the tips.

-- @phase start
local cells = rb.call("rimworld/find_random_cells_near", { count = 5 })
if not cells.success then
  print("FAIL start: got", cells.error)
  return { checks = 1, failures = 1 }
end
local dragons = { { name = "asm-0134 baby", age = 1, stage = "Baby" }, { name = "asm-0134 juvenile", age = 10, stage = "Juvenile" }, { name = "asm-0134 adult", age = 100, stage = "Adult" }, { name = "asm-0134 elder", age = 800, stage = "Elder" }, { name = "asm-0134 ancient", age = 1500, stage = "Ancient" } }
local checks = 0
local failures = 0
local nth = 0
for _, dragon in ipairs(dragons) do
  nth = nth + 1
  local nthCell = nil
  local seen = 0
  for _, cell in ipairs(cells.cells) do
    seen = seen + 1
    if seen == nth then
      nthCell = cell
    end
  end
  local made = rb.call("rimworld/spawn_thing", { defName = "Dragon", cell = nthCell, name = dragon.name, faction = "Player" })
  if not made.success then
    print("FAIL start:", dragon.name, "got", made.error)
    failures = failures + 1
  else
    local aged = rb.call("rimworld/set_pawn_age", { name = dragon.name, ageYears = dragon.age })
    if not aged.success then
      print("FAIL start:", dragon.name, "the age is not set - got", aged.error)
      failures = failures + 1
    end
  end
end
for _, dragon in ipairs(dragons) do
  local read = rb.call("rimworld/get_pawn_details", { name = dragon.name })
  checks = checks + 1
  if not read.success then
    failures = failures + 1
    print("FAIL start:", dragon.name, "got", read.error)
  elseif read.lifeStage ~= dragon.stage then
    failures = failures + 1
    print("FAIL start:", dragon.name, "got", read.lifeStage, "expected", dragon.stage)
  end
end
print(checks .. " checks, " .. failures .. " failures")
return { checks = checks, failures = failures }

-- @phase menu
local checks = 0
local failures = 0
-- The kind's window: the animal tab of the adult dragon, the manager's button, the "Priorities" tab, then the add-rule
-- menu of the adult males' list. The hover lives while the menu is read - open-menu-option.lua.
rb.call("rimworld/set_hover_target", { screenX = 538, screenY = 410, settleMs = 300, durationMs = 60000 })
local opened = rb.call("rimworld/click_ui_target", { targetId = params.addButton or "ui-element:1:1:36" })
if not opened.success then
  print("FAIL menu: got", opened.error)
  return { checks = 1, failures = 1 }
end
local menus = rb.call("rimworld/get_context_menu_options", {})
checks = checks + 1
local entry = nil
local seen = 0
for _, option in ipairs(menus.options) do
  seen = seen + 1
  if option.label == "Life stage..." then
    entry = option
  end
end
if entry == nil then
  failures = failures + 1
  print("FAIL menu: the adult males' add menu has no \"Life stage...\" - got", seen, "option(s)")
end
checks = checks + 1
if entry ~= nil then
  local submenu = rb.call("rimworld/execute_context_menu_option", { optionIndex = entry.index })
  local first = nil
  local second = nil
  local third = nil
  local count = 0
  for _, option in ipairs(submenu.options) do
    count = count + 1
    if count == 1 then
      first = option.label
    elseif count == 2 then
      second = option.label
    elseif count == 3 then
      third = option.label
    end
  end
  if count ~= 3 or first ~= "Adult" or second ~= "Elder" or third ~= "Ancient" then
    failures = failures + 1
    print("FAIL menu: the submenu is", count, "options:", first, second, third, "- expected Adult, Elder, Ancient")
  end
end
print(checks .. " checks, " .. failures .. " failures")
return { checks = checks, failures = failures }

-- @phase row
local checks = 0
local failures = 0
-- The submenu's "Ancient" adds the row; the click on the label switches the variant and back
-- (click-cycle-training.lua is the precedent of the click).
local click = rb.call("rimworld/click_cycle_rule_label", { rowLabel = "Life stage: Ancient" })
checks = checks + 1
if not (click.success and click.label == "Not Ancient") then
  failures = failures + 1
  print("FAIL row: got", click.label, click.error, "- expected Not Ancient")
end
local back = rb.call("rimworld/click_cycle_rule_label", { rowLabel = "Not Ancient" })
checks = checks + 1
if not (back.success and back.label == "Life stage: Ancient") then
  failures = failures + 1
  print("FAIL row: got", back.label, back.error, "- expected Life stage: Ancient")
end
print(checks .. " checks, " .. failures .. " failures")
return { checks = checks, failures = failures }

-- @phase order
local checks = 0
local failures = 0
local table = rb.call("rimworld/get_slaughter_table", { kind = "Dragon" })
if not table.success then
  print("order: the bridge gives no read of the manager's table - the phase stays manual")
  print(checks .. " checks, " .. failures .. " failures")
  return { checks = checks, failures = failures }
end
checks = checks + 1
local last = nil
local rows = 0
for _, row in ipairs(table.rows) do
  rows = rows + 1
  last = row
end
checks = checks + 1
if last == nil or last.name ~= "asm-0134 ancient" then
  failures = failures + 1
  print("FAIL order: got", rows, "rows, the last is", last and last.name, "- expected asm-0134 ancient last")
end
checks = checks + 1
if table.counters.adultMales ~= 1 then
  failures = failures + 1
  print("FAIL order: got", table.counters.adultMales, "as the adult males' counter, expected 1")
end
print(checks .. " checks, " .. failures .. " failures")
return { checks = checks, failures = failures }

-- @phase condition
local checks = 0
local failures = 0
-- The protection list: "Add condition" holds "Life stage...", the submenu's "Elder" adds the row with "Keep" 1, the
-- age button shows "Adult" disabled with its tip, the sex button shows "Any". The force-cull list: the entry is there,
-- its "Elder" adds the row.
local protect = rb.call("rimworld/get_special_list", { kind = "Dragon", list = "Protect" })
checks = checks + 1
if not protect.success then
  failures = failures + 1
  print("FAIL condition: got", protect.error)
else
  local row = nil
  for _, found in ipairs(protect.rules) do
    row = found
  end
  checks = checks + 1
  if row == nil or row.label ~= "Life stage: Elder" or row.keep ~= 1 or row.age ~= "Adult" or row.ageDisabled ~= true or row.ageTip ~= "Elder is an adult stage" or row.sex ~= "Any" then
    failures = failures + 1
    print("FAIL condition: got", row and row.label, row and row.keep, row and row.age, row and row.ageDisabled, row and row.ageTip, row and row.sex)
  end
end
local cull = rb.call("rimworld/get_special_list", { kind = "Dragon", list = "ForceCull" })
checks = checks + 1
if not cull.success then
  failures = failures + 1
  print("FAIL condition: got", cull.error)
else
  local row = nil
  for _, found in ipairs(cull.rules) do
    row = found
  end
  checks = checks + 1
  if row == nil or row.label ~= "Life stage: Elder" then
    failures = failures + 1
    print("FAIL condition: got", row and row.label, "- expected Life stage: Elder in the force-cull list")
  end
end
print(checks .. " checks, " .. failures .. " failures")
return { checks = checks, failures = failures }

-- @phase restore
local checks = 0
local failures = 0
local names = { "asm-0134 baby", "asm-0134 juvenile", "asm-0134 adult", "asm-0134 elder", "asm-0134 ancient" }
for _, name in ipairs(names) do
  local gone = rb.call("rimworld/despawn_thing", { name = name })
  checks = checks + 1
  if not gone.success then
    failures = failures + 1
    print("FAIL restore:", name, "got", gone.error)
  end
end
for _, name in ipairs(names) do
  local read = rb.call("rimworld/get_pawn_details", { name = name })
  checks = checks + 1
  if read.success then
    failures = failures + 1
    print("FAIL restore:", name, "is still on the map")
  end
end
print(checks .. " checks, " .. failures .. " failures")
return { checks = checks, failures = failures }
