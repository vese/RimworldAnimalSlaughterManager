# AGENTS.md — справка для агента

Репозиторий `vese/RimworldAnimalSlaughterManager`: мод **Animal Slaughter Manager** для **RimWorld 1.6**.

```
About/                         — метаданные мода
1.6/Assemblies/                — собранные DLL (мод, Core, ATS-интеграция)
Languages/                     — переводы
Defs/                          — PawnColumnDef (колонка защиты)
Textures/                      — иконки (щит, шестерёнка)
Source/AnimalSlaughterManager/                  — точки входа: ASMMod, ASMSettings,
                                                 HarmonyInit (применяет патчи Core), GlobalSuppressions
Source/AnimalSlaughterManager.Core/            — ядро, фичи: Slaughter/ (движок забоя: MapComp,
                                                 ListBuilder, Patches/, Windows/, Columns/),
                                                 Settings/ (BasePreferenceSettings/ (база+панель
                                                 предпочтений, Common-энумы),
                                                 GlobalSettings/, KindSettings/ (KindPrioritySettings/
                                                 — Rules/, Validation/, Presets/, Alerts/;
                                                 KindPreferenceSettings/; SpecialSettings/ — хранилище
                                                 спец-правил вида (2 списка) + контракты элементов;
                                                 Presets/), Dialog/ (окно вида + Interfaces/ контракта
                                                 таба, каркас вкладок, GeneralTab/, PrioritiesTab/)),
                                                 Presets/ (IO + браузеры), System/ (DI-реестр),
                                                 Legacy/, Ui/ (Dropdown, ReorderableList), Translations/ (ASMKeys)
Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/ — ATS-интеграция (ссылается на Core;
                                                 разложена по тем же правилам — состав в её README)
```

Core: верхний уровень — фичи, внутри фичи — по функциональности (настройки, пресеты, окна,
UI-элементы фичи). Интерфейсы фичи — в `Interfaces/` соответствующего уровня; контракт лежит
в `Interfaces/` фичи-потребителя (`Slaughter/Interfaces/` — движок: IExternalForceCullSource,
IPawnSlaughterSignals; `Settings/Dialog/Interfaces/` — табы окна вида,
`KindSettings/KindPrioritySettings/Interfaces/` — меню правил). Спец-правила вида (защита +
обязательный забой) — хранилище в Core (`SpecialRulesSettings`, инлайн-скрайб под лейблами
main `keepTraits`/`forceCullTraits`; список защиты типизирован `SpecialRulesSet<IProtectRule>`,
обязательного забоя — `SpecialRulesSet<ISpecialRule>`), элементы-правила поставляют интеграции
(`ISpecialRule`: Matches/Copy/ToPreset; `IProtectRule`: SelectProtected для защиты, его DTO —
`BaseProtectRulePreset.ToProtectRule()`), движок спрашивает сами
элементы — контрактов «источник правил» нет. Пресеты — модели per скоуп (`AllKindsPreset`/
`KindPreset`/`PriorityListPreset`/`SpecialListPreset`) с To/FromPreset у владельцев; списковые
несут DTO самих правил (`BasePriorityRulePreset`/`BaseSpecialRulePreset`), видовой — оба
списка спец-правил. Файл — конверт `PresetFile` (Version/Scope/Bucket/Type/Content), версию 2
пишут конвертеры (`IPresetConverter<TModel>`, V2-файровые модели в `Presets/Models/V2/`,
XmlSerializer с зарегистрированными подтипами), версию 1 читают v1-конвертеры через Legacy.
Смену модели сопровождать bump `PresetFormat.CurrentVersion` + шагом миграции.
Устаревшее — в `Legacy/` по фичам, всё внутри помечено `[Obsolete]` и изолировано за фасадами
`LegacyPresets`/`LegacyListPresets`/`LegacyKindPriority` (v1-модели пресетов — там же, в
`Legacy/Presets`): снаружи — вызовы в Core (`PresetRepository.ListPresets`,
v1-конвертеры, `KindPrioritySettings.ExposeData`) и реализации `ILegacyConditionConverter` +
`ILegacySpecialRulesReader` в ATS; удаление Legacy = убрать эти точки (+ ATS-`LegacyTraitConditions`
и `LegacySpecialRules`). Патчи лежат
в Core, применяет их HarmonyInit главного проекта (`PatchAll()` без аргументов патчит только свою
сборку).

## Сборка

Мод — SDK-style .csproj, `net472` (RimWorld 1.6 = Unity 2022.3 / Mono), ссылается на API через NuGet **`Krafs.Rimworld.Ref` 1.6.\*** (reference-only, игра для сборки не нужна) и **`Lib.Harmony` 2.\*** (только компиляция; сама библиотека уже в игре).

```bash
dotnet build Source/AnimalSlaughterManager/AnimalSlaughterManager.csproj -c Release   # три DLL (сборка главного тянет все проекты)
```

