# Проверенный API RimWorld

Что уже сверено по декомпиляции игры, — здесь; заново не сверять. Новое сверенное — одной строкой сюда.
Поведение мода — в спеку (`Specs/`), устройство — в `Architecture.md`.

Декомпилированный исходник — локальный клон `Chillu1/RimWorldDecompiled` (ветка `master`); путь на машине — `RIMWORLD_DECOMPILED` из `.env`. Грепать локально для RimWorld API.

## Автозабой и животные карты

- **`Verse.AutoSlaughterManager`**: `configs`, `AnimalsToSlaughter` (патчится Harmony), `CanAutoSlaughterNow`/`CanEverAutoSlaughter` (ВНИМАНИЕ: `CanEverAutoSlaughter` проверяет только `HomeFaction==OfPlayer && !Dryad` — **не** проверяет Animal; гизмо надо гейтить `RaceProps.Animal`). `AutoSlaughterConfig.AnyLimit` зависит ещё от флагов беременных/привязанных — для «задан ли лимит» проверять пять полей `max*` напрямую.
- **`Verse.MapPawns.SpawnedColonyAnimals`** — приручённые животные карты (список, по нему работают движок забоя и счётчики таблицы).

## Пол, беременность, здоровье

- **Пол и беременность животных вида — правила самой игры** (сигнатуры членов сверены по ref-сборке 1.6 и декомпиляции 1.7, тела — по 1.7): `PawnGenerator` даёт пол только расе с `RaceProperties.hasGenders`, прочие животные — `Gender.None`, кроме животного, чей вид задаёт пол сам (`PawnKindDef.fixedGender` — читается первым); зачатие — только самец (`JobGiver_Mate`: `gender == Male`, `!Sterile()`, `!disableMating`) с самкой (`PawnUtility.FertileMateTarget`: `gender == Female`, `!Sterile()`; `PawnUtility.Mated` зовёт один `JobDriver_Mate`); животное стадии жизни без `LifeStageDef.reproductive` (по умолчанию false) игра считает стерильным (`Pawn.Sterile`) — у ванильных насекомых таких стадий все. `RaceProperties.gestationPeriodDays` ни о чём не говорит: ошибка конфигурации только при значении < 0, на нулевой делит `Hediff_Pregnant`, нулём лишь прячут строку карточки (Lumenlisk). `disableMating` критерием не брать — им запрещают спариваться самцам вида, самку же может покрыть самец другого вида (`canCrossBreedWith`). Всё, что мод читает о поле вида, — `KindSexHelper` (`System/`): `IsSexless(kind)` = `hasGenders == false`; `CanGetPregnant(kind)` = у расы есть пол, она не только самцовая (`forceGender != Male`) и есть репродуктивная стадия; без вида — «нечего помечать». Своих сверок по `gestationPeriodDays` не писать.
- **«Болен»** — `HediffSet.AnyHediffMakesSickThought` (флаг `HediffDef.makesSickThought` + `Visible`); тот же критерий, которым ваниль помечает больных животных в торговле и караване. Сам флаг подходит только для перебора def'ов (список болезней в меню правил).
- **`RimWorld.CompEggLayer`**: `eggProgress` и счётчик оплодотворения приватные; публичны `NextEggType()` (отвечает по счётчику) и `CanLayNow`. `eggProgress` читается рефлексией.
- **`Verse.Hediff_MissingPart`** — отсутствующая конечность.

## Дрессировка

- **`RimWorld.Pawn_TrainingTracker.HasLearned(TrainableDef)`** — натренирован ли навык. `TrainableUtility.TrainableDefsInListOrder` — все доступные TrainableDef.
- **Можно ли обучить животных вида навыку — правило самой игры**: статический `RimWorld.Pawn_TrainingTracker.CanAssignToTrain(td, pawnDef, out visible, pawn = null)` (сигнатура в 1.6 и 1.7 одна; тело сверялось по декомпиляции 1.7): теги `untrainableTags`/`trainableTags` расы, особые навыки Odyssey (`specialTrainable`, список расы `specialTrainables`), `defaultTrainable`/`specialTrainable`, `minBodySize`, `requiredTrainability` против `trainability` расы; с `pawn = null` — по `baseBodySize` вида. Отвергает и то, что в списке дрессировки видно с причиной («слишком мал», «недостаточно умён»). Для расы без `trainability` падает — мод такие не спрашивает. Ответ — о виде: животное с катализатором Odyssey (`SentienceCatalyst`) игра оценивает на ступень выше, пометка его не различает. Свою сверку «уровня обучаемости» не писать. «Полностью обучено» (`TrainingGeneralPriorityRule.AllTrained`) считает только умения, доступные самому животному — об этом игра спрашивается с животным (`TrainingApplicabilityHelper.IsApplicableToPawn`: его обучаемость, с катализатором разума, и его размер), и только те, что игра может признать выученными: `Pawn_TrainingTracker.HasLearned` отвечает ложь для умения выше обучаемости животного — тег вопреки обучаемости не помогает; животному, которому не доступно ни одно умение, «полностью» соответствует всегда. Подписи уровней: `Partial` — «Обучено частично, но не полностью» (ключ `CondTrainingPartial` общий с условием особых списков), `PartialOrFull` — «Обучено частично или полностью».

## Сейвы и def'ы

