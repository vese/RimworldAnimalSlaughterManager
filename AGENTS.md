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
                     KindSettings/ (KindPreferenceSettings/, KindPrioritySettings/ — Rules/, Validation/,
                     Presets/; SpecialSettings/ — SpecialRulesSet, SpecialRulesSettings,
                     SpecialSettingsRegistration, Rules/ (ISpecialRule, IProtectRule, ConditionSpecialRule,
                     ConditionCullRule, ConditionProtectRule), Presets/ (ConditionCullRulePreset,
                     ConditionProtectRulePreset, V2Condition…Converter); Presets/),
                     PregnantSlaughter/, IndividualProtection/, GlobalSettings/,
                     Shared/ (KindSex — пол и беременность вида по правилам игры; PreferenceSettings/),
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
                     DefListCache — кэш списка def'ов до перезагрузки def'ов
  Ui/                Dropdown, ReorderableList, ScrollViewLayout, UIConstants, UIIcons
  Translations/      ASMKeys — ключи переводов (1:1 с Languages/*/Keyed/ASM.xml)
Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/ — ATS-интеграция: отдельный проект и DLL,
                                                 ссылается на мод (не наоборот); раскладка та же —
                                                 состав в её README
Checks/                       — автоматические проверки (состав и запуск — Checks/README.md): Harnesses/ (харнессы
                                 вне игры — консольные проекты над настоящими DLL мода и заменами сборок игры, Unity и
                                 ATS из Stubs/), Mutations/ (ломают строку логики — харнесс должен покраснеть),
                                 Data/ (таблицы дефов игры), Tools/ (статика, таблицы), lua/ (сценарии моста),
                                 run-all.sh, run-game-check.mjs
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
  IRuleSetValidator); вкладка «Особые правила» —
  `KindSlaughterSettings/Tabs/SpecialSettings/Interfaces/`; табы окна вида — `KindSlaughterSettings/Tabs/`.
- **Спец-правила вида** (защита + обязательный забой): списки хранит мод — `KindSettings.specialRules`
  (`SpecialRulesSettings`, два списка: `SpecialRulesSet<IProtectRule>` и `SpecialRulesSet<ISpecialRule>`).
  Элементы — правила по условию мода (`ConditionSpecialRule`: условие — любое `BasePriorityRule` списков
  приоритетов плюс область — возраст и пол; `ConditionProtectRule` — защита с `keepCount`
  (`IProtectRule.SelectProtected` — первые подходящих), `ConditionCullRule` — обязательный забой (`Matches`)).
  Условием правила может быть и составное условие — `CompositePriorityRule` (`KindPrioritySettings/Rules/Composite/`):
  несколько условий списков, соединённые «все» или «любое», группы вложены; создаётся и правится в редакторе
  `Dialog_CompositeCondition` (`KindSlaughterSettings/Tabs/SpecialSettings/`) — последний пункт меню «добавить»
  и меню замены условия.
  Интеграция может принести свой тип элемента (`ISpecialRule`, для защиты — `IProtectRule`). Движок спрашивает
  сами элементы — контрактов-источников правил для движка нет. Скрайб — по-прежнему инлайн под лейблами main
  `keepTraits`/`forceCullTraits`; в сейвах main элементы этих списков идут без имени класса; такой список
  читает `Legacy/KindSettings/LegacySavedSpecialRules` (`ILegacySpecialRulesReader.ReadSaveRule`), список
  текущего формата — обычный Scribe; правило прежнего типа (`ILegacySpecialRule`, классы в `Legacy/`
  интеграции) при загрузке заменяется правилом по условию (`LegacySavedSpecialRules.ToCurrent`). На вкладке
  «Особые правила» списки рисует мод (`SpecialRulesListSection<T>`); пункты меню «добавить» (собираются из
  всех `IRuleOptionsSource`), заголовки колонок и строки даёт источник мода `ConditionSpecialRulesSource`;
  интеграция может добавить своё через `ISpecialRulesSource`. Спеки — `Specs/special-rules.md`,
  `Specs/save-compatibility.md`.
- **Список забоя** строит `SlaughterListBuilder` из животных карты и настроек (без `ASM_MapComp`);
  спека — `Specs/slaughter-list.md`.
- **Пресеты**: Settings-модели по скоупу (`AllKindsPreset`/`KindPreset`/`PriorityListPreset`/
  `SpecialListPreset`, база `BasePreset`) с To/FromPreset у владельцев; списковые несут DTO самих
  правил. Файл — `PresetFile` (Version/Scope/Bucket/Type/Content); пишут и читают V2-конвертеры
  (`IPresetConverter<TModel>`), файлы версии 1 читают V1-конвертеры через Legacy. **Правила
  конвертируются по одному**: у каждого типа правила и каждой версии файла свой конвертер
  (`IV2PriorityRuleConverter`/`IV2SpecialRuleConverter`, наследник `V2PriorityRuleConverter<,>`/
  `V2SpecialRuleConverter<,>` рядом с DTO правила; у ванильных — в `Rules/<правило>/Presets/`),
  регистрируется только через `RuleConverters.Add` — он же даёт сериализатору подтипы. Файловые
  модели V2 (`Presets/Models/V2/`) заморожены: меняется DTO — правится конвертер; нужна другая
  файловая модель — bump `PresetFormat.CurrentVersion` + конвертеры новой версии (рецепт в спеке).
  Имена в файле — константы формата: `[XmlType]` на V2-модели правила (тип в `xsi:type`),
  `FileTypeName` модели (поле `Type` конверта), элементы списков — `Rule`; имена классов в файл не
  попадают. Спека — `Specs/presets.md`.
- **Устаревшее** — `Legacy/`, фасады `LegacyPresets`/`LegacyListPresets`/`LegacyRulePresets`/
  `LegacyKindPriority`. Снаружи их зовут только `PresetRepository.ListPresets`, V1-конвертеры и
  `KindPrioritySettings.ExposeData`, `SpecialRulesSet.ExposeData` (+ в ATS реализация `ILegacyConditionConverter` и
  `ILegacySpecialRulesReader`; замена правила прежнего типа текущим при загрузке — `ILegacySpecialRule` /
  `LegacySavedSpecialRules.ToCurrent`). Удаление Legacy = убрать эти точки. Что именно совместимо —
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
- **Можно ли обучить животных вида навыку — правило самой игры**: статический `RimWorld.Pawn_TrainingTracker.CanAssignToTrain(td, pawnDef, out visible, pawn = null)` (сигнатура в 1.6 и 1.7 одна; тело сверялось по декомпиляции 1.7): теги `untrainableTags`/`trainableTags` расы, особые навыки Odyssey (`specialTrainable`, список расы `specialTrainables`), `defaultTrainable`/`specialTrainable`, `minBodySize`, `requiredTrainability` против `trainability` расы; с `pawn = null` — по `baseBodySize` вида. Отвергает и то, что в списке дрессировки видно с причиной («слишком мал», «недостаточно умён»). Для расы без `trainability` падает — мод такие не спрашивает. Ответ — о виде: животное с катализатором Odyssey (`SentienceCatalyst`) игра оценивает на ступень выше, пометка его не различает. Свою сверку «уровня обучаемости» не писать. «Полностью обучено» (`TrainingGeneralPriorityRule.AllTrained`) считает только умения, доступные виду по этому правилу, и только те, что игра может признать выученными: `Pawn_TrainingTracker.HasLearned` отвечает ложь для умения выше обучаемости животного — тег вопреки обучаемости не помогает; виду без единого умения «полностью» соответствует всегда.
- **Пол и беременность животных вида — правила самой игры** (сигнатуры членов сверены по ref-сборке 1.6 и декомпиляции 1.7, тела — по 1.7): `PawnGenerator` даёт пол только расе с `RaceProperties.hasGenders`, прочие животные — `Gender.None`, кроме животного, чей вид задаёт пол сам (`PawnKindDef.fixedGender` — читается первым); зачатие — только самец (`JobGiver_Mate`: `gender == Male`, `!Sterile()`, `!disableMating`) с самкой (`PawnUtility.FertileMateTarget`: `gender == Female`, `!Sterile()`; `PawnUtility.Mated` зовёт один `JobDriver_Mate`); животное стадии жизни без `LifeStageDef.reproductive` (по умолчанию false) игра считает стерильным (`Pawn.Sterile`) — у ванильных насекомых таких стадий все. `RaceProperties.gestationPeriodDays` ни о чём не говорит: ошибка конфигурации только при значении < 0, на нулевой делит `Hediff_Pregnant`, нулём лишь прячут строку карточки (Lumenlisk). `disableMating` критерием не брать — им запрещают спариваться самцам вида, самку же может покрыть самец другого вида (`canCrossBreedWith`). Всё, что мод читает о поле вида, — `KindSex` (`Settings/Shared/`): `IsSexless(kind)` = `hasGenders == false`; `CanGetPregnant(kind)` = у расы есть пол, она не только самцовая (`forceGender != Male`) и есть репродуктивная стадия; без вида — «нечего помечать». Своих сверок по `gestationPeriodDays` не писать.
- **«Болен»** — `HediffSet.AnyHediffMakesSickThought` (флаг `HediffDef.makesSickThought` + `Visible`); тот же критерий, которым ваниль помечает больных животных в торговле и караване. Сам флаг подходит только для перебора def'ов (список болезней в меню правил).
- **`RimWorld.CompEggLayer`**: `eggProgress` и счётчик оплодотворения приватные; публичны `NextEggType()` (отвечает по счётчику) и `CanLayNow`. `eggProgress` читается рефлексией.
- **`Verse.Hediff_MissingPart`** — отсутствующая конечность.
- **`Verse.GUI.enabled`** — блокирует все контролы (drawn grey + не кликабельны).
- **`Verse.Scribe`**: `LookMode.Deep` оставляет `null` в элементе, чей `Class` не разрешился или чей `ExposeData` бросил; неразрешившийся def (`Scribe_Defs`) даёт `null` — такие элементы мод отбрасывает в PostLoadInit.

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

Точки входа мода — в `System/`: `ASMMod` (Mod: регистрация настроек, окно мода), `ASMSettings` (ModSettings: флаг подробного логирования и скрытия ванильной кнопки автозабоя), `HarmonyInit` (применяет Harmony-патчи мода), `GlobalSuppressions`. Движок, окна и колонки — фичи того же проекта. Интеграция — отдельный проект со своей DLL: ссылается на мод, регистрирует себя из своего `[StaticConstructorOnStartup]` (RimWorld выполняет их по всем загруженным сборкам, классы-наследники `Mod` ищет по всем сборкам мода), так что мод на неё не ссылается и ничего о ней не знает — как и мод-интеграция со стороны (как делается такая — `Docs/Integrations.md`).

Ключевое (спеки — в `Specs/`):
- **`SlaughterListBuilder.Build`** порядок: (1) защита — правила защиты выбирают своих животных (`IProtectRule.SelectProtected`, кандидаты упорядочены по настройкам возраста вида); (2) для каждого вида с хоть одним ванильным лимитом — резка по лимитам корзин (самцы/самки × взрослые/молодые) и по общему лимиту; (3) обязательный забой по решению чужого мода (`IExternalForceCullSource`); (4) обязательный забой по правилам (`ISpecialRule.Matches`), вне лимитов. Индивидуальная защита и защита правилами перевешивают (3) и (4).
- **Вид без пола** (`KindSex.IsSexless`): в движке две корзины — взрослые и молодые, пола `Gender.None`; это немужские корзины (`CullBucket.Male == false`): лимиты `maxFemales`/`maxFemalesYoung`, списки правил и направление возраста самок. Животное пола, которого у корзин вида нет (самец или самка у вида без пола — такое животное вид задаёт через `PawnKindDef.fixedGender`, `GetBucket` не берёт его ни в одну корзину; `Gender.None` у обычного вида), — только в общем лимите, без правил; защищённое правилом, оно всё равно занимает место общего лимита (общий лимит считает всех защищённых вида). Окно вида показывает такому виду две группы и два списка — «Взрослые» и «Молодые» (`KindPrioritySettings.GetBuckets`/`GetTitle`); таблица-менеджер — прочерки в группах самцов, а виду без беременности (`KindSex.CanGetPregnant == false`) — ещё и в группе «Беременные», без переключателя. Пометки: `PregnancyPriorityRule.GetKindWarning` (оба варианта), область пола «самцы»/«самки» у вида без пола (`ConditionSpecialRule.GetKindWarning` — она первой, затем пометка условия); серые, но выбираемые пункты — «Беременная» в меню добавления и «Самцы»/«Самки» в меню области. Формат сейва и пресетов не меняется: списки вида без пола лежат в немужских узлах и папках (`priorityAdultFemale`, `AdultFemale`). Спеки — `Specs/slaughter-list.md`, `Specs/pregnant-slaughter.md`, `Specs/slaughter-manager-window.md`, `Specs/kind-settings.md`, `Specs/special-rules.md`.
- **Список забоя подменяет ванильный**, только когда есть хоть одна настройка мода (`SlaughterSettings.AnyCustomization`); иначе ванильный результат не трогается. Кэш на `ASM_MapComp`; пересчёт — по ванильным `Notify_*` (спавн/деспавн/смена фракции/конфиг) и по любому изменению настроек (`SettingsChangeTracker`).
- **Окно «Менеджер забоя»** (`AnimalsTab/SlaughterManager/`): таблица видов — счётчики, ванильные лимиты и галочка привязанных, трёхзначная колонка беременных, числа защиты, кнопка «Настроить». Спека — `Specs/slaughter-manager-window.md`.
- **Окно настроек вида** (`KindSlaughterSettings/`): вкладки «Приоритеты» (возраст вида + четыре списка правил; виду без пола — две группы и два списка), «Особые правила», «Общие». При закрытии — сообщение о проблемах валидации. Правило может сообщить, что неприменимо к виду (`BasePriorityRule.GetKindWarning`) — жёлтый значок в строке, не проблема валидации; вид получают и `ISpecialRulesSource` (строки и меню особых правил). Умения помечает `TrainingApplicability` (`KindPrioritySettings/Rules/Training/`) — вопросом правила игры о виде, без кэша; им же подменю умений делит пункты на белые и серые (серые — те, чья строка правила помечена). Особые правила — правила по условию:
новое правило приоритетов (со своим `IRuleOptionsSource`) автоматически появляется и в меню «добавить»
особых правил. Спека — `Specs/kind-settings.md`.
- **Правила по хедиффам** (`KindPrioritySettings/Rules/`): вид хедиффа даёт `HediffKind.GetKind` по
самому определению — болезнь (`makesSickThought`), травма (класс `Hediff_Injury` или
`Hediff_MissingPart`), имплант (`countsAsAddedPartOrImplant`), эффект (всё остальное). У болезней свои
классы в `Rules/Disease/`, у остальных видов — общие в `Rules/Hediff/`: `HediffPriorityRule` по одному
хедиффу и «любой из вида» `HediffAnyPriorityRule` (только травма и имплант). Подменю хедиффов —
`HediffMenuDefs`, подписи с различением тёзок — `HediffDisplay`; ни то, ни другое не ходит по базе
def'ов на каждой отрисовке. Def'ы, на которых интеграция строит свои правила, она заявляет через
`IRuleDefsSource` — подменю их пропускает. Закрытие трёх видов — общая база `HediffSetRuleGroup`
(`Validation/Validators/ClosureValidator/`): перечень def'ов открыт, «любой из вида» закрывается только
парой «есть / нет» одного хедиффа. Спеки — `Specs/kind-settings.md`, `Specs/validation-rules.md`.
- **Составное условие** (`KindPrioritySettings/Rules/Composite/CompositePriorityRule`): правило списков
  приоритетов, соединяющее другие их условия режимом «все» (`CompositeMode.All`) или «любое» (`Any`); группы
  вложены, вложенная группа создаётся с другим режимом, чем у родительской. Меню списков приоритетов его не
  предлагает — в список приоритетов оно приходит только из пресета (в строке открывает свой редактор); в особых
  правилах его создаёт `Dialog_CompositeCondition` (последний пункт меню «добавить» и меню замены условия):
  правило приходит в список с первым условием и дальше правится в том же окне. `Simplify()` убирает пустые
  группы и группы, оставшиеся с одним условием (корень остаётся группой), — после удаления узла и при закрытии
  окна; правки применяются сразу и поднимают `SettingsChangeTracker`. Без единого условия — «без def»
  (`HasNullDef`), правило с ним удаляется при загрузке; пустая группа внутри — не «без def», правило работает,
  пока её не заполнят. Своих групп и валидаторов у него нет: в закрытии оно не участвует, а дубликаты двух
  одинаковых составных условий корзины помечает общая проверка дублей, если её зарегистрировало другое правило.
  Строке правила —
  `ShortLabel` (режим и число условий), подсказке — `Label` (условия через « и » / « или », группа в скобках).
  Спека — `Specs/special-rules.md`.
- **4 настройки возраста×пола**: глобальные (вкладка «Общие» окна вида — меняет глобальную настройку и перезаписывает её всем видам, у которых уже есть свои настройки); per-kind — на вкладке «Приоритеты». Вид без своих настроек следует глобальным; виду без пола действуют две — немужские.
- **Ранжирование**: позиция в списке правил = приоритет; животное, не подходящее ни под одно правило, наименее приоритетное (режется первым). Порядок в корзине: ранг по правилам → сигналы (`IPawnSlaughterSignals`: меньше хороших, больше плохих, больные) → возраст по настройке. Общий лимит ранжирует так же, но возраст — всегда старшие первыми.
- **Валидация**: дубликаты и противоречия подсвечиваются (красный фон + Alert). Для тренировок: 2 из 3 состояний — нормально, все 3 или дубликаты — конфликт. Спека — `Specs/validation-rules.md`.
- **Трёхзначная колонка беременных**: Never / Defer / Always. Defer: учитываются в пороге, но забиваются после родов. Яйцекладущие — «беременные» только с оплодотворённым яйцом. Вид без беременности (`KindSex.CanGetPregnant`) — прочерк вместо числа и переключателя. Спека — `Specs/pregnant-slaughter.md`.
- **Индивидуальная защита** — гизмо пешки + колонка на вкладке животных; защищённое животное не забивается никогда и не занимает место в лимите. Спека — `Specs/individual-protection.md`.
- **Скрываемая ванильная кнопка** (`ASMMod.Settings.hideVanillaSlaughterButton`): с включённой настройкой ванильная кнопка «Управление забоем...» не рисуется, кнопка менеджера встаёт на её место. Колонку запасных черт ATS прячет сам ATS (`showSpareTraitsColumn` в его настройках). Спека — `Specs/hidden-elements.md`.
- **Подробное логирование** (`ASMMod.Settings.enableLogging`, по умолчанию выключено): при пересчёте списка забоя с непустым результатом — одним сообщением расклад выбора (`SlaughterSelectionLog` создаётся с флажком настройки; с выключенным ничего не собирает). Под строкой корзины и под строкой общего лимита — кандидаты в порядке выбора, первым — кто режется первым: имя, ранг (значение и номер правила), сигналы, возраст, итог (`SlaughterListBuilder.LogAnimals`); беремённые, закрывающие корзину в режиме Always, помечены вместо ранга.
- **Пресеты**: скоупы All/Kind + два вида списков (`PriorityList` — списки правил приоритетов, `SpecialList` — списки спец-правил; друг к другу не применяются). Папки — по имени значения скоупа, списковые — с подпапкой корзины. Файлы main читаются, но не пишутся. Окна — по одному на скоуп на общем каркасе `Dialog_PresetBrowser` (зоны — `SearchRow`/`PresetList`/`EntryRow`/`SaveRow`). Хранение — `<persistentDataPath>/AnimalSlaughterManagerPresets/`.
- **Правила с неразрешившимся def'ом** (мод, давший def, выключен) при загрузке и при применении пресета отбрасываются — и в списках приоритетов, и в спец-правилах; то же — условие спец-правила: правило с неразрешившимся условием отбрасывается (у составного условия — когда def потеряло хотя бы одно из его условий или оно пусто).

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

1. **Статика** — `node Checks/Tools/static.js`: ключи переводов, оба языка, концы строк рабочего дерева. Без сборки и игры.
2. **Харнессы вне игры** — `bash Checks/run-all.sh 1.6|1.7 [<харнесс>…]`: консольные проекты, которые ссылаются на настоящие DLL мода и на замены `Assembly-CSharp`, Unity и ATS (`Checks/Stubs/`), вызывают статические конструкторы мода и печатают `ok/FAIL имя: факт` и итог `N checks, M failures`. Для логики: расчёты, правила, приоритеты, сохранение и загрузку, валидацию. Харнесс пишется под ветку: `BUILD FAILED` у харнесса чужой ветки — норма. Для 1.7 нужны .NET 10 SDK и `RIMWORLD_GAME_DIR` в `.env`.
3. **Прогон в игре** — `node Checks/run-game-check.mjs`: одной командой собирает дерево, кладёт мод в `Mods\` игры, переключает `ModsConfig.xml`, `Prefs.xml` и файл настроек мода, запускает игру через GABS, гоняет сценарии `Checks/lua/` (каждый печатает `FAIL …` и итог `N checks, M failures`), читает ошибки `Player.log` и всегда останавливает игру и возвращает всё как было. Для того, чему нужна живая карта. Без `--scenario` — `mod-settings.lua` и `smoke.lua`; `--ats` добавляет Animal Traits System. Игра одна на машину: пока идёт прогон, никто другой её не использует.

Правила:

- Правило спеки о логике получает проверку в харнессе под тем же именем, что правило, в той же задаче; новый харнесс — в `DEFAULT` списка `run-all.sh`, новый сценарий — в `DEFAULT_SCENARIOS` раннера и в таблицу `Checks/README.md`, и спека называет их в своём разделе «Проверка». Поведение на карте — сценарием; правило окна или графики, чему нужен вид, остаётся ручным (мост RimBridgeServer 1.7 не рисует кадры), и в отчёте так и пишут.
- Сломайте одну строку логики — харнесс должен покраснеть: `bash Checks/Mutations/mutate-<харнесс>.sh <дерево> [1.6|1.7]`; иначе он ничего не проверяет. Мутации — когда менялись логика правил или сам харнесс.
- Перед коммитом с пересобранными DLL: `bash Checks/export-check.sh <дерево> <1.6|1.7>` — DLL в коммите побайтово равна чистой сборке дерева; для 1.7 ещё `bash Checks/jit17.sh` — каждый метод сборок компилируется, как в игре.
- Машина без игры: статика и харнессы 1.6 работают; прогон в игре, харнессы 1.7 и `jit17.sh` — нет.

Компиляция — против `Krafs.Rimworld.Ref`. На машине с игрой сборки из `1.7/Assemblies` проверяются вживую
(игра 1.7, Harmony и Animal Traits System включены): мод копируется в папку мода скриптом, а не `CopyToGame.bat`,
лог — `<папка данных игры>\Logs\Player.log`. Сборки 1.6 в игре не проверяются: установленная версия уже 1.7.