Собранные DLL коммитятся (в `.gitignore` исключены только `**/bin`, `**/obj`, `**/Assemblies/*.pdb|*.xml`). **Перед коммитом — собрать.**

## Проверенный RimWorld 1.6 API (декомпилировано из Assembly-CSharp)

Декомпилированный исходник: `C:\Users\Administrator\RimWorldDecompiled` (локальный клон `Chillu1/RimWorldDecompiled`, ветка `master`). Грепать локально для RimWorld API.

- **`Verse.AutoSlaughterManager`**: `configs`, `AnimalsToSlaughter` (патчится Harmony), `CanAutoSlaughterNow`/`CanEverAutoSlaughter` (ВНИМАНИЕ: `CanEverAutoSlaughter` проверяет только `HomeFaction==OfPlayer && !Dryad` — **не** проверяет Animal; гизмо надо гейтить `RaceProps.Animal`).
- **`Verse.Window.InnerWindowOnGUI`**: `draggable=true` → `GUI.DragWindow()` без аргументов = окно двигается с любого клика. `draggable=false` + переопределённый `LateWindowOnGUI(Rect)` с `GUI.DragWindow(specificRects)` — точечные зоны перетаскивания. Non-draggable окно: невостребованный `MouseDown` гасится `Event.current.Use()`.
- **`Verse.TabDrawer.DrawTabs`**: рисует табы на 32px ВЫШЕ baseRect (висят с верхней кромки). Под них резервируется полоса над контентом.
- **`Verse.ReorderableWidget`**: `NewGroup` только на Repaint (кэшировать groupID), `Reorderable` — на каждой строке. В non-draggable окне реордер работает без `ClaimDragHandle`.
- **`Verse.TexButton`**: `Search`, `Delete`, `CloseXSmall`, `Copy`, `Paste`, `Suspend`, `Infinity`, `Info` (подтверждено из локального клопа). Нет Save/галочки.
- **`Verse.Widgets`**: `ThingIcon(Rect, ThingDef)`, `ButtonImageWithBG`, `ButtonImage(Rect, Texture2D)`, `ButtonInvisible`, `ButtonText(Rect,string,bool active)` (active=false = серая), `DrawHighlightIfMouseover`, `DrawLineHorizontal/Vertical`, `CheckboxDraw(x,y,active,disabled,size)`, `DrawAltRect`, `ButtonImageFitted`, `DrawBox`, `DrawTextureFast`.
- **`RimWorld.Dialog_MessageBox(text, buttonA, actionA, buttonB)`** — confirm с Yes/No.
- **`RimWorld.Pawn_TrainingTracker.HasLearned(TrainableDef)`** — натренирован ли навык. `TrainableUtility.TrainableDefsInListOrder` — все доступные TrainableDef.
- **`RimWorld.HediffDef.makesSickThought`** — true для болезней (грипп, чума и т.д.).
- **`Verse.Hediff_MissingPart`** — отсутствующая конечность.
- **`Verse.GUI.enabled`** — блокирует все контролы (drawn grey + не кликабельны).

## Animal Traits System (ATS) — интеграция

ATS (`packageId = luved.animaltraits`), Steam-Workshop ID 3652630316. Исходников публично нет; API изучен из декомпиляции DLL.

- **Черта ATS — это `HediffDef` с `defName` вида `AnimalTrait_*`** (`AnimalTrait_Common` — маркер «без черт»). Хранится на животном как Hediff (`pawn.health.hediffSet`). Проверка наличия: `hediffSet.HasHediff(def)`.
- **`AnimalTraitExtension`** (`DefModExtension`, namespace `AnimalTraitExtension`): поля `isAnimalTrait`, `traitName`, `inheritChance` (int, %), `IsInheritable => inheritChance>0`. Достаём по имени типа (без жёсткой ссылки на сборку ATS), чтобы мод компилировался и без ATS.
- **Наследуемость — свойство def'а черты, не животного** (проверено по декомпиляции `AnimalTraits.dll` от 2026-07-10): при рождении `AnimalTraitAssignmentSystem.CollectInheritableTraits` перебирает хедифы родителей (для бабушек/дедушек шанс ×0.5) и берёт только `hediff.def` — его `inheritChance`, умноженный на глобальный `inheritanceChanceMultiplier`. Пометок «как получена» у хедифа нет, ванильные гены ATS не использует. Фильтр по наследуемости есть только у общего правила приоритетов на набор черт (`TraitGeneralPriorityRule`, `TraitInheritability.Matches(def)`) и корректно смотрит на def; у правил с одной чертой (защита, обязательный забой, приоритет по черте) его нет — для одной черты результат постоянен. `AnimalTraitsAccess.IsInheritable` повторяет формулу ATS вместе с её глобальными настройками — `enableTraitInheritance` и `inheritanceChanceMultiplier`.
- **Цвет черты**: vanilla `HediffDef.isBad` (true→плохая/красная). Модификаторы — во всех стадиях `def.stages` (`statOffsets`/`statFactors`/`capMods`).

