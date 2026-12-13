# AGENTS.md — справка для агента

Репозиторий `vese/RimworldAnimalSlaughterManager`: мод **Animal Slaughter Manager** для **RimWorld 1.6 и 1.7**.

```
About/                         — метаданные мода
1.6/Assemblies/                — собранные DLL (мод, ATS-интеграция) для 1.6; в этой ветке не собираются,
                                 приходят из release/1.6 вливанием
1.7/Assemblies/                — собранные DLL (мод, ATS-интеграция) для 1.7 (.NET 10)
Defs/                          — PawnColumnDef (колонка индивидуальной защиты)
Patches/                       — XML-патч: колонка индивидуальной защиты в таблице «Животные»
Languages/                     — переводы (English, Russian)
Textures/                      — иконки (щит, шестерёнка, значок предупреждения): UI/Icons/ASM_<имя>_932daf
Source/AnimalSlaughterManager/                  — мод (один проект); верхний уровень — фичи:
  Slaughter/        движок забоя: ASM_MapComp, SlaughterListBuilder, CullBucket, Interfaces/, Patches/
  Settings/          SlaughterSettings (корневые настройки), SettingsChangeTracker, ISettingsProvider и фичи:
                     KindSettings/ (KindPreferenceSettings/, KindPrioritySettings/ — Common/ (RuleBucket), RuleBuckets, Rules/,
                     Validation/, Presets/; SpecialSettings/ — SpecialRulesSet, SpecialRulesSettings,
                     SpecialSettingsRegistration, Conditions/ (SpecialListCondition, IConditionOptionsSource,
                     IConditionDefsSource, <вид>/ — условие особых списков, класс на вид), Rules/ (ISpecialRule, IProtectRule,
                     ConditionSpecialRule, ConditionCull/, ConditionProtect/ — правило, Presets/ — его DTO и
                     V2-конвертер); Presets/ — DTO списков и SpecialListConditionPreset)); Presets/),
                     PregnantSlaughter/, IndividualProtection/, GlobalSettings/,
                     Shared/ (PreferenceSettings/),
                     Presets/ (AllKindsPreset, BasePreset)
  Presets/           форматный слой: PresetRepository, PresetSerializer, RuleConverters, PresetsRegistration, Common/,
                     Converters/ (V1/, V2/), IO/, Interfaces/, Models/ (PresetFile, PresetEntry, V2/), Windows/
  AnimalsTab/        SlaughterManager/ (окно вида KindSlaughterSettings/ с Tabs/, таблица
                     Dialog_SlaughterManager + Elements/), Buttons/ (кнопка открытия),
                     IndividualProtection/ (колонка на вкладке животных)
  Gizmos/            IndividualProtection/ (гизмо пешки)
  Alerts/            Alert_PriorityRuleProblems (проблемы списков правил приоритетов)
  Legacy/            устаревшие форматы по фичам — всё [Obsolete], изолировано фасадами; сериализаторы файловых моделей —
  только через `PresetSectionSerialization.GetSerializer` (корень XmlRoot передаётся явно: среда может
  отбросить корень у [Obsolete]-типа)
  System/            точка входа мода: ASMMod (Mod, окно настроек мода), ASMSettings, HarmonyInit
                     (применяет патчи мода); ServiceRegistry — реестр сервисных контрактов;
                     DefListCache — кэш списка def'ов до перезагрузки def'ов;
                     TrainingApplicabilityHelper — применимость умения к виду по отчёту игры (правила и условия);
                     KindSexHelper — пол и беременность вида по правилам игры (движок, настройки, окна)
  Ui/                Dropdown, ReorderableList, ScrollViewLayout, UIConstants, UIIcons
  Translations/      ASMKeys — ключи переводов (1:1 с Languages/*/Keyed/ASM.xml)
Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/ — ATS-интеграция: отдельный проект и DLL,
                                                 ссылается на мод (не наоборот); раскладка та же —
                                                 состав в её README
Checks/                       — автоматические проверки (состав и запуск — Checks/README.md): Harnesses/ (харнессы
                                 вне игры — консольные проекты над настоящими DLL мода и заменами сборок игры, Unity и
                                 ATS из Stubs/), Mutations/ (ломают строку логики — харнесс должен покраснеть),
                                 Data/ (таблицы дефов игры), Tools/ (статика, таблицы, судья исходного прогона мутаций),
                                 lua/ (сценарии моста), run-all.sh, run-game-check.mjs
```

Схемы фич по проектам (Mermaid; рёбра — ссылки на типы, вычисленные по коду) — `Docs/Features.md`:
проекты мода, точки входа и патчи, поток забоя, настройки, пресеты, окна, зависимости фич,
интеграция ATS. При переносе типа между фичами — править и схему.

Пути, зависящие от машины (папка мода в игре, декомпиляции RimWorld и ATS, папки модов ATS и Harmony, папки игры
и её данных, `gabs.exe`), в
репозитории не лежат — они в `.env` в корне (`KEY=VALUE`; файл в `.gitignore`, образец с описанием
переменных — `.env.example`). Файл построчно читает `CopyToGame.bat` (а `BuildAndCopyToGame.bat` — через него), поэтому комментарии в нём —
строки с `;` в начале (строку с `#` скрипт примет за переменную). Нужен такой путь — прочитать
`.env`; файла нет — создать из `.env.example` и спросить значения. В документах и коде — только
имена переменных, без значений.

## Устройство мода

Верхний уровень — фичи, внутри фичи — по функциональности. Сервисные контракты регистрируются в
`ServiceRegistry` (`System/`) и резолвятся через `GetServices<T>()`; детали — `Docs/Integrations.md`,
спека — `Specs/integrations.md`.

- **Контракты лежат у фичи-потребителя**: движок забоя — `Slaughter/Interfaces/`
  (IExternalForceCullSource, IPawnSlaughterSignals); правила приоритетов —
  `KindPrioritySettings/Rules/` (BasePriorityRule, IRuleOptionsSource, IRuleDefsSource) и `Validation/` (IRuleGroup,
  IRuleSetValidator); особые правила — `SpecialSettings/Rules/` (ISpecialRule, IProtectRule); условия
  особых списков — `SpecialSettings/Conditions/` (SpecialListCondition, IConditionOptionsSource,
  IConditionDefsSource); вкладка «Особые правила» — `KindSlaughterSettings/Tabs/SpecialSettings/Interfaces/`;
  табы окна вида — `KindSlaughterSettings/Tabs/`. Правило другого типа этим правилом не берётся — у каждого
  типа правила свои классы на каждом слое (вид, модель для пресетов, файловая модель, конвертер, источник
  пунктов меню): см. «Спец-правила вида».
