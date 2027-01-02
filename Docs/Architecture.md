# Устройство мода

Как мод устроен внутри и какие правила устройства держать, когда добавляешь тип, слой или контракт. Поведение — в `Specs/` (карта — в `AGENTS.md`), ссылки типов между фичами — `Features.md`, API игры — `RimworldApi.md`.

## Принципы

Верхний уровень — фичи, внутри фичи — по функциональности. Сервисные контракты регистрируются в
`ServiceRegistry` (`System/`) и резолвятся через `GetServices<T>()`; детали — `Docs/Integrations.md`,
спека — `Specs/integrations.md`.

Точки входа мода — в `System/`: `ASMMod` (Mod: регистрация настроек, окно мода — чекбоксы настроек, строка режима перелёта, ползунки весов измерений сигнала забоя и кнопка «Сброс настроек мода»), `ASMSettings` (ModSettings: флаг подробного логирования, скрытия ванильной кнопки автозабоя, подтверждения изменения общих настроек, показа невозможных пунктов, показа оповещения о конфликтах, учёта сигналов в порядке забоя и веса измерений сигнала — по идентификатору измерения (`SlaughterMeasurement.Id`: болезни — измерение самого ядра, остальные приносят интеграции со своими источниками), в файле одна строка `signalWeights`, 0…1000 %, по умолчанию 100 %; сброс всех настроек к умолчаниям — `Reset`, его спрашивает кнопка окна через `ResetConfirmationHelper`), `ASM_HarmonyInit` (применяет Harmony-патчи мода); `GlobalSuppressions` — в корне проекта. Движок, окна и колонки — фичи того же проекта. Интеграция — отдельный проект со своей DLL: ссылается на мод, регистрирует себя из своего `[StaticConstructorOnStartup]` (RimWorld выполняет их по всем загруженным сборкам, классы-наследники `Mod` ищет по всем сборкам мода), так что мод на неё не ссылается и ничего о ней не знает — как и мод-интеграция со стороны (как делается такая — `Docs/Integrations.md`).

- Патчи лежат в проекте мода, применяет их `ASM_HarmonyInit` (`System/HarmonyInit.cs`, `PatchAll` сборки мода). У интеграции
  своих патчей нет; появилась бы — применяла бы сама, со своим Harmony-идентификатором.

## Контракты

- **Контракты лежат у фичи-потребителя**: движок забоя — `Slaughter/Interfaces/`
  (IExternalForceCullSource, IPawnSlaughterSignals); правила приоритетов —
  `KindPrioritySettings/Rules/` (BasePriorityRule, IRuleOptionsSource, IRuleDefsSource) и `Validation/` (IRuleGroup,
  IRuleSetValidator); особые правила — `SpecialSettings/Rules/` (ISpecialRule, IProtectRule); условия
  особых списков — `SpecialSettings/Conditions/` (SpecialListCondition, IConditionOptionsSource,
  IConditionDefsSource); вкладка «Особые правила» — `KindSlaughterSettings/Tabs/SpecialSettings/Interfaces/`;
  табы окна вида — `KindSlaughterSettings/Tabs/`.

Правило другого типа этим правилом не берётся — у каждого типа правила свои классы на каждом слое (вид, модель для пресетов, файловая модель, конвертер, источник пунктов меню): см. «Два семейства правил».

Заявки def'ов для меню (`IRuleDefsSource`, `IConditionDefsSource`) — в «Правила по хедиффам».

**Названия пунктов меню**: пункт меню добавления, который добавляет общее правило или общее
условие с вариантами «есть»/«нет», назван общим названием того, что правило проверяет, — «Болезни», а не
«Больное» (один вариант прячет противоположный) и не «Больное / Здоровое» (перечисление вариантов). У каждого
общего названия свой ключ перевода `ASM.CondGeneral…` — тот же у правила и у условия того же вида; подписи
вариантов в названии не участвуют, своего кода у названия нет. Пункт уровня обучения назван так же общим
названием — «Уровень обучения» (`ASM.CondTrainingLevel`). Спеки — `Specs/kind-settings.md`, «Названия пунктов общих правил»;
`Specs/special-rules.md`, «Названия пунктов общих условий».

## Два семейства правил