## Animal Slaughter Manager (`namespace ASM`)

Главный проект `Source/AnimalSlaughterManager/` — только точки входа: `ASMMod` (Mod: регистрация настроек, окно мода), `ASMSettings` (ModSettings: флаг логирования), `Patches/HarmonyInit` (применяет Harmony-патчи главного проекта и Core), `GlobalSuppressions`. Весь движок, окна и колонки — в Core.

Ключевое:
- **`ASM_MapComp.Recompute`** порядок: (1) защита (резервирование племенного ядра до забоя, входит в порог; выбор — у самих правил `IProtectRule.SelectProtected`; кандидаты приходят упорядоченными по настройкам возраста вида — Core); (2) vanilla per-config cull по лимитам с приоритетами по корзинам; (3) ATS force-cull (`IExternalForceCullSource`); (4) forceCull-правила (`ISpecialRule.Matches`, обязательный забой вне лимитов). Защита перевешивает forceCull.
- **4 настройки возраста×пола** (глобальные, вкладка «Общие»): `globalMalePref` и т.д. — применяются ко всем видам как дефолтные. Per-kind override — на вкладке «Приоритеты».
- **Списки правил приоритетов** (4 корзины: взрослые/молодые × самцы/самки): упорядоченные списки `BasePriorityRule` (верх = сохранение, низ = забой). Ванильные правила: беременность, привязанность, болезнь, тренировка; правила черт — из ATS-интеграции. Легаси-формат `SlaughterCondition` (`CondType` + `has` + defs + `inheritMode`) конвертируется при загрузке сейва/пресета; неизвестные ядру условия отдаются контрактам `ILegacyConditionConverter`.
- Ранжирование: позиция в списке = приоритет; животное, не подходящее ни под одно правило, наименее приоритетное (режется первым), а не «в середине». Забой по общему лимиту тоже ранжирует: каждое животное — по положению в списке правил своей корзины (ранг относительный: 0 — верх списка, 1 — не подходит ни под одно правило или правил нет), затем сигналы, затем старшие первыми.
- **Валидация**: дубликаты и противоречия подсвечиваются (красный фон + Alert). Для тренировок: 2 из 3 состояний — нормально, все 3 или дубликаты — конфликт.
- **Трёхзначная колонка беременных**: Never (галка) / Defer (пауза) / Always (галка). Defer: учитываются в пороге, но забиваются после родов.
- **Яйцекладущие** считаются «беременными» только с оплодотворённым яйцом (признак — публичный `CompEggLayer.NextEggType`, он отвечает по приватному счётчику оплодотворения). Неоплодотворённое яйцо не считается: оно формируется у несушки почти всегда. Прогресс яйца (`CompEggLayer.eggProgress`, приватный, читается через рефлексию) используется только для сортировки.
- **Спец-правила** (защита/обязательный забой) — вкладка «Особые правила»: списки хранит Core (`KindSettings.specialRules`, формат main), элементы-правила и их редакторы — интеграции.
- **Пресеты**: скоупы All/Kind + два вкуса списков (`PriorityList` — списки правил приоритетов, `SpecialList` — списки спец-правил одного вида `SpecialListKind`; вкусы и виды списков друг к другу не применяются). Папки — по имени значения скоупа (`PriorityList/<корзина>`, `SpecialList/<вид списка>`); v1-раскладка `List/…` (общий корень из main) читается, но не пишется. По окну на скоуп на общем каркасе `BasePresetBrowserDialog` (зоны — `SearchRow`/`PresetList`/`EntryRow`/`SaveRow`). Сериализация в `<persistentDataPath>/AnimalSlaughterManagerPresets/`.

## Типичные правки / грабли

- Гизмо на пешках: обязательно `RaceProps.Animal`.
- Кэш списка забоя: сбрасывать через ванильные `Notify_*` (Postfix).
- ReorderableWidget: `NewGroup` только на Repaint; колбэк получает `(from,to)` ДО `RemoveAt`.
- Табы рисуются вверх от baseRect на 32px — резервировать полосу.
- Non-draggable окно + `GUI.DragWindow(specificRects)` в `LateWindowOnGUI` — чтобы списки/таблицы не конфликтовали с перетаскиванием.
- `Messages.Message(text, MessageTypeDefOf.NegativeHealthEvent, false)` — красное сообщение. Alert (постоянное) — класс extends `Alert`, автообнаруживается.

## Тестирование

RimWorld **не установлен** локально — проверяется только **компиляция** против `Krafs.Rimworld.Ref`. Поведение проверяется в игре (лог: `Ctrl+L` → `Player.log`).