- **Спец-правила вида** (защита + обязательный забой): списки хранит мод — `KindSettings.specialRules`
  (`SpecialRulesSettings`, два списка: `SpecialRulesSet<IProtectRule>` и `SpecialRulesSet<ISpecialRule>`).
  Элементы — правила по условию мода (`ConditionSpecialRule`: условие — `SpecialListCondition`, новое
  правило — `For`; плюс область — возраст и пол; `ConditionProtectRule` — защита с `keepCount`
  (`IProtectRule.SelectProtected` — первые подходящих), `ConditionCullRule` — обязательный забой (`Matches`).
  **Правила разных типов — отдельные классы.** Условие особого правила — отдельное правило особых списков
  (`SpecialSettings/Conditions/`): абстрактный `SpecialListCondition` (метка, `Matches`, область, смена
  варианта, `Clone`, `ToPreset`, уведомление о виде) и класс на каждый вид (`Bond/` — `BondCondition`,
  `Pregnancy/` — `PregnancyCondition`, `Disease/` — `DiseaseCondition` и `DiseaseAnyCondition`,
  `Hediff/` — `HediffCondition` и `HediffAnyCondition`, `Training/` — `TrainingCondition` и
  `TrainingGeneralCondition`; у ATS — `TraitCondition`,
  `TraitGeneralCondition`) со своей моделью для пресетов (`SpecialListConditionPreset` в
  `SpecialSettings/Presets/` и `<вид>ConditionPreset` рядом с условием), своей файловой моделью V2
  (`V2<вид>ConditionPreset`, `Presets/Models/V2/`) и своим конвертером (`V2<вид>ConditionConverter`).
  Новое правило приоритетов условием само не становится — вид условия приносят таким же набором классов.
  Правила приоритетов об особых правилах не знают; особые правила, их DTO, вкладка, конвертеры и условия
  типами правил приоритетов не пользуются. **Семейства независимы и общего кода не имеют:** правило
  приоритетов и условие одного вида (уровень дрессировки, набор черт, хедифф и его вид) совпадают в том,
  что проверяют, но каждое держит свой код метки, срабатывания, смены варианта и подменю выбора; заявки
  def'ов — у интеграции черты своего мода, у мода беременность — читает подменю своего семейства
  (`IRuleDefsSource` — правила, `IConditionDefsSource` — условия); общие помощники и обёртки между ними
  не заводить, и следить, чтобы двойники не разошлись, не нужно — у каждого семейства свои
  ожидания в `condition-scope-check`. Сейв пишет и читает условие его собственным классом под меткой `condition`,
  файловую модель переводят конвертеры самих условий (`V2RuleConversion.ToFile` и `ToCondition`), без
  проверки типа.
  Возраст и пол правила — только принятые его условием (`SpecialListCondition.AgeScopes` / `GenderScopes`,
  по умолчанию все, от самого широкого — `ConditionConstants.AnyAgeScope` / `AnyGenderScope`; беременность — только
  взрослые самки): меню строки предлагает одни принятые, один вариант —
  кнопка без нажатия (`Dropdown.DrawEnum` со списком значений) и подсказкой причины
  (`SpecialListCondition.ScopeTip`), а правило с непринятым возрастом или полом — новое
  или получившее его со стороны (замена условия, сейв, пресет) — берёт самый широкий принятый
  (`ConditionSpecialRule.FitScope`; зовут `ConditionSpecialRule.For` — новое правило,
  `ConditionSpecialRule.WithConditions`,
  `SpecialRulesSet<T>`, `KindSettings.FromPreset`).
  Интеграция может принести свой тип элемента (`ISpecialRule`, для защиты — `IProtectRule`). Движок спрашивает
  сами элементы — контрактов-источников правил для движка нет. Скрайб — по-прежнему инлайн под лейблами main
  `keepTraits`/`forceCullTraits`; в сейвах main элементы этих списков идут без имени класса; такой список
  читает `Legacy/KindSettings/LegacySavedSpecialRules` (`ILegacySpecialRulesReader.ReadSaveRule`), список
  текущего формата — обычный Scribe; правило прежнего типа (`ILegacySpecialRule`, классы в `Legacy/`
  интеграции) при загрузке заменяется правилом по условию (`LegacySavedSpecialRules.ToCurrent`). На вкладке
  «Особые правила» списки рисует мод (`SpecialRulesListSection<T>`); заголовки колонок и строки даёт
  источник мода `ConditionSpecialRulesSource` (регистрируется со стороны вкладки —
  `SpecialSettingsTabRegistration`), пункты меню «добавить» он собирает из всех `IConditionOptionsSource`
  в порядке регистрации (`SpecialSettingsRegistration`; виды условия приносят свои
  `<вид>ConditionOptionsSource` — беременность, привязанность, болезнь, травмы, импланты, эффекты и
  тренированность в ядре, черты — в интеграции);
  интеграция может добавить своё через `ISpecialRulesSource`. Спеки — `Specs/special-rules.md`,
  `Specs/save-compatibility.md`.
- **Список забоя** строит `SlaughterListBuilder` из животных карты и настроек (без `ASM_MapComp`);
  спека — `Specs/slaughter-list.md`.
- **Пресеты**: Settings-модели по скоупу (`AllKindsPreset`/`KindPreset`/`PriorityListPreset`/
  `SpecialListPreset`, база `BasePreset`) с To/FromPreset у владельцев; списковые несут DTO самих
  правил. Файл — `PresetFile` (Version/Scope/Bucket/Type/Content); пишут и читают V2-конвертеры
  (`IPresetConverter<TModel>`), файлы версии 1 читают V1-конвертеры через Legacy. **Правила
  конвертируются по одному**: у каждого типа правила, условия и каждой версии файла свой конвертер
  (`IV2PriorityRuleConverter`/`IV2SpecialRuleConverter`/`IV2ConditionConverter`, наследник
  `V2PriorityRuleConverter<,>`/`V2SpecialRuleConverter<,>`/`V2ConditionConverter<,>` в папке правила или
  условия, рядом с его DTO: правила приоритетов — `Rules/<правило>/Presets/`, особые правила —
  `SpecialSettings/Rules/<правило>/Presets/`, условия — `SpecialSettings/Conditions/<вид>/Presets/`),
  регистрируется только через `RuleConverters.Add` — он же даёт сериализатору подтипы. Модель условия
  (`SpecialListConditionPreset`) в файл переводят конвертеры самих условий — `V2RuleConversion.ToFile` и
  `ToCondition`, по типу DTO и файловой модели, без проверки типа. Файловые
  модели V2 (`Presets/Models/V2/`) заморожены: меняется DTO — правится конвертер; нужна другая
  файловая модель — bump `PresetFormat.CurrentVersion` + конвертеры новой версии (рецепт в спеке).
  Имена в файле — константы формата: `[XmlType]` на V2-модели правила и условия (тип в `xsi:type`; у условий — `<вид>Condition`),
  `FileTypeName` модели (поле `Type` конверта), элементы списков — `Rule`; имена классов в файл не
  попадают. Спека — `Specs/presets.md`.
- **Устаревшее** — `Legacy/`, фасады `LegacyPresets`/`LegacyListPresets`/`LegacyRulePresets`/
  `LegacyKindPriority`. Снаружи их зовут только `PresetRepository.ListPresets`, V1-конвертеры и
  `KindPrioritySettings.ExposeData`, `SpecialRulesSet.ExposeData` (+ в ATS реализация `ILegacyConditionConverter` и
  `ILegacySpecialRulesReader`, читатели прежних типов правил и `[Obsolete]` файловые типы прежних правил
  черт — `TraitProtectRulePreset` / `TraitCullRulePreset` с их V2-конвертерами, в `Legacy/` интеграции;
  замена правила прежнего типа текущим при загрузке — `ILegacySpecialRule` /
  `LegacySavedSpecialRules.ToCurrent`). Читателей чужих форматов нет и заводить не нужно: условие, чей
  класс эта сборка не знает (сейв другой сборки — в том числе невыпущенной, где условие было записано
  правилом приоритетов) или чей def не разрешился, не читается, правило без него отбрасывается с ошибкой в
  логе, остальные читаются дальше (`ConditionSpecialRule.HasNullDef`). Удаление Legacy = убрать эти
  точки. Что именно совместимо —
  `Specs/save-compatibility.md`.
- Патчи лежат в проекте мода, применяет их `System/HarmonyInit` (`PatchAll` сборки мода). У интеграции
  своих патчей нет; появилась бы — применяла бы сама, со своим Harmony-идентификатором.

## Сборка

Мод — два SDK-style .csproj, `net10.0` (RimWorld 1.7 = .NET 10), ссылается на API через NuGet **`Krafs.Rimworld.Ref` 1.7.\***
(reference-only, игра для сборки не нужна) и **`Lib.Harmony` 3.0.0-\*** (только компиляция; в 1.7 Harmony 3 — отдельный мод
Harmony). Нужен .NET SDK 10.

```bash
dotnet build AnimalSlaughterManager.sln -c Release   # две DLL в 1.7/Assemblies/: мод и интеграция ATS (мод ни на что не ссылается, поэтому одного его проекта мало)
```

Интеграция компилируется против `AnimalTraits.dll` самого ATS (`ATS_MOD_DIR`); без неё решение не собирается — только проект мода `Source/AnimalSlaughterManager/AnimalSlaughterManager.csproj`. Сборка мода от ATS не зависит.

Собранные DLL коммитятся (в `.gitignore` исключены только `**/bin`, `**/obj`, `**/Assemblies/*.pdb|*.xml`). **Перед коммитом — собрать.** Ветка поддерживает только свою версию игры: `1.6/Assemblies` в ней не собираются и не меняются,
они приходят из `release/1.6` вливанием. Правки, которых нет в IL (например nullable-аннотации), оставляют DLL байт-в-байт.

`CopyToGame.bat` — на машине с игрой: копирует `About`, `1.6/Assemblies`, `1.7/Assemblies` (как лежат в рабочей папке — ничего не собирает и git не трогает), `Defs`, `Patches`, `Languages`, `Textures` в папку мода `DEST` из `.env` и запускает игру. `BuildAndCopyToGame.bat` — то же после `dotnet build AnimalSlaughterManager.sln -c Release` (для проверки ещё не закоммиченных изменений). Перед копированием удаляет `DEST` целиком — это должна быть папка самого мода, а не корень Mods.

## Ветки версий

`release/1.6` и `release/1.7` — по ветке на версию игры, и каждая поддерживает только свою: в ветке 1.7 проекты
собирают только `net10.0`, ветвлений по версиям в коде и сборке нет — новые фичи могут выходить только для 1.7.
В ветке 1.7 лежат DLL обеих версий: собственные `1.7/Assemblies` и пришедшие из `release/1.6` `1.6/Assemblies`;
в ветке 1.6 — только 1.6.
- **Фича для 1.6** — два PR, в обе версии: ветка от `release/1.6` вливается в обе, либо у каждой версии своя ветка,
  но в ветку 1.7 подливается `release/1.6`, чтобы принести её DLL. После подливания DLL 1.7 пересобираются в ветке 1.7.
- **Фича только для 1.7** — один PR: ветка от `release/1.7` вливается в неё же.

## Проверенный RimWorld 1.6 API (декомпилировано из Assembly-CSharp)

Декомпилированный исходник — локальный клон `Chillu1/RimWorldDecompiled` (ветка `master`); путь на машине — `RIMWORLD_DECOMPILED` из `.env`. Грепать локально для RimWorld API. Для 1.7 тот же код собирается без ошибок (`Krafs.Rimworld.Ref` 1.7); декомпилировать 1.7 — из `Assembly-CSharp.dll` в корне папки игры, ilspycmd 8.2 на ней падает, нужен 11.x.

- **`Verse.AutoSlaughterManager`**: `configs`, `AnimalsToSlaughter` (патчится Harmony), `CanAutoSlaughterNow`/`CanEverAutoSlaughter` (ВНИМАНИЕ: `CanEverAutoSlaughter` проверяет только `HomeFaction==OfPlayer && !Dryad` — **не** проверяет Animal; гизмо надо гейтить `RaceProps.Animal`). `AutoSlaughterConfig.AnyLimit` зависит ещё от флагов беременных/привязанных — для «задан ли лимит» проверять пять полей `max*` напрямую.
- **`Verse.MapPawns.SpawnedColonyAnimals`** — приручённые животные карты (список, по нему работают движок забоя и счётчики таблицы).
- **`Verse.Window.InnerWindowOnGUI`**: `draggable=true` → `GUI.DragWindow()` без аргументов = окно двигается с любого клика. `draggable=false` + переопределённый `LateWindowOnGUI(Rect)` с `GUI.DragWindow(specificRects)` — точечные зоны перетаскивания.
- **`Verse.TabDrawer.DrawTabs`**: рисует табы на 32px ВЫШЕ baseRect (висят с верхней кромки). Под них резервируется полоса над контентом.
- **`RimWorld.MainTabWindow_Animals.DoWindowContents`**: ванильная кнопка «Управление забоем...» — `new Rect(rect.x, rect.y, Mathf.Min(rect.width, 260f), 32f)`; ширина — литерал в методе, полем не отдаётся, мод повторяет формулу (`Patch_AnimalsTab_Button`).
  Кнопка рисуется через перегрузку `Widgets.ButtonText(Rect, string, bool, bool, bool, TextAnchor?)`; мод скрывает её
  prefix'ом на этой перегрузке — вызов опознаётся по прямоугольнику и подписи (`ManageAutoSlaughter`) на время
  отрисовки вкладки.
- **`Verse.ReorderableWidget`**: `NewGroup` только на Repaint (кэшировать groupID), `Reorderable` — на каждой строке. В non-draggable окне реордер работает без `ClaimDragHandle`.
- **`Verse.TexButton`**: `Search`, `Delete`, `CloseXSmall`, `Copy`, `Paste`, `Suspend`, `Infinity`, `Info`. Нет Save/галочки.
- **`Verse.Widgets`**: `ThingIcon(Rect, ThingDef)`, `ButtonImageWithBG`, `ButtonImage(Rect, Texture2D)`, `ButtonInvisible`, `ButtonText(Rect,string,bool active)` (active=false = серая), `DrawHighlightIfMouseover`, `DrawLineHorizontal/Vertical`, `CheckboxDraw(x,y,active,disabled,size)`, `DrawAltRect`, `ButtonImageFitted`, `DrawBox`, `DrawTextureFast`.
- **`RimWorld.Dialog_MessageBox(text, buttonA, actionA, buttonB)`** — confirm с Yes/No.
- **`RimWorld.Pawn_TrainingTracker.HasLearned(TrainableDef)`** — натренирован ли навык. `TrainableUtility.TrainableDefsInListOrder` — все доступные TrainableDef.
- **Можно ли обучить животных вида навыку — правило самой игры**: статический `RimWorld.Pawn_TrainingTracker.CanAssignToTrain(td, pawnDef, out visible, pawn = null)` (сигнатура в 1.6 и 1.7 одна; тело сверялось по декомпиляции 1.7): теги `untrainableTags`/`trainableTags` расы, особые навыки Odyssey (`specialTrainable`, список расы `specialTrainables`), `defaultTrainable`/`specialTrainable`, `minBodySize`, `requiredTrainability` против `trainability` расы; с `pawn = null` — по `baseBodySize` вида. Отвергает и то, что в списке дрессировки видно с причиной («слишком мал», «недостаточно умён»). Для расы без `trainability` падает — мод такие не спрашивает. Ответ — о виде: животное с катализатором Odyssey (`SentienceCatalyst`) игра оценивает на ступень выше, пометка его не различает. Свою сверку «уровня обучаемости» не писать. «Полностью обучено» (`TrainingGeneralPriorityRule.AllTrained`) считает только умения, доступные самому животному — об этом игра спрашивается с животным (`TrainingApplicabilityHelper.IsApplicableToPawn`: его обучаемость, с катализатором разума, и его размер), и только те, что игра может признать выученными: `Pawn_TrainingTracker.HasLearned` отвечает ложь для умения выше обучаемости животного — тег вопреки обучаемости не помогает; животному, которому не доступно ни одно умение, «полностью» соответствует всегда. Подписи уровней: `Partial` — «Обучено частично, но не полностью» (ключ `CondTrainingPartial` общий с условием особых списков), `PartialOrFull` — «Обучено частично или полностью».
- **Пол и беременность животных вида — правила самой игры** (сигнатуры членов сверены по ref-сборке 1.6 и декомпиляции 1.7, тела — по 1.7): `PawnGenerator` даёт пол только расе с `RaceProperties.hasGenders`, прочие животные — `Gender.None`, кроме животного, чей вид задаёт пол сам (`PawnKindDef.fixedGender` — читается первым); зачатие — только самец (`JobGiver_Mate`: `gender == Male`, `!Sterile()`, `!disableMating`) с самкой (`PawnUtility.FertileMateTarget`: `gender == Female`, `!Sterile()`; `PawnUtility.Mated` зовёт один `JobDriver_Mate`); животное стадии жизни без `LifeStageDef.reproductive` (по умолчанию false) игра считает стерильным (`Pawn.Sterile`) — у ванильных насекомых таких стадий все. `RaceProperties.gestationPeriodDays` ни о чём не говорит: ошибка конфигурации только при значении < 0, на нулевой делит `Hediff_Pregnant`, нулём лишь прячут строку карточки (Lumenlisk). `disableMating` критерием не брать — им запрещают спариваться самцам вида, самку же может покрыть самец другого вида (`canCrossBreedWith`). Всё, что мод читает о поле вида, — `KindSexHelper` (`System/`): `IsSexless(kind)` = `hasGenders == false`; `CanGetPregnant(kind)` = у расы есть пол, она не только самцовая (`forceGender != Male`) и есть репродуктивная стадия; без вида — «нечего помечать». Своих сверок по `gestationPeriodDays` не писать.
- **«Болен»** — `HediffSet.AnyHediffMakesSickThought` (флаг `HediffDef.makesSickThought` + `Visible`); тот же критерий, которым ваниль помечает больных животных в торговле и караване. Сам флаг подходит только для перебора def'ов (список болезней в меню правил).
- **`RimWorld.CompEggLayer`**: `eggProgress` и счётчик оплодотворения приватные; публичны `NextEggType()` (отвечает по счётчику) и `CanLayNow`. `eggProgress` читается рефлексией.
- **`Verse.Hediff_MissingPart`** — отсутствующая конечность.
- **`Verse.GUI.enabled`** — блокирует все контролы (drawn grey + не кликабельны).
- **`Verse.Scribe`**: `LookMode.Deep` оставляет `null` в элементе, чей `Class` не разрешился или чей `ExposeData` бросил; неразрешившийся def (`Scribe_Defs`) даёт `null` — такие элементы мод отбрасывает в PostLoadInit. Отсутствующий в сейве узел списка (`Scribe_Collections.Look` в LoadingVars) оставляет список `null`; порядок вызовов PostLoadInit между объектами игра не гарантирует (`PostLoadIniter` обходит `HashSet`), поэтому приведение настроек вида к его корзинам делается в проходе корневого объекта.

## Animal Traits System (ATS) — интеграция

ATS (`packageId = luved.animaltraits`), Steam-Workshop ID 3652630316. Исходников публично нет; API изучен из декомпиляции DLL: папка мода — `ATS_MOD_DIR` из `.env`, декомпиляция — `ATS_DECOMPILED` из `.env`.

- **Черта ATS — это `HediffDef` с `defName` вида `AnimalTrait_*`** (`AnimalTrait_Common` — маркер «без черт»). Хранится на животном как Hediff (`pawn.health.hediffSet`). Проверка наличия: `hediffSet.HasHediff(def)`.
- **`AnimalTraitExtension`** (`DefModExtension`, namespace `AnimalTraitExtension`): поля `isAnimalTrait`, `traitName`, `inheritChance` (int, %), `IsInheritable => inheritChance>0`, `occurOnlyInAnimals` (список defName рас, `CanOccurInAnimal`). Имя `AnimalTraitExtension` — одновременно namespace: в коде интеграции простое имя — это namespace, тип пишется как `AnimalTraitExtension.AnimalTraitExtension`. Интеграция ссылается на сборку ATS на компиляции (`AnimalTraits.dll`; путь — свойство `AtsModDir`, переменная окружения `ATS_MOD_DIR` или строка `ATS_MOD_DIR` в `.env`). Типы ATS встречаются только в трёх методах `AtsApi` с `NoInlining`, вызываемых лишь при активном ATS: остальная часть интеграции загружается без сборки ATS. Типы ATS в сигнатурах, полях и базовых классах интеграции недопустимы.
- **Сборка ATS одна на обе версии игры** (`1.6/Assemblies/AnimalTraits.dll`, `net472`; тег 1.7 в её `About.xml`) — интеграция компилируется против неё под `net10.0`. На игре 1.7 ссылки этой сборки на UnityEngine перенаправляются на `UnityStubs` (`WaylithClr.AssemblyNameRedirects` в `RimWorld.runtimeconfig.json` игры).
- **Наследуемость — свойство def'а черты, не животного**: при рождении `AnimalTraitAssignmentSystem.CollectInheritableTraits` перебирает хедифы родителей (для бабушек/дедушек шанс ×0.5) и берёт только `hediff.def` — его `inheritChance`, умноженный на глобальный `inheritanceChanceMultiplier`. Пометок «как получена» у хедифа нет, ванильные гены ATS не использует. Фильтр по наследуемости есть только у общего правила приоритетов на набор черт (`TraitGeneralPriorityRule`, `TraitInheritability.Matches(def)`); у правил с одной чертой его нет — для одной черты результат постоянен. `AtsApi.IsInheritable` зовёт готовый `AnimalTraitsGameComponent.GetTraitInheritanceChance(defName)` ATS (внутри уже `inheritanceChanceMultiplier`) и проверяет его переключатель `enableTraitInheritance`.
- **Применимость черты к виду — правило ATS по ThingDef расы, не свойство животного**: `AnimalTraitAssignmentSystem.GetAvailableTraitsForAnimal(pawn)` берёт черту, если вид не исключён для неё в настройках ATS (`AnimalTraitsSettings.animalExclusions` — `AnimalExclusion.animalKindDefName` (несмотря на имя, это defName расы), `noTraitsAtAll` или `forbiddenTraitDefNames`) и `AnimalTraitExtension.occurOnlyInAnimals` пуст или содержит вид. Оба уровня правятся в настройках ATS (вкладки Exclusions и Trait Config; правки Trait Config применяются к расширению def'а сразу), веса ATS на применимость не влияют. `AtsApi.IsTraitApplicableToKind(trait, kind)` повторяет это по ThingDef (сам по себе без кэша; таблица выбора спрашивает его при открытии окна, а строки правил, спрашивающие на каждом кадре, ходят через `TraitApplicabilityMarks` — ответ держится секунду, правка настроек ATS видна в пометках в течение секунды) и только помечает неприменимые черты (колонка «Применимость» в таблице выбора, жёлтый треугольник с восклицательным знаком в строках правил) — не отключает и не фильтрует. Первый сбой вопроса пишется в лог один раз, и до перезапуска игры каждая черта считается применимой. Колонку ATS на вкладке животных прячет сам ATS (`AnimalTraitsSettings.showSpareTraitsColumn`).
- **Цвет черты**: vanilla `HediffDef.isBad` (true→плохая/красная). Модификаторы — во всех стадиях `def.stages` (`statOffsets`/`statFactors`/`capMods`).
- **Свои патчи ATS на авто-забой**: `CanAutoSlaughterNow` (не трогать «щадимых» ATS) и `AnimalsToSlaughter` (досыпает животных с cull-чертами). Наш патч того же геттера подменяет список целиком, поэтому решения ATS переносит в наш список контракт `IExternalForceCullSource`.
- **Без ATS**: def'ов черт нет, и правила, ссылающиеся на черты, при загрузке отбрасываются (см. «Ключевое» ниже).

## Animal Slaughter Manager (`namespace ASM`)

Точки входа мода — в `System/`: `ASMMod` (Mod: регистрация настроек, окно мода), `ASMSettings` (ModSettings: флаг подробного логирования и скрытия ванильной кнопки автозабоя), `HarmonyInit` (применяет Harmony-патчи мода); `GlobalSuppressions` — в корне проекта. Движок, окна и колонки — фичи того же проекта. Интеграция — отдельный проект со своей DLL: ссылается на мод, регистрирует себя из своего `[StaticConstructorOnStartup]` (RimWorld выполняет их по всем загруженным сборкам, классы-наследники `Mod` ищет по всем сборкам мода), так что мод на неё не ссылается и ничего о ней не знает — как и мод-интеграция со стороны (как делается такая — `Docs/Integrations.md`).

Ключевое (спеки — в `Specs/`):
- **`SlaughterListBuilder.Build`** порядок: (1) защита — правила защиты выбирают своих животных (`IProtectRule.SelectProtected`, кандидаты упорядочены по настройкам возраста вида); (2) для каждого вида с хоть одним ванильным лимитом — резка по лимитам корзин (самцы/самки × взрослые/молодые; виду без пола — его две, пола `Gender.None`) и по общему лимиту; (3) обязательный забой по решению чужого мода (`IExternalForceCullSource`); (4) обязательный забой по правилам (`ISpecialRule.Matches`), вне лимитов. Индивидуальная защита и защита правилами перевешивают (3) и (4).
- **Вид без пола — движок и окна** (`KindSexHelper.IsSexless`): в движке две корзины — взрослые и молодые, пола `Gender.None`; это немужские корзины (`CullBucket.Male == false`) с лимитами `maxFemales`/`maxFemalesYoung`, но списки правил и направление возраста у них свои, не самок: `CullBucket.Rules` → `RuleBucket.AdultSexless`/`YoungSexless`. Животное пола, которого у корзин вида нет (самец или самка у вида без пола — такое животное вид задаёт через `PawnKindDef.fixedGender`, `GetBucket` не берёт его ни в одну корзину; `Gender.None` у обычного вида), — только в общем лимите, без правил; защищённое правилом, оно всё равно занимает место общего лимита (общий лимит считает всех защищённых вида). Окно вида показывает такому виду две группы и два списка — «Взрослые» и «Молодые» (`KindPrioritySettings.GetBuckets`/`GetTitle`); таблица-менеджер — прочерки в группах самцов, а виду без беременности (`KindSexHelper.CanGetPregnant == false`) — ещё и в группе «Беременные», без переключателя; подсказка имени вида в таблице (`ASM.SexlessKindTip`) говорит, что списки и порядок возраста у вида свои, а лимиты вида действуют всегда — лимит вида без пола сам включает список мода (`SlaughterListBuilder.ReplacesGameList`: `AnyCustomization` или лимит вида без пола), ведь ванильный забой таких животных считает только в общем лимите. Корзины — перечисление `RuleBucket` (`Common/`) и вопросы о корзине в `RuleBuckets` (`GetBucket` — по двум ключам и для животного вида, `IsAdult`, `IsSexless`); источнику пунктов меню добавления (`IRuleOptionsSource.AddRuleOptions`) передаётся корзина списка, а не два флага. Спеки — `Specs/slaughter-list.md`, `Specs/slaughter-manager-window.md`, `Specs/kind-settings.md`.
- **Вид без пола — беременность и пол особого правила**: Пометки: беременность — у каждого семейства свой код (`PregnancyPriorityRule.GetKindWarning` и `PregnancyCondition.GetKindWarning`, оба варианта у каждого). Ответ правила о виде — `WorksForKind` (у `BasePriorityRule`, `ISpecialRule` и `SpecialListCondition`; у беременности — `KindSexHelper.CanGetPregnant`, у остального и без вида — истина): правило, которого виду не бывает, меню не предлагает вовсе — ни серым (пункт «Беременная» меню правил — только список взрослых самок и только виду с беременностью; пункт меню условий — так же), пресет и вставка буфера отсеивают (`KindPrioritySettings.FromPreset`/`Paste`, `SpecialRulesSet.FromPreset`, `KindSettings.FromPreset`); из сейва правило никуда не девается — строка несёт пометку. Причина скрыть пункт, а не сделать его серым: зачатие у вида невозможно по правилам игры; режим разработчика (Pawns → Add hediff) или другой мод могут дать животному беременность — движок верит хедиффу. Особые правила вида без пола: колонки пола нет — ни в заголовке, ни в строках (`ConditionSpecialRulesSource.HasSexControl`/`ScopeControlsWidth`; `ISpecialRulesSource.DrawHeader` получает вид); правило, пришедшее с областью «Самцы»/«Самки» (новое, замена условия, сейв, пресет), получает «Любой» (`FitScope` по `GenderScopesFor`; после чтения сейва области подгоняет по видам `SlaughterSettings`); жёлтого значка о поле у строки нет — пометка остаётся у самого условия. Ключ в подсказку не уходит непереведённым: точка рисунка переводит сама — проверка по IL сборки в `sexless-animals-check` (переносчики ключей перечислены там). Спеки — `Specs/pregnant-slaughter.md`, `Specs/special-rules.md`, `Specs/presets.md`, `Specs/slaughter-manager-window.md`.
- **Вид без пола — сейв и пресеты**: Формат сейва и пресетов не меняется (dataVersion 1, версия файла 2): списки вида без пола лежат в своих узлах и папках (`priorityAdultSexless`/`priorityYoungSexless`, `AdultSexless`/`YoungSexless`); узлы всех шести списков вида пишутся всегда — пустые тоже, и оба направления без пола — вида (`sexlessPref`/`sexlessYoungPref`) и общие (`globalSexlessPref`/`globalSexlessYoungPref`) — даже со значением по умолчанию, поэтому «в сейве нет узлов вида без пола» значит сейв main. После чтения настройки приводятся к корзинам вида в одном месте — `KindSettings.AfterLoad` (`KindPrioritySettings.FitBuckets` списков, `BasePreferenceSettings.FitBuckets` направлений, `FitScopes` особых правил), зовётся из `SlaughterSettings.ExposeData` в PostLoadInit и не зависит от порядка PostLoadInit; список, оставшийся `null` (узла в сейве нет), становится пустым (`PriorityRuleSet.AfterLoad` — шаг списка после чтения, каким бы проходом его ни принесли). Сейв main: женские списки и направления возраста вида без пола переносятся в его корзины — правила как были, женские направления вида возвращаются к значению по умолчанию (не корзины), общие направления без пола берутся из женских, а те остаются как были; списки самцов отбрасываются — по строке в лог на каждый перенесённый и отброшенный непустой список и на перенос нестандартного направления. Сейв со своими узлами: списки в корзинах, которых у вида нет (самцы/самки вида без пола, корзины без пола у вида с полом), отбрасываются — по строке в лог на каждый непустой; направления не переносятся. Файлы main (версии 1): срез вида без пола конвертеры версии 1 сразу приводят к корзинам вида (`V1KindSlicesHelper.ToOwnBuckets`; вид узнаётся по `AnimalDefName` среза) — списки и направления возраста переходят из женских корзин в его две, списки и направления самцов, которые у такого вида и не действовали, отбрасываются; срез вида с полом и срез вида, которого игра больше не знает, остаются как прочитаны. При применении пресета срез не подгоняется: пресет заполняет только одноимённые корзины вида. Спеки — `Specs/save-compatibility.md`, `Specs/presets.md`.
- **Вызовы по двум флагам** (`(bool male, bool adult)`, `(bool Male, bool Adult)`): в самом моде их никто не зовёт — корзину называет `RuleBucket`. Оставлены семь в `KindPrioritySettings` (`Get`, `Validate`, `Add`, `OpenAddRuleMenu`, `Clear`, `FromPreset`, `ToPreset`) для харнессов набора проверок уровней ниже: они написаны на этих вызовах и собираются против сборки каждого уровня, где их гоняют, — там `RuleBucket` ещё нет. Убирать их нельзя; новые вызовы писать корзиной.
- **Список забоя подменяет ванильный**, когда есть хоть одна настройка мода (`SlaughterSettings.AnyCustomization`) или у вида без пола задан лимит взрослых или молодых (`SlaughterListBuilder.ReplacesGameList`) — такой лимит ванильному списку не по силам; иначе ванильный результат не трогается. Кэш на `ASM_MapComp`; пересчёт — по ванильным `Notify_*` (спавн/деспавн/смена фракции/конфиг) и по любому изменению настроек (`SettingsChangeTracker`).
- **Окно «Менеджер забоя»** (`AnimalsTab/SlaughterManager/`): таблица видов — счётчики, ванильные лимиты и галочка привязанных, трёхзначная колонка беременных, числа защиты, кнопка «Настроить». Спека — `Specs/slaughter-manager-window.md`.
- **Окно настроек вида** (`KindSlaughterSettings/`): вкладки «Приоритеты» (возраст вида + четыре списка правил; виду без пола — две группы и два списка), «Особые правила», «Общие». При закрытии — сообщение о проблемах валидации. Правило может сообщить, что неприменимо к виду (`BasePriorityRule.GetKindWarning`) — жёлтый значок в строке, не проблема валидации; вид получают и `ISpecialRulesSource` (строки и меню особых правил). Особые правила — правила по условию; вид условия —
  свой класс на каждом слое (наследник `SpecialListCondition`, модель, файловая модель, конвертер,
  `IConditionOptionsSource`), правило приоритетов им не становится. Пометки умений у правил и условий —
  общий помощник (см. «Пометки умений»). Спека — `Specs/kind-settings.md`.
- **Правила по хедиффам** (`KindPrioritySettings/Rules/`): вид хедиффа даёт `HediffKind.GetKind` по
  самому определению — болезнь (`makesSickThought`), травма (класс `Hediff_Injury` или
  `Hediff_MissingPart`), имплант (`countsAsAddedPartOrImplant`), эффект (всё остальное). У болезней свои
  классы в `Rules/Disease/`, у остальных видов — общие в `Rules/Hediff/`: `HediffPriorityRule` по одному
  хедиффу (правило по одной травме не различает заживающую и постоянную) и «любой из вида»
  `HediffAnyPriorityRule` — перечисление `HediffAnyKind` в `Rules/Hediff/HediffKind.cs` (Injury,
  LastingInjury, Implant). Травмы дают два правила «любой из вида»: «Ранено» — животное несёт хоть одну
  травму, которая ещё заживает, «Травмировано» — хоть одну постоянную травму (шрам — травма, ставшая
  постоянной, — или отсутствующую часть тела); в меню «Травмировано» стоит после «Ранено». Подменю
  хедиффов — `HediffMenuDefs`, подписи с различением тёзок — `HediffDisplay`; ни то, ни другое не ходит
  по базе def'ов на каждой отрисовке. Файловый тип `Hediff` отклоняет болезнь с ошибкой в логе: правило
  пропускается, условие удаляется. Def'ы, у которых уже есть своё правило или условие, заявляются через
  `IRuleDefsSource`/`IConditionDefsSource` — интеграция так заявляет черты своего мода, мод — беременность
  (`PregnancyRuleDefsSource` в `KindPrioritySettings/Rules/Pregnancy/`, `PregnancyConditionDefsSource` в
  `SpecialSettings/Conditions/Pregnancy/`); подменю хедиффов такие def'ы пропускает. Группы валидации:
  `InjuryRuleGroup` считает два состояния животного (заживающие травмы и постоянные), `ImplantRuleGroup`
  и `HealthRuleGroup` — одно; общая база `HediffSetRuleGroup` (`Validation/Validators/ClosureValidator/`)
  решает один вопрос — осталось ли животное, которого не берут заявки правил выше (правило избыточно,
  когда такого животного нет для него; исчерпывает список, когда его нет ни для какого). Условия особых
  списков по тем же хедиффам — свои классы в `SpecialSettings/Conditions/Hediff/` (`HediffCondition`,
  `HediffAnyCondition` — «Ранено»/«Не ранено» и «Травмировано»/«Не травмировано»; вид хедиффа —
  `HediffConditionKinds.GetKind`, читается как у правил (первым — «даёт плохую мысль»); вид «любого из
  вида» — перечисление `HediffAnyConditionKind` (`HediffConditionKind.cs`, двойник `HediffAnyKind`);
  подменю — `HediffConditionDefs`, подписи — `HediffConditionLabels.GetLabel`): код правил приоритетов
  они не зовут, заявки def'ов читают через `IConditionDefsSource`. Спеки — `Specs/kind-settings.md`,
  `Specs/validation-rules.md`, `Specs/special-rules.md`.
- **Пометки умений** — общий помощник `TrainingApplicabilityHelper` (`System/TrainingApplicabilityHelper.cs`, рядом
  с `DefListCache` — общим помощником меню обоих семейств): им пользуются и правила приоритетов, и
  условия особых списков. Он возвращает то, что диктуется самой игрой по её данным, и о правилах не
  знает: `GetReport(trainable, kind)` — отчёт игры (`AcceptanceReport`: принят; отказ без причины;
  отказ с причиной), `IsApplicableToKind`, `IsTrainableKind`. Отказ без причины игра строит с пустой
  строкой в `Reason`, не с null, — развилка `string.IsNullOrEmpty(report.Reason)`. Подсказка называет
  причину игры: игра ответила с причиной («слишком мал», «недостаточно умён») — общий текст без точки,
  двоеточие и причина игры; отказа без причины (умение исключено для вида) хватает общего текста.
  Текст пометки, срабатывание, смена варианта и подменю выбора — свой код каждого семейства
  (подменю умений делит пункты на белые и серые по тому же ответу игры); то, что определяется
  составом правила (например, проверка дубля по полям правила), общим помощником не делается.
  Спеки — `Specs/kind-settings.md`, `Specs/special-rules.md`.
- **6 настроек возраста×пола** (четыре вида с полом и две вида без пола — взрослые и молодые): глобальные — вкладка «Общие» окна вида, шесть строк (четыре прежних и «Взрослые без пола», «Молодые без пола» — `ASM.AdultSexless`/`ASM.YoungSexless`); смена глобальной спрашивает подтверждение «во всех своих группах» (`ASM.ConfirmGlobalChange`) и записывается только видам, у которых все направления их корзин совпадают с общими (`Matches(other, kind)`) и у которых эта корзина есть; per-kind — на вкладке «Приоритеты». Вид без своих настроек следует глобальным — виду без пола по своим двум корзинам.
- **Ранжирование**: позиция в списке правил = приоритет; животное, не подходящее ни под одно правило, наименее приоритетное (режется первым). Порядок в корзине: ранг по правилам → сигналы (`IPawnSlaughterSignals`: меньше хороших, больше плохих, больные) → возраст по настройке. Общий лимит ранжирует так же, но возраст — всегда старшие первыми.
- **Валидация**: дубликаты и противоречия подсвечиваются (красный фон + Alert). Для тренировок: 2 из 3 состояний — нормально, все 3 или дубликаты — конфликт. Спека — `Specs/validation-rules.md`.
- **Трёхзначная колонка беременных**: Never / Defer / Always. Defer: учитываются в пороге, но забиваются после родов. Яйцекладущие — «беременные» только с оплодотворённым яйцом. Вид без беременности (`KindSexHelper.CanGetPregnant`) — прочерк вместо числа и переключателя. Спека — `Specs/pregnant-slaughter.md`.
- **Индивидуальная защита** — гизмо пешки + колонка на вкладке животных; защищённое животное не забивается никогда и не занимает место в лимите. Спека — `Specs/individual-protection.md`.
- **Скрываемая ванильная кнопка** (`ASMMod.Settings.hideVanillaSlaughterButton`): с включённой настройкой ванильная кнопка «Управление забоем...» не рисуется, кнопка менеджера встаёт на её место. Колонку запасных черт ATS прячет сам ATS (`showSpareTraitsColumn` в его настройках). Спека — `Specs/hidden-elements.md`.
- **Подробное логирование** (`ASMMod.Settings.enableLogging`, по умолчанию выключено): при пересчёте списка забоя с непустым результатом — одним сообщением расклад выбора (`SlaughterSelectionLog` создаётся с флажком настройки; с выключенным ничего не собирает). Под строкой корзины и под строкой общего лимита — кандидаты в порядке выбора, первым — кто режется первым: имя, ранг (значение и номер правила), сигналы, возраст, итог (`SlaughterListBuilder.LogAnimals`); беремённые, закрывающие корзину в режиме Always, помечены вместо ранга.
- **Пресеты**: скоупы All/Kind + два вида списков (`PriorityList` — списки правил приоритетов, `SpecialList` — списки спец-правил; друг к другу не применяются). Папки — по имени значения скоупа, списковые — с подпапкой корзины (приоритетных корзин шесть: четыре вида с полом и `AdultSexless`/`YoungSexless` вида без пола — `PriorityPresetBuckets`). Файлы main читаются, но не пишутся. Окна — по одному на скоуп на общем каркасе `Dialog_PresetBrowser` (зоны — `SearchRow`/`PresetList`/`EntryRow`/`SaveRow`). Хранение — `<persistentDataPath>/AnimalSlaughterManagerPresets/`.
- **Правила с неразрешившимся def'ом** (мод, давший def, выключен) при загрузке и при применении пресета отбрасываются — и в списках приоритетов, и в спец-правилах; то же — условие спец-правила: правило с неразрешившимся условием отбрасывается.

## Типичные правки / грабли

- Гизмо на пешках: обязательно `RaceProps.Animal`.
- Кэш списка забоя: сбрасывать через ванильные `Notify_*` (Postfix); изменения настроек — через `SettingsChangeTracker.Raise()`.
- Смена языка в главном меню перезагружает все def'ы (новые объекты), а статические конструкторы модов не повторяет: список def'ов в статическом поле — и в классе с `[StaticConstructorOnStartup]` — после неё держит старые объекты. Кэшировать списки def'ов через `DefListCache`; менять чужой def (вставить колонку в таблицу) — XML-патчем из `Patches/`, а не из статического конструктора: патчи применяются при каждой перезагрузке, конструктор выполняется один раз за процесс.
- ReorderableWidget: `NewGroup` только на Repaint; колбэк получает `(from,to)` ДО `RemoveAt`.
- Табы рисуются вверх от baseRect на 32px — резервировать полосу.
- Non-draggable окно + `GUI.DragWindow(specificRects)` в `LateWindowOnGUI` — чтобы списки/таблицы не конфликтовали с перетаскиванием.
- `Messages.Message(text, MessageTypeDefOf.NegativeHealthEvent, false)` — красное сообщение. Alert (постоянное) — класс extends `Alert`, автообнаруживается.
- Переводы: новый ключ — константа в `ASMKeys` + строка в обоих `Languages/*/Keyed/ASM.xml`; без строки в файле в интерфейсе появится сырой ключ.
- Код, пришедший из `release/1.6`, под 1.7 может дать предупреждения `CS86xx`: у API 1.7 и у .NET 10 есть nullable-разметка, у ссылок 1.6 её нет. Место проверяется и правится в коде (`!`, `T?`), а не заглушкой; такая правка IL не меняет, поэтому её можно вносить и в ветке 1.6.
- Концы строк: тексты в рабочем дереве — CRLF, только `Checks/**/*.sh` — LF (`.gitattributes`: bash останавливается на CR). После скриптовой правки — `node Checks/Tools/static.js`.
- Текстуры мода лежат под путями `UI/Icons/ASM_<имя>_932daf` (`ASM_ModIcon_932daf`, `ASM_Settings_932daf`, `ASM_Shield_932daf`, `ASM_Warning_932daf`; исходник SVG рядом, PNG — его снимок): `ContentFinder` ищет текстуру по пути во всех загруженных модах, с конца списка к началу, и возвращает первую найденную — путь, совпавший с чужим модом, отдаст обоим модам одну картинку. Новую текстуру называть по этой схеме.

## Тестирование

Проверки лежат в `Checks/` (состав, запуск и карта «харнесс → правило спеки» — `Checks/README.md`). Три слоя, от дешёвого к дорогому:

1. **Статика** — `node Checks/Tools/static.js` и `node Checks/Tools/spec-checks.js`: ключи переводов, оба языка, концы строк рабочего дерева; разделы «Проверка» спек — названные харнессы и сценарии существуют, названные правила есть в своей спеке. Без сборки и игры.
2. **Харнессы вне игры** — `bash Checks/run-all.sh 1.6|1.7 [<харнесс>…]`: консольные проекты, которые ссылаются на настоящие DLL мода и на замены `Assembly-CSharp`, Unity и ATS (`Checks/Stubs/`), вызывают статические конструкторы мода и печатают `ok/FAIL имя: факт` и итог `N checks, M failures`. Для логики: расчёты, правила, приоритеты, сохранение и загрузку, валидацию. Харнесс пишется под ветку: `BUILD FAILED` у харнесса чужой ветки — норма. Для 1.7 нужны .NET 10 SDK и `RIMWORLD_GAME_DIR` в `.env`; `sexless-animals-check` читает декомпиляцию игры — `RIMWORLD_DECOMPILED`.
3. **Прогон в игре** — `node Checks/run-game-check.mjs`: одной командой собирает дерево, кладёт мод в `Mods\` игры, переключает `ModsConfig.xml`, `Prefs.xml` и файл настроек мода, запускает игру через GABS, гоняет сценарии `Checks/lua/` (каждый печатает `FAIL …` и итог `N checks, M failures`), читает ошибки `Player.log` и всегда останавливает игру — только запущенную им самим, чужую не трогает — и возвращает всё как было, конфиги — лишь когда игра не работает вовсе. Для того, чему нужна живая карта. Без `--scenario` — `mod-settings.lua` и `smoke.lua`; `--ats` добавляет Animal Traits System. Игра одна на машину: пока идёт прогон, никто другой её не использует.

Правила:

- Правило спеки о логике получает проверку в харнессе под тем же именем, что правило, в той же задаче; новый харнесс — в `DEFAULT` списка `run-all.sh`, новый сценарий — в `DEFAULT_SCENARIOS` раннера и в таблицу `Checks/README.md`, и спека называет их в своём разделе «Проверка». Поведение на карте — сценарием; правило окна или графики, чему нужен вид, остаётся ручным (мост RimBridgeServer 1.7 не рисует кадры), и в отчёте так и пишут.
- Сломайте одну строку логики — харнесс должен покраснеть: `bash Checks/Mutations/mutate-<набор>.sh <дерево> [1.6|1.7]`; иначе он ничего не проверяет. Мутации — когда менялись логика правил или сам харнесс. Запускатель сначала гоняет харнесс без мутаций (`Tools/baseline.sh`): красный харнесс ловит любую мутацию и ничего не доказывает. Строка, которую ломала мутация, ушла из кода — мутация в том же PR переезжает на новое место или уходит из таблицы с записью в её комментарии: `NOT APPLIED` у запускателя — тоже неудача.
- Перед коммитом с пересобранными DLL: `bash Checks/export-check.sh <дерево> <1.6|1.7>` — DLL в коммите побайтово равна чистой сборке дерева; для 1.7 ещё `bash Checks/jit17.sh` — каждый метод сборок компилируется, как в игре.
- Машина без игры: статика и харнессы 1.6 работают; прогон в игре, харнессы 1.7 и `jit17.sh` — нет.

Компиляция — против `Krafs.Rimworld.Ref`. На машине с игрой сборки из `1.7/Assemblies` проверяются вживую
(игра 1.7, Harmony и Animal Traits System включены): мод копируется в папку мода скриптом, а не `CopyToGame.bat`,
лог — `<папка данных игры>\Logs\Player.log`. Сборки 1.6 в игре не проверяются: установленная версия уже 1.7.