- **Спец-правила вида** (защита + обязательный забой): списки хранит мод — `KindSettings.specialRules`
  (`SpecialRulesSettings`, два списка: `SpecialRulesSet<IProtectRule>` и `SpecialRulesSet<ISpecialRule>`).
  Элементы — правила по условию мода (`ConditionSpecialRule`: условие — `SpecialListCondition`, новое
  правило — `For`; плюс область — возраст и пол); `ConditionProtectRule` — защита с `keepCount`
  (`IProtectRule.SelectProtected` — первые подходящих), `ConditionCullRule` — обязательный забой (`Matches`).
  **Правила разных типов — отдельные классы.** Условие особого правила — отдельное правило особых списков
  (`SpecialSettings/Conditions/`): абстрактный `SpecialListCondition` (метка, `Matches`, область, смена
  варианта, `Clone`, `ToPreset`, уведомление о виде) и класс на каждый вид (`Bond/` — `BondCondition`,
  `Pregnancy/` — `PregnancyCondition`, `Disease/` — `DiseaseCondition` и `DiseaseAnyCondition`,
  `Hediff/` — `HediffCondition` и `HediffAnyCondition`, `Training/` — `TrainingCondition` и
  `TrainingGeneralCondition`, `DragonGenome/` — `DragonGenomeCondition` (геном дракона вида — по расширению вида Vanilla Genetics Expanded, читает `DragonGenomeHelper` в `System/`); у ATS — `TraitCondition`,
  `TraitGeneralCondition`; у Animal Genetics — `GeneticTraitCondition`) со своей моделью для пресетов (`SpecialListConditionPreset` в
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

### Правило и вид животного

- Пометки: беременность — у каждого семейства свой код (`PregnancyPriorityRule.GetKindWarning` и `PregnancyCondition.GetKindWarning`, оба варианта у каждого); геном дракона — так же (`DragonGenomePriorityRule.GetKindWarning` и `DragonGenomeCondition.GetKindWarning`), текст один — «У вида нет генома дракона».
- Правило и условие «Геном дракона» (ASM-0136): варианты «есть»/«нет», def’а не хранят, «дракон» — константа (`GR_DragonGenetic`); ответ о виде даёт `DragonGenomeHelper` (`System/`) — общий помощник двух семейств, как `TrainingApplicabilityHelper`: расширение вида `GeneticRim.DefExtension_Hybrid` ищется по имени типа среди загруженных сборок, поля `dominantGenome`/`secondaryGenome` читаются отражением, оба равнозначны; без Vanilla Genetics Expanded и без расширения — «нет», без исключения. Поведение — `Specs/kind-settings.md`, `Specs/special-rules.md`, «Геном дракона».
- Ответ правила о виде — `WorksForKind` (у `BasePriorityRule`, `ISpecialRule` и `SpecialListCondition`; у беременности — `KindSexHelper.CanGetPregnant`, у генома дракона — `DragonGenomeHelper.IsDragonGenomeKind`, у остального и без вида — истина): правило, которого виду не бывает, меню не предлагает вовсе — ни серым (пункт «Беременность» меню правил — только список взрослых самок и только виду с беременностью; пункт меню условий — так же), пресет и вставка буфера отсеивают (`KindPrioritySettings.FromPreset`/`Paste`, `SpecialRulesSet.FromPreset`, `KindSettings.FromPreset`); из сейва правило никуда не девается — строка несёт пометку.
- Ответ правила о корзине — `IsSuitableFor(RuleBucket)` у `BasePriorityRule` (у беременности — только взрослые самки, у остального — любая): тот же признак, каким меню не предлагает правило списку (`PregnancyRuleOptionsSource` спрашивает само правило), второго нет; пресет, применённый к списку не той корзины, и вставка буфера в такой список правило отсеивают (`KindPrioritySettings.FromPreset` — список другой корзины, срез Kind/All, и без вида тоже; `Paste`), меню, пресет и вставка спрашивают правило об одном и том же.
- Правило может сообщить о виде (`BasePriorityRule.GetKindWarning`; вид получают и `ISpecialRulesSource` — строки и меню особых правил) — поведение и тексты: `Specs/kind-settings.md`, «Инварианты».
- Показ невозможных пунктов (`ASMMod.Settings.showImpossibleItems`, по умолчанию включён; ответ даёт `ImpossibleItemsHelper` в `System/`): настройка меняет только то, что предлагается к выбору — серые умения подменю умений обоих семейств (пункта «Тренировка...» нет виду, которому не обучиться ничему, иначе подменю пусто), серые импланты подменю имплантов обоих семейств (пункта «Имплант...» нет виду, которому игра не даёт поставить ни один имплант) и строки таблицы выбора черт интеграции. Помеченная строка правила или условия остаётся при любом значении: это данные игрока, а пометка — единственное, что говорит, что правилу не соответствует ни одно животное этого вида. Спека — `Specs/impossible-items.md`.
- Особые правила вида без пола: колонки пола нет — ни в заголовке, ни в строках (`ConditionSpecialRulesSource.HasSexControl`/`ScopeControlsWidth`; `ISpecialRulesSource.DrawHeader` получает вид); правило, пришедшее с областью «Самцы»/«Самки» (новое, замена условия, сейв, пресет), получает «Любой» (`FitScope` по `GenderScopesFor`; после чтения сейва области подгоняет по видам `SlaughterSettings`); жёлтого значка о поле у строки нет — пометка остаётся у самого условия.

Спеки — `Specs/kind-settings.md`, `Specs/pregnant-slaughter.md`.

## Пресеты и конвертеры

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

- Окна пресетов — по одному на скоуп на общем каркасе `Dialog_PresetBrowser` (зоны — `SearchRow`/`PresetList`/`EntryRow`/`SaveRow`); папки пресетов читает каркас — при открытии окна и после записи, перезаписи, удаления и применения (`ReloadEntries`), отрисовка только сортирует и фильтрует прочитанное (`Specs/presets.md`, «Чтение папок пресетов»); папки приоритетных списков — по корзине (`PriorityPresetBuckets`, шесть корзин); хранение — `<persistentDataPath>/AnimalSlaughterManagerPresets/`.

## Устаревшие форматы и чтение сейва

- **Устаревшее** — `Legacy/`, фасады `LegacyPresets`/`LegacyListPresets`/`LegacyRulePresets`/
  `LegacyKindPriority`. Снаружи их зовут только `PresetRepository.ListPresets`, V1-конвертеры и
  `KindPrioritySettings.ExposeData`, `SpecialRulesSet.ExposeData` (+ в ATS реализация `ILegacyConditionConverter` и
  `ILegacySpecialRulesReader`, читатели прежних типов правил и `[Obsolete]` файловые типы прежних правил
  черт — `TraitProtectRulePreset` / `TraitCullRulePreset` с их V2-конвертерами, в `Legacy/` интеграции;
  замена правила прежнего типа текущим при загрузке — `ILegacySpecialRule` /
  `LegacySavedSpecialRules.ToCurrent`). Читателей чужих форматов нет и заводить не нужно: условие, чей
  класс эта сборка не знает (сейв другой сборки — в том числе невыпущенной, где условие было записано
  правилом приоритетов) или чей def не разрешился, не читается — правило без него отбрасывает
  `ConditionSpecialRule.HasNullDef`; поведение — `Specs/save-compatibility.md`. Удаление Legacy = убрать
  эти точки.

- **Правила с неразрешившимся def'ом** (мод, давший def, выключен) — и в списках приоритетов, и в спец-правилах — отбрасывает один фильтр `HasNullDef` при чтении сейва и при применении пресета (`…FromPreset`), и запись пресета без имени def строится с пустым def, а не падает на поиске (ASM-0141); поведение — `Specs/save-compatibility.md`, `Specs/special-rules.md` («Мёртвые элементы», «Неразрешившиеся def'ы в пресете»), `Specs/presets.md` («Отсутствующие def'ы»).

- **Индивидуальная защита сейвов до переноса** — `Legacy/IndividualProtection/LegacySavedProtection`: узел `protectedPawnIDs` компонента карты, формат main; зовут его `ASM_MapComp.ExposeData` (чтение) и `ASM_MapComp.FinalizeInit` (перенос в компонент игры `ASM_GameComp`). Удаление = убрать класс, поле компонента карты и вызов переноса.

- После чтения настройки приводятся к корзинам вида в одном месте — `KindSettings.AfterLoad` (`KindPrioritySettings.FitBuckets` списков, `BasePreferenceSettings.FitBuckets` направлений, `FitScopes` особых правил), зовётся из `SlaughterSettings.ExposeData` в PostLoadInit и не зависит от порядка PostLoadInit; список, оставшийся `null` (узла в сейве нет), становится пустым (`PriorityRuleSet.AfterLoad` — шаг списка после чтения, каким бы проходом его ни принесли).

Скрайб списков формата main — в «Два семейства правил».

## Движок забоя

- **Список забоя** строит `SlaughterListBuilder` из животных карты и настроек (без `ASM_MapComp`);
  спека — `Specs/slaughter-list.md`.

- **`SlaughterListBuilder.Build`** порядок: (1) защита — правила защиты выбирают своих животных (`IProtectRule.SelectProtected`; кандидаты упорядочены — `GetProtectedPawns`, `GetKeepPriority`; правило — `Specs/special-rules.md`, «Правило защиты»); (2) для каждого вида с хоть одним ванильным лимитом — резка по лимитам корзин (самцы/самки × взрослые/молодые; виду без пола — его две, пола `Gender.None`) и по общему лимиту; (3) обязательный забой по решению чужого мода (`IExternalForceCullSource`); (4) обязательный забой по правилам (`ISpecialRule.Matches`), вне лимитов. Индивидуальная защита и защита правилами перевешивают (3) и (4).
- **Порядок в корзине и в общем лимите** (`SlaughterListBuilder.SortBucket`) — цепочка: ранг — положение первого совпавшего правила, делённое на число правил корзины (`GetRuleMatches` собирает все совпадения по порядку списка, `GetRuleRank`) → следующие совпавшие правила, по одному сверху вниз (`CompareNextMatches`, `GetMatchPlace`): совпавшее с более верхним держится дольше, у кого следующего не осталось — режется раньше; в общем лимите положения относительные, как ранг, иначе корзины с разными списками несравнимы → сигналы (`CompareSignals`: меньший сигнал животного — взвешенное среднее измерений по весам настроек мода, `SlaughterSignalWeightsHelper`: зарегистрированные источники и болезни — `Diseases`, −1 или 0; при равном сигнале решает возраст), пока включена настройка мода (`IsSignalOrderOn` — `ASMMod.Settings.useSlaughterSignals`) → возраст по настройке корзины (`CompareAge`; в общем лимите — старшие первыми). Расчёт сигналов (`GetSignals`) и строка животного в раскладе выбора (`DescribeRank`: за первым правилом — остальные) от настройки не зависят. Спека — Спеки 6, 7 и 9 `Specs/slaughter-list.md`.

- **Вид без пола** (`KindSexHelper.IsSexless`) — в движке две корзины — взрослые и молодые, пола `Gender.None`; это немужские корзины (`CullBucket.Male == false`) с лимитами `maxFemales`/`maxFemalesYoung`, но списки правил и направление возраста у них свои, не самок: `CullBucket.Rules` → `RuleBucket.AdultSexless`/`YoungSexless`.
- Животное пола, которого у корзин вида нет (самец или самка у вида без пола — такое животное вид задаёт через `PawnKindDef.fixedGender`, `GetBucket` не берёт его ни в одну корзину; `Gender.None` у обычного вида), — только в общем лимите, без правил.
- Корзины — перечисление `RuleBucket` (`Common/`) и вопросы о корзине в `RuleBuckets` (`GetBucket` — по двум ключам и для животного вида, `IsAdult`, `IsSexless`); источнику пунктов меню добавления (`IRuleOptionsSource.AddRuleOptions`) передаётся корзина списка, а не два флага.
- Окно вида показывает такому виду две группы и два списка — «Взрослые» и «Молодые» (`KindPrioritySettings.GetBuckets`/`GetTitle`).
- Подсказка имени вида без пола в таблице — ключ `ASM.SexlessKindTip`; текст — `Specs/slaughter-manager-window.md`.

- **Вызовы по двум флагам** (`(bool male, bool adult)`, `(bool Male, bool Adult)`): в самом моде их никто не зовёт — корзину называет `RuleBucket`. Оставлены семь в `KindPrioritySettings` (`Get`, `Validate`, `Add`, `OpenAddRuleMenu`, `Clear`, `FromPreset`, `ToPreset`) для харнессов набора проверок уровней ниже: они написаны на этих вызовах и собираются против сборки каждого уровня, где их гоняют, — там `RuleBucket` ещё нет. Убирать их нельзя; новые вызовы писать корзиной.

- **Список забоя подменяет ванильный**, когда есть хоть одна настройка мода (`SlaughterSettings.AnyCustomization`) или у вида без пола задан лимит взрослых или молодых (`SlaughterListBuilder.ReplacesGameList`) — такой лимит ванильному списку не по силам; иначе ванильный результат не трогается. Кэш на `ASM_MapComp`; пересчёт — по ванильным `Notify_*` (спавн/деспавн/смена фракции/конфиг) и по любому изменению настроек (`SettingsChangeTracker`). Флажок «Беременные» ванильного окна менеджер не уведомляет (как и флажок привязанных — уведомляют одни поля лимитов): за ним следит патч окна (`Patch_AutoSlaughter_Window`; снимок и сравнение — `GetFlags` и `HasChange` его помощника `PregnantFlagHelper`) и сообщает менеджеру сам.

- **Режим беременных вида** (`PregnantSlaughterSettings.Resolve`) — запись вида, пока ванильный флажок с ней согласован (Always — включён, Never и Defer — выключён; таблица мода пишет их вместе — переключатель строки, кликом и протягиванием, `PregnantSlaughterToggleHelper`), иначе ванильный флажок: действует последнее изменение в любом из двух окон. Записи делает только таблица (`Set`); `FollowVanilla` (из ответа на `Notify_ConfigChanged`, `Patch_Notify`) разворачивает запись вслед за флажком, изменившимся где-то ещё; загрузка карты записей не создаёт, а записи-копии флажка из сейвов прежней версии снимает (`DropVanillaCopies`, `ASM_MapComp.FinalizeInit`) — выбором считают только то, что осталось; вид, чей режим при этом меняется (разошедшаяся с флажком запись — режим флажка, Defer с включённым флажком — Always), называется в строке лога с картой (`LogHelper`, карта передана через `SlaughterSettings.HandDownMap`), записи, равные флажку, — одной строкой со счётом. Спека — `Specs/pregnant-slaughter.md`.

- **Статическое событие не держит карту.** `SettingsChangeTracker` — статический класс; подписка на его `Changed` одна на все карты — статический обработчик `ASM_MapComp` (статический конструктор класса), он берёт карты из `Current.Game.Maps`, помечает их компоненты и ничего не хранит. Экземпляром карты на него не подписываться: игра не деинициализирует карты при смене игры — `Current.Game` только подменяется (другой сейв, новая игра, меню), `MapRemoved` приходит лишь карте, которую игра удалила, а набор компонентов, который `Map.ConstructComponents` делает для читаемой карты, отбрасывается без уведомления, когда компоненты читаются из сейва. Подписанный компонент переживает свою карту и держит её — животных, вещи, сетки. Спека — «Пометка — картам текущей игры», `Specs/slaughter-list.md`; шаги игры — `RimworldApi.md`, «Компоненты карты и смена игры».

- **Индивидуальная защита — свойство животного, а не карты.** Хранилище — `IndividualProtectionStore` (множество ID животных) в компоненте игры `ASM_GameComp` (`Settings/ASM_GameComp.cs`) — одно хранилище на игру, по записи в нём на каждое защищённое животное: игра сама делает компонент для каждой игры — новой и прочитанной из сейва без него (`Game.FillComponents`; def мода не нужен) — и пишет его среди компонентов игры; к карте оно не привязано, животное сохраняет номер вещи на любой карте, в караване, в капсуле и на гравикорабле. Читатели — движок забоя, гизмо и колонка — спрашивают `IndividualProtectionHelper`: он ищет хранилище в текущей игре при каждом вопросе (`Current.Game` подменяется без уведомления, ссылка, держанная с прошлой игры, отвечала бы за прошлую), вне игры защиты нет. Подмену списка защита включает одна своим присутствием — `HasProtectedOnMap`: защищённое животное на другой карте или вне карт список этой карты не подменяет; `SlaughterSettings.AnyCustomization` её не считает. Записи сейвов до переноса (`protectedPawnIDs` в компонентах карт) читает `Legacy/LegacySavedProtection`: при загрузке карты `ASM_MapComp.FinalizeInit` переносит их в хранилище, одной строкой лога с картой и числом, набор карты пустеет, её узел больше не пишется — защита, снятая на другой карте, не возвращается при следующей загрузке. Спека — `Specs/individual-protection.md`. Отладочное действие `IndividualProtectionDebugActions` («ASM / Log individual protection») пишет хранилище одной строкой лога — для сценария прогона в игре. Второе хранилище того же компонента игры — запас перелёта гравикорабля (`GravshipSettingsStore`, `Settings/Gravship/`): копия настроек забоя карты взлёта, взятая при взлёте и отданная карте приземления при посадке по режиму из настроек мода; копия, а не ссылка — карту взлёта с оставленным гравиякорем игра не покидает. Патчам игры (`Slaughter/Patches/Patch_Gravship`) хранилище даёт `GravshipSettingsHelper` — та же схема, что у защиты: искать в текущей игре при каждом вопросе. Спека — `Specs/gravship-settings.md`.

- Подробное логирование (`ASMMod.Settings.enableLogging`, по умолчанию выключено): `SlaughterSelectionLog` создаётся с флажком настройки и с картой (`ASM_MapComp.Recompute`), с выключенным ничего не собирает; расклад выбора для лога собирает `SlaughterListBuilder.LogAnimals`. Что печатается — `Specs/slaughter-list.md`.
- Подтверждение изменения общей настройки (`ASMMod.Settings.confirmGlobalChange`, по умолчанию включено): смена направления на вкладке «Общие» идёт через `GlobalSettingsChangeHelper` — кому достаётся изменение, и спрашивается оно или делается сразу; окно подтверждения — `Dialog_ConfirmGlobalChange` (ванильный `Dialog_MessageBox` с чекбоксом «Больше не показывать»): под текстом — списки видов того же пола, что и корзина, — кому изменение применится и кому нет (`GlobalSettingsChangeHelper.GetKindsByReaching`: вид другого пола не назван ни в одном списке; из тех же последователей и до сдвига общей настройки, что и само изменение, и из видов карты без записи в настройках (животные фракции игрока на карте окна вида, `Map.mapPawns.SpawnedColonyAnimals`; строками по имени — только они: вид без записи и без животного на карте первый список называет числом одной строкой в конце, «Видов без настроек забоя: n» — `GlobalSettingsChangeHelper.GetKindsWithoutSettingsCount` считает такие виды с этой корзиной по строкам таблицы «Менеджера забоя» (`Map.autoSlaughterManager.configs` — там строка на каждый приручаемый вид игры, её заводит сама игра), без видов с записью и названных по имени; запись настроек таким видам не заводится; название первого списка несёт число названных видов вместе с этим числом, второго — число названных; список без названных видов и без этого числа не рисуется и не занимает строк), — рисует окно в одной прокручиваемой области мелким шрифтом, строка вида — одна, окно растёт со списками до десяти строк области — дальше списки прокручиваются, — и не выше экрана); чекбокс выключает настройку и сразу пишет настройки мода (`ModSettings.Write()` — игра пишет их только из своих окон), окно настроек мода включает обратно; пока подтверждение открыто, сменить карту нельзя (`Docs/RimworldApi.md`) — закрывать его из окна вида не нужно. Логики в самой вкладке нет — она передаёт выбор помощнику. Что применяется — `Specs/kind-settings.md`.

## Общие помощники

В `System/` лежит общий код — его используют несколько возможностей мода (элемент окна — в `Ui/`):

- `DefListCache` — кэш списка def'ов до перезагрузки def'ов; им пользуются меню обоих семейств.
- `KindSexHelper` — пол и беременность вида по правилам игры (движок, настройки, окна): `IsSexless(kind)`, `CanGetPregnant(kind)` — `Docs/RimworldApi.md`.
- `DragonGenomeHelper` — несёт ли вид геном дракона (Dragon Genetics даёт его гибридам расширением вида `GeneticRim.DefExtension_Hybrid` мода Vanilla Genetics Expanded): `IsDragonGenomeDef(def)`, `IsDragonGenomeKind(kind)` — отражением по именам, без ссылки на сборку мода; им пользуются правило приоритетов и условие особых списков «Геном дракона».
- `NumericFieldHelper` (`Ui/`) — поле целого числа мода, им пользуются правило и условие по генетической черте и колонка лимита `Max` таблицы менеджера забоя (границы 0 … верх типа).
- `LogHelper` — строки мода в логе игры: `GetLine(map, text)` даёт `[ASM] <карта>: …`, её пишут `Message`, `Warning`, `Error` и `ErrorOnce` (по ключу); каждая строка мода идёт через него — прямого вызова `Log.*` вне помощника нет, тег пишется только в нём (проверяет `Checks/Tools/static.js`). Имя карты — `Map.ToString()` игры, какое ставит её собственный лог. Каждая строка о карте называет её — расклад выбора, строки после чтения сейва или пресета и красные строки: правило старого сейва, которого не узнал ни один читатель, пишет пост-загрузочный проход самого списка (`SpecialRulesSet.ExposeData`, PostLoadInit) — при чтении списка (`LegacySavedSpecialRules.ReadRules`) карта ещё не дана, элемент ждёт в `unreadOfMain`; неудача чтения прогресса формирующегося яйца пишется один раз за сеанс, с картой животного (`Thing.Map`). Без карты (`null`) идут строки, которым карта не дана или которые не о карте: файлы пресетов и преобразователь правила списка, правило и условие по хедиффу, названному болезнью, ошибки интеграций, отладочное действие об индивидуальной защите, отладочные действия проверки генетических черт (протокол сценария прогона: строки сравниваются целиком, без имени карты) — их перечень держит правило «Карта в строке лога» (`Specs/slaughter-list.md`), статика сверяет с ним. Карту настройкам даёт `ASM_MapComp` (`SlaughterSettings.map`), и она идёт вниз методами `HandDownMap`: `SlaughterSettings.HandDownMap` — направлениям карты и каждому виду (`KindSettings.HandDownMap` — спискам и направлениям вида и, через `SpecialRulesSettings.HandDownMap`, обоим особым спискам); настройки вида, созданные позже, получают карту при создании (`GetKindSettings`). Карта хранится полем `map` у того, кто пишет строку, а классы, что только раздают её (`KindSettings`, `SpecialRulesSettings`), её не хранят — у них метод с глаголом, а не свойство только на запись, чьё имя обещало бы прочтение, которого нет. Свои пост-загрузочные проходы этих классов приходят в любом порядке, так что карта должна стоять у каждого раньше любого из них. Вид, чьи настройки не прочитались, Scribe оставляет в словаре как `null` до пост-загрузочного прохода корня: раздача его пропускает, а свежие настройки, которые вид получает по требованию (`GetKindSettings`), делаются уже с картой. Настройкам без карты (вне игры) строка пишется без имени.

- **Пометки умений** — общий помощник `TrainingApplicabilityHelper` (`System/TrainingApplicabilityHelper.cs`, рядом
  с `DefListCache` — общим помощником меню обоих семейств): им пользуются и правила приоритетов, и
  условия особых списков. Он возвращает то, что диктуется самой игрой по её данным, и о правилах не
  знает: `GetReport(trainable, kind)` — отчёт игры (`AcceptanceReport`: принят; отказ без причины;
  отказ с причиной), `IsApplicableToKind`, `IsTrainableKind`. Отказ без причины игра строит с пустой
  строкой в `Reason`, не с null, — развилка `string.IsNullOrEmpty(report.Reason)`. Состав подсказки
  с причиной игры — `Specs/kind-settings.md`, «Строка правила — умение, которому животное этого вида не обучится».
  Текст пометки, срабатывание, смена варианта и подменю выбора — свой код каждого семейства
  (подменю умений делит пункты на белые и серые по тому же ответу игры; показывать ли серые — решает
  настройка мода через `ImpossibleItemsHelper`, общая для всех мест); то, что определяется
  составом правила (например, проверка дубля по полям правила), общим помощником не делается.
  Спеки — `Specs/kind-settings.md`, `Specs/special-rules.md`.
- **Пометки имплантов и болезней** — общий помощник `HediffApplicabilityHelper` (`System/HediffApplicabilityHelper.cs`,
  по образцу пометок умений): им пользуются и правило приоритетов (`HediffPriorityRule.GetKindWarning`,
  `DiseasePriorityRule.GetKindWarning`), и условие особых списков (`HediffCondition.GetKindWarning`,
  `DiseaseCondition.GetKindWarning`). Он возвращает то, что диктует сама игра по своим
  данным — правило вкладки операций: имплант ставится рецептом операции, рецепт предлагается пешке вида, когда
  вид стоит среди пользователей рецепта (`RecipeDef.recipeUsers` или свои `ThingDef.recipes` дефа вида), рецепт
  не «только для человекоподобных» (`humanlikeOnly`) и в теле вида (`RaceProperties.body.AllParts`) есть часть,
  на которую он ставится (`appliedOnFixedBodyParts`, `appliedOnFixedBodyPartGroups`). Имплант без рецепта
  игре нечем поставить — неприменим всякому виду (решение владельца). О болезни (`GetDiseaseReport`) — пути игры:
  инцидент болезней животных (`IncidentDef.diseaseIncident`, работник `IncidentWorker_DiseaseAnimal`, вид не
  человекоподобный, не дриада и из плоти, части `diseasePartsToAffect`), гивер вида
  (`RaceProperties.hediffGiverSets`) и пути, открытые всякой плоти — заражение раны
  (`HediffDefOf.WoundInfection`, `ScariaInfection`), токсичное накопление (`HediffDefOf.ToxicBuildup`) и гниение
  лёгких (`HediffDefOf.LungRot`: вид из плоти с лёгким в теле, животное или человекоподобный); имена этих
  общих путей игра вшила в код, а не в данные, — помощник называет их явно. Пометка вида
  «иммунный к инфекциям» (`RaceProperties.isImmuneToInfections`) закрывает заражение раны, инцидент
  и гниение лёгких; токсичное накопление и гивер — открыты.
  `GetReport(hediff, kind)` — отчёт игры (принят;
  отказ без причины: игра её не называет), `IsApplicableToKind`, `IsImplantableKind` (есть ли виду хоть один имплант),
  `IsReachableByDiseaseKind` (есть ли к виду хоть один путь болезни). Подменю имплантов и подменю болезней каждого
  семейства (`HediffRuleOptionsSource.AddOptionsByApplicability`, `HediffConditionOptionsSource`,
  `DiseaseConditionOptionsSource`) делит пункты на белые и серые по тому же
  ответу, серое выбирается, как серое умение; `WorksForKind` не переопределяется — пресет, вставка и сейв такое
  правило не отсеивают. Спеки — `Specs/kind-settings.md`, `Specs/special-rules.md`, `Specs/impossible-items.md`.
- **Показ невозможных пунктов** — `ImpossibleItemsHelper` (`System/ImpossibleItemsHelper.cs`): один ответ
  настройки мода на вопрос «показывать ли пункт, невозможный для вида» (`IsShown(applicable)`) для подменю
  умений, подменю имплантов и подменю болезней обоих семейств и таблицы выбора черт интеграции; `IsSkillSubmenuOffered(kind)` —
  есть ли у подменю умений вида хоть один пункт, `IsImplantSubmenuOffered(kind)` — у подменю имплантов,
  `IsDiseaseSubmenuOffered(kind)` — у подменю болезней. «Невозможно»
  определяют не он, а игра (`TrainingApplicabilityHelper`, `HediffApplicabilityHelper`) и ATS
  (`AtsApi.IsTraitApplicableToKind`). Без настроек мода (вне игры) невозможное показывается. Спека —
  `Specs/impossible-items.md`.
- **Окна настроек карты** — общий базовый класс `MapWindow` (`Ui/MapWindow.cs`, на нём окно менеджера, окно
  настроек вида, `Dialog_PresetBrowser` со всеми окнами пресетов и таблица выбора черт интеграции): окно
  принадлежит карте, текущей в момент открытия, и закрывается само, как только карта перестаёт быть текущей —
  сверки с событием у игры нет (`Docs/RimworldApi.md`), поэтому раз в кадр в `WindowUpdate`; один проход по стеку
  закрывает все оставшиеся окна сразу. `IsClosedByMapChange` в `PreClose` отличает это закрытие от закрытия
  игроком. Новое окно, показывающее настройки карты, наследует его — иначе его не закрывает ничто, и это ловит
  `mapwindow-check`. Окно, производное от окна игры (подтверждение изменения общей настройки — `Dialog_MessageBox`
  с чекбоксом), наследовать его не может: пока оно открыто, сменить карту нельзя (`Docs/RimworldApi.md`), и
  `mapwindow-check` ждёт его единственным окном не на `MapWindow`. Спека — `Specs/slaughter-manager-window.md`,
  «Смена карты». В `PreClose` окно настроек вида закрывает открытые из него окна пресетов — вида, списка приоритетов, списка
  особых правил: без звука закрытия, при любом закрытии окна; окно пресетов всех настроек открыто из менеджера и остаётся
  (`Specs/presets.md`, «Окно пресетов закрывается вместе с окном настроек вида»).

## Правила по хедиффам

- **Правила по хедиффам** (`KindPrioritySettings/Rules/`): вид хедиффа даёт `HediffKind.GetKind` по
  самому определению — болезнь (`makesSickThought`), травма (класс `Hediff_Injury` или
  `Hediff_MissingPart`), имплант (`countsAsAddedPartOrImplant`), эффект (всё остальное). У болезней свои
  классы в `Rules/Disease/`, у остальных видов — общие в `Rules/Hediff/`: `HediffPriorityRule` по одному
  хедиффу (правило по одной травме не различает заживающую и постоянную) и «любой из вида»
  `HediffAnyPriorityRule` — перечисление `HediffAnyKind` в `Common/HediffAnyKind.cs` (Injury,
  LastingInjury, Implant, Infection, MissingPart, Addiction). Травмы дают два правила «любой из вида»: «Ранено» — животное несёт хоть одну
  травму, которая ещё заживает, «Травмировано» — хоть одну постоянную травму (шрам — травма, ставшая
  постоянной, — или отсутствующую часть тела); в меню «Травмы» стоит после пункта «Раны». Ещё три
  категории — по признакам самого определения хедиффа: «Инфицировано» (`HediffDef.isInfection`),
  «Отсутствует часть тела» (класс `Hediff_MissingPart`), «С зависимостью» (`HediffDef.IsAddiction` — класс
  `Hediff_Addiction`); у каждой варианты «есть»/«нет», клик по строке перебирает их кольцом — «есть», «нет»,
  следующая категория; имплант вне кольца, его клик переворачивает только «есть»/«нет».
  Подменю
  хедиффов — `HediffMenuDefs`, подписи с различением тёзок — `HediffDisplay`; ни то, ни другое не ходит
  по базе def'ов на каждой отрисовке; подменю имплантов делит пункты на белые и серые по ответу игры
  (`HediffApplicabilityHelper`, «Общие помощники»). Отклонение болезни под файловым типом `Hediff` делает конструктор
  правила и условия из модели пресета (`HediffPriorityRule(HediffRulePreset)`,
  `HediffCondition(HediffConditionPreset)`), не конвертер; поведение — `Specs/kind-settings.md`,
  «Болезнь под файловым типом Hediff», `Specs/special-rules.md`, `Specs/presets.md`.
  Def'ы, у которых уже есть своё правило или условие, заявляются через
  `IRuleDefsSource`/`IConditionDefsSource` — интеграция так заявляет черты своего мода, мод — беременность
  (`PregnancyRuleDefsSource` в `KindPrioritySettings/Rules/Pregnancy/`, `PregnancyConditionDefsSource` в
  `SpecialSettings/Conditions/Pregnancy/`); подменю хедиффов такие def'ы пропускает. Группы валидации:
  `InjuryRuleGroup` считает три состояния животного (заживающие травмы, постоянные и отсутствующие части
  тела — третье лежит во втором, `HediffSetRuleGroup.IsPartWithin`), `ImplantRuleGroup`,
  `InfectionRuleGroup`, `AddictionRuleGroup` и `HealthRuleGroup` — одно; правило по одному хедиффу называет
  и оси категорий по признакам определения (`isInfection`, `IsAddiction`), каким бы пунктом меню оно ни
  добавлено; общая база `HediffSetRuleGroup` (`Validation/Validators/ClosureValidator/`)
  решает один вопрос — осталось ли животное, которого не берут заявки правил выше (правило избыточно,
  когда такого животного нет для него; исчерпывает список, когда его нет ни для какого). Условия особых
  списков по тем же хедиффам — свои классы в `SpecialSettings/Conditions/Hediff/` (`HediffCondition`,
  `HediffAnyCondition` — «Ранено»/«Не ранено» и «Травмировано»/«Не травмировано», те же три категории тем же кольцом; вид хедиффа —
  `HediffConditionKinds.GetKind`, читается как у правил (первым — «даёт плохую мысль»); вид «любого из
  вида» — перечисление `HediffAnyConditionKind` (`SpecialSettings/Common/HediffAnyConditionKind.cs`, двойник `HediffAnyKind`);
  подменю — `HediffConditionDefs`, подписи — `HediffConditionLabels.GetLabel`): код правил приоритетов
  они не зовут, заявки def'ов читают через `IConditionDefsSource`; общим остаётся только ответ игры об импланте
  (`HediffApplicabilityHelper`, «Общие помощники») — по нему подменю имплантов делит пункты на белые и серые, а
  условие импланта несёт уведомление строки. Спеки — `Specs/kind-settings.md`,
  `Specs/validation-rules.md`, `Specs/special-rules.md`.

## Валидация списков правил

- **Валидация**: дубликаты и противоречия подсвечиваются (красный фон + Alert). Для тренировок: 2 из 3 состояний — нормально, все 3 или дубликаты — конфликт. Сообщение называет правило, с которым конфликт, подписью его строки в списке с номером в скобках — «Больное» (№ 2) (`RuleNamingHelper`). Спека — `Specs/validation-rules.md`.
- **Сообщение об избыточности** называет только нужные правила выше — которых вместе достаточно, и каждое из них: `RuleGroup.GetNeededClaimers` (`Validation/Validators/ClosureValidator/RuleGroup.cs`) выбрасывает заявки по одной и смотрит, закрыты ли ещё состояния правила. Поэтому группа должна помнить каждую заявку состояния, а не первую: `TrainingRuleGroup` держит на блок список правил (`statuses`) — первое закрывшее блок и каждое ниже, которое его матчит. Правило — «Названные правила в сообщении об избыточности» `Specs/validation-rules.md`, проверяет харнесс набора `named-rules-check`.
- **Множества в сообщении о закрытии**: вслед за сообщением об избыточности или об исчерпании — следующие строки того же сообщения: какие множества закрыты правилами выше и какое закрывает это правило («ничего» у избыточного). Множество — животные, которых отбирает правило; названо подписью закрывшего правила без номера (`RuleNamingHelper.GetSetName`; ключи `ASMKeys.ValidationSetRef`, `ValidationSetsClosedAbove`, `ValidationSetsCloses`, `ValidationSetsClosesNone`); строки множеств собирает `RuleGroup.GetSetsInfo`. Группа передаёт основанию закрывшие правила — `GetClosers` во всех группах, где он заведён: `TrainingRuleGroup` (заявки по навыку и первые закрывшие блоки), беременность и привязанность (два состояния); `HediffSetRuleGroup` и `AnimalTraitSet` отдают `GetAllClaimers` — там каждая заявка и есть закрывшее правило, а метод нужен ещё и для `GetNeededClaimers`; основание само убирает текущее правило — к моменту сообщения об исчерпании оно уже записало свою заявку. Правило — «Множества в сообщении о закрытии» `Specs/validation-rules.md`, проверяет харнесс набора `closed-sets-check`.
- **Замыкание тренировки с видом** знает умения вида: окно правил передаёт вид в валидацию (`IKindRuleGroup`, `RuleValidationContext.Kind`, `PriorityRuleSet.Validate(kind)`), и `TrainingRuleGroup` перебирает животных вида — каждое подмножество умений, которые игра даёт виду (`TrainingApplicabilityHelper.IsApplicableToKind`), как выученное. Правило избыточно, когда ни одно животное до него не доходит, исчерпывающее — когда после него ни одно не остаётся; правило, не берущее ни одного животного вида («Обучено: X» без X; «Обучено частично, но не полностью» у вида с одним умением), пометки не получает. Сообщение об избыточности называет правила выше, которым подходит хотя бы одно животное избыточного, — не только первые взявшие. Без вида и у вида с числом умений больше 20 — прежняя модель по трём блокам и заявкам (`ValidateKindlessClosure`). Дубликат замыкание избыточным не помечает (`RuleGroup.HasTwin` — правило, у которого в группе есть дубль, выше или ниже): о нём говорит одно сообщение о дубле. Кэш результата валидации помнит вид, для которого отвечал (`PriorityRuleSet.IsCacheValid`), а число проблем считается с видом (`GetProblemCount(kind)`) — оповещение и окно правил вида сходятся. Правила — «Умения вида», «Дубликат», «Исчерпание» `Specs/validation-rules.md`, проверяет харнесс набора `training-kind-closure-check`.