- **`Verse.Scribe`**: `LookMode.Deep` оставляет `null` в элементе, чей `Class` не разрешился или чей `ExposeData` бросил; неразрешившийся def (`Scribe_Defs`) даёт `null` — такие элементы мод отбрасывает в PostLoadInit. Отсутствующий в сейве узел списка (`Scribe_Collections.Look` в LoadingVars) оставляет список `null`; порядок вызовов PostLoadInit между объектами игра не гарантирует (`PostLoadIniter` обходит `HashSet`), поэтому приведение настроек вида к его корзинам делается в проходе корневого объекта.
- Смена языка в главном меню перезагружает все def'ы (новые объекты), а статические конструкторы модов не повторяет: список def'ов в статическом поле — и в классе с `[StaticConstructorOnStartup]` — после неё держит старые объекты. Кэшировать списки def'ов через `DefListCache`; менять чужой def (вставить колонку в таблицу) — XML-патчем из `Patches/`, а не из статического конструктора: патчи применяются при каждой перезагрузке, конструктор выполняется один раз за процесс.

## Окна и виджеты

- **`Verse.Window.InnerWindowOnGUI`**: `draggable=true` → `GUI.DragWindow()` без аргументов = окно двигается с любого клика. `draggable=false` + переопределённый `LateWindowOnGUI(Rect)` с `GUI.DragWindow(specificRects)` — точечные зоны перетаскивания. Окна мода со списками и таблицами — non-draggable, с точечными зонами, чтобы перетаскивание не спорило с ними.
- **`Verse.Game.CurrentMap`** — свойство; его сеттер при смене индекса сам зовёт `Find.MapUI.Notify_SwitchedMap()` и `AmbientSoundManager.Notify_SwitchedMap()` — события смены карты нет; карте, которой нет в `maps`, не присваивается (`Log.Error`, выход); та же карта — без вызовов. `MapInterface.Notify_SwitchedMap` закрывает главные вкладки (`MainButtonDef.Notify_SwitchedMap` → `Find.WindowStack.TryRemove`).
- **`Verse.Game.DeinitAndRemoveMap(map, notifyPlayer)`** — `MapDeiniter.Deinit` → `maps.Remove` → снималась текущая: `CurrentMap = maps[0]` или `null` → `MapComponentUtility.MapRemoved(map)` (компонентам снимаемой карты) → `map.Dispose()`; снимают не текущую — смены карты нет.
- **`Verse.Window` и `Verse.WindowStack` — закрытие и кадр**: `Window.Close(doCloseSound = true)` = `Find.WindowStack.TryRemove(this, doCloseSound)`; `TryRemove`: окна нет в стеке → `false`; `OnCloseRequest()` вернул `false` → остаётся; иначе звук (`soundClose != null`), `PreClose()`, удаление из стека, `PostClose()`. `WindowsUpdate()` идёт по индексу по живому списку — окно, закрывшееся в своём `WindowUpdate`, сдвигает следующее, и оно пропускает кадр; `WindowStackOnGUI` рисует по копии списка. `Count` и `this[int]` — живой список, `Windows` — `IList<Window>` только для чтения.
- **`RimWorld.Dialog_Search<T>` / `Dialog_MapSearch`** — ванильный образец окна, привязанного к карте: `WindowUpdate()` → `if (ShouldClose) Close()`; у `Dialog_MapSearch` `ShouldClose` — `Find.CurrentMap != map` или показан мир.
- **`Verse.TabDrawer.DrawTabs`**: рисует табы на 32px ВЫШЕ baseRect (висят с верхней кромки). Под них резервируется полоса над контентом.
- **`RimWorld.MainTabWindow_Animals.DoWindowContents`**: ванильная кнопка «Управление забоем...» — `new Rect(rect.x, rect.y, Mathf.Min(rect.width, 260f), 32f)`; ширина — литерал в методе, полем не отдаётся, мод повторяет формулу (`Patch_AnimalsTab_Button`).
  Кнопка рисуется через перегрузку `Widgets.ButtonText(Rect, string, bool, bool, bool, TextAnchor?)`; мод скрывает её
  prefix'ом на этой перегрузке — вызов опознаётся по прямоугольнику и подписи (`ManageAutoSlaughter`) на время
  отрисовки вкладки.
- **`Verse.GUI.enabled`** — блокирует все контролы (drawn grey + не кликабельны).
- **`Verse.ReorderableWidget`**: `NewGroup` только на Repaint (кэшировать groupID), `Reorderable` — на каждой строке. В non-draggable окне реордер работает без `ClaimDragHandle`. Колбэк переупорядочения получает `(from,to)` до `RemoveAt`.
- **`Verse.TexButton`**: `Search`, `Delete`, `CloseXSmall`, `Copy`, `Paste`, `Suspend`, `Infinity`, `Info`. Нет Save/галочки.
- **`Verse.Widgets`**: `ThingIcon(Rect, ThingDef)`, `ButtonImageWithBG`, `ButtonImage(Rect, Texture2D)`, `ButtonInvisible`, `ButtonText(Rect,string,bool active)` (active=false = серая), `DrawHighlightIfMouseover`, `DrawLineHorizontal/Vertical`, `CheckboxDraw(x,y,active,disabled,size)`, `DrawAltRect`, `ButtonImageFitted`, `DrawBox`, `DrawTextureFast`.
- **`RimWorld.Dialog_MessageBox(text, buttonA, actionA, buttonB)`** — confirm с Yes/No.
- **`Verse.WindowStack`**: `Add(window)` закрывает открытые окна только того же типа (`onlyOneOfTypeAllowed`) — через `TryRemove(window)` без параметра, то есть со звуком закрытия (`soundClose`; в конструкторе `Window` — щелчок), — затем зовёт `PreOpen()` и вставляет новое; `Windows` — список только для чтения над живым списком, окна закрывают в цикле по копии; `Close(doCloseSound)` → `TryRemove(Window)`: `OnCloseRequest()` → `PreClose()` → удаление → `PostClose()`.
- **Красное сообщение** — `Messages.Message(text, MessageTypeDefOf.NegativeHealthEvent, false)`. Alert (постоянное) — класс extends `Alert`, автообнаруживается.
