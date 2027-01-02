# Схемы фич

Какие фичи есть в каждом проекте и как они связаны. Фича — папка верхнего уровня (в `Settings/`
и `AnimalsTab/` мода — второй уровень). Рёбра между фичами — ссылки на типы, вычисленные по коду;
подписи поясняют отношение. Поведение — в `Specs/`, контракты — в `Integrations.md`.

Условные обозначения:

- сплошная стрелка — прямая ссылка на тип или вызов;
- пунктирная — через `ServiceRegistry` (мод не знает реализацию), Harmony-патч или обращение к чужому моду;
- синим — контракты (интерфейсы), серым — `Legacy/`, зелёным — точки входа и патчи, жёлтым — RimWorld.

Оглавление: [Проекты мода](#проекты-мода) · [Точки входа и патчи](#точки-входа-и-патчи) ·
[Мод: поток забоя](#мод-поток-забоя) · [Мод: настройки](#мод-настройки) ·
[Мод: пресеты](#мод-пресеты) · [Мод: окна](#мод-окна) ·
[Мод: зависимости фич](#мод-зависимости-фич) ·
[Интеграция ATS](#интеграция-animal-traits-system) ·
[Интеграция Animal Genetics](#интеграция-animal-genetics)

## Проекты мода

На выходе три DLL — сам мод и две интеграции, ATS и Animal Genetics, — в `1.6/Assemblies/` и в `1.7/Assemblies/`, по сборке на версию игры.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart LR
    MOD["Мод — AnimalSlaughterManager.dll<br/>движок забоя · настройки · пресеты<br/>окна и таблица · гизмо · алерт · точки входа<br/>реестр контрактов · Legacy · Ui · Translations"]:::entry
    ATS["Интеграция ATS<br/>…Integrations.AnimalTraitsSystem.dll<br/>черты в правилах приоритетов,<br/>защите и обязательном забое"]
    RW["RimWorld 1.6 и 1.7<br/>авто-забой<br/>вкладка животных<br/>гизмо пешек"]:::vanilla
    ATSM["Animal Traits System<br/>чужой мод"]:::vanilla
    AG["Интеграция Animal Genetics<br/>…Integrations.AnimalGenetics.dll<br/>генетические черты в правилах приоритетов,<br/>в условиях особых списков и в сигналах сортировки забоя"]
    AGM["Animal Genetics<br/>чужой мод"]:::vanilla

    ATS -->|"ссылается на сборку мода:<br/>контракты и базовые классы"| MOD
    MOD -.->|"резолвит реализации<br/>в ServiceRegistry"| ATS
    MOD -->|"Harmony-патчи"| RW
    ATS -->|"ссылается на сборку ATS на сборке;<br/>типы ATS — только при активном ATS"| ATSM
    AG -->|"ссылается на сборку мода:<br/>контракты и базовые классы"| MOD
    MOD -.->|"резолвит реализации<br/>в ServiceRegistry"| AG
    AG -->|"ссылается на сборку Animal Genetics на сборке;<br/>типы AG — только при активном моду"| AGM
    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Точки входа и патчи

Все Harmony-патчи лежат в проекте мода; применяет их один статический конструктор — `ASM_HarmonyInit` (`System/HarmonyInit.cs`).
Патчей у интеграции ATS нет — только саморегистрация в `ServiceRegistry`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart LR
    H["System/HarmonyInit<br/>ASM_HarmonyInit"]:::entry -->|"PatchAll(сборка мода)"| P

    subgraph P["Патчи мода"]
        PA["Slaughter/Patches/Patch_AutoSlaughter<br/>AutoSlaughterManager.AnimalsToSlaughter"]
        PN["Slaughter/Patches/Patch_Notify<br/>Notify_PawnSpawned · Notify_PawnDespawned<br/>Notify_PawnChangedFaction · Notify_ConfigChanged"]
        PW["Slaughter/Patches/Patch_Window<br/>Patch_AutoSlaughter_Window<br/>Dialog_AutoSlaughter.DoWindowContents"]
        PB["AnimalsTab/Buttons/SlaughterManager/<br/>Patch_AnimalsTab_Button<br/>MainTabWindow_Animals.DoWindowContents · Widgets.ButtonText"]
        PG["Gizmos/IndividualProtection/Patch_PawnGizmos<br/>Pawn.GetGizmos"]
        DBG["Settings/IndividualProtection/<br/>IndividualProtectionDebugActions<br/>отладочное действие «ASM / Log individual protection»"]:::entry
        DBGA["Alerts/Settings/KindSettings/KindPrioritySettings/<br/>PriorityRuleProblemsDebugActions<br/>отладочные действия «ASM / Rule problems alert check: …», «ASM / Log rule problems state»"]:::entry
    end

    subgraph RW["RimWorld"]
        ASM["AutoSlaughterManager"]:::vanilla
        DLG["Dialog_AutoSlaughter"]:::vanilla
        TAB["MainTabWindow_Animals"]:::vanilla
        PAWN["Pawn"]:::vanilla
        ALERTS["Alert<br/>(автообнаружение)"]:::vanilla
    end

    PA -->|"подменяет список,<br/>если есть настройки мода<br/>или лимит вида без пола"| ASM
    PN -->|"сбрасывает кэш списка"| ASM
    PW -->|"флажок «Беременные» изменился —<br/>сообщает менеджеру (Notify_ConfigChanged),<br/>чего игра не делает"| DLG
    PB -->|"кнопка «Менеджер забоя»;<br/>скрывает ванильную кнопку, когда та скрыта в настройках"| TAB
    PG -->|"гизмо «Защитить от забоя»<br/>и «Настройки забоя»"| PAWN
    COL["Patches/ASM_PawnTables.xml<br/>Defs/ASM_PawnColumns.xml →<br/>AnimalsTab/IndividualProtection/<br/>PawnColumnWorker_IndivProtection"] -->|"колонка защиты"| TAB
    AL["Alerts/Alert_PriorityRuleProblems"] --> ALERTS
    DBGA -->|"шаг клика"| AL

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Мод: поток забоя

Фича `Slaughter/`. Ванильный геттер списка забоя получает кэш компонента карты; кэш
пересобирается, когда он грязный. Этапы — в `Specs/slaughter-list.md`; расклад выбора пишется в лог
при «Подробном логировании».

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    GET["RimWorld:<br/>AutoSlaughterManager.AnimalsToSlaughter"]:::vanilla
    GET -->|"Patch_AutoSlaughter: подменяет результат,<br/>если есть настройки мода или лимит вида без пола"| CACHE
    DIRTY["Patch_Notify: Notify_* менеджера<br/>SettingsChangeTracker"]:::entry -.->|"dirty"| CACHE

    subgraph SL["Slaughter/"]
        CACHE["ASM_MapComp — компонент карты<br/>settings · dirty · markedForSlaughterPawns"]
        B["SlaughterListBuilder.Build"]
        S1["1. Защита правилами (правила по условию)<br/>SpecialRulesSettings.protectRules → IProtectRule.SelectProtected<br/>защищённые не забиваются, но занимают место в лимитах"]
        S2["2. Лимиты вида<br/>корзины CullBucket «пол × возраст» — виду без пола две (Gender.None),<br/>со своими списками правил и возрастом — CullBucket.Rules, затем общий лимит<br/>порядок: ранг по правилам приоритетов вида →<br/>следующие совпавшие правила → сигнал — среднее значений IPawnSlaughterSignals<br/>(пока включены в настройках мода) → настройка возраста<br/>кандидаты — по PregnantSlaughterSettings вида"]
        S3["3. Обязательный забой чужих модов<br/>IExternalForceCullSource"]
        S4["4. Обязательный забой по правилам (правила по условию)<br/>SpecialRulesSettings.forceCullRules → ISpecialRule.Matches<br/>вне лимитов"]
        OUT["список забоя — markedForSlaughterPawns"]
        LOG["SlaughterSelectionLog<br/>расклад выбора — в лог при «Подробном логировании»<br/>первой называет карту — LogHelper"]
    end

    subgraph IN["Входы Build"]
        P0["животные карты<br/>MapPawns.SpawnedColonyAnimals"]
        P1["ванильные AutoSlaughterConfig видов<br/>лимиты · allowSlaughterPregnant · allowSlaughterBonded"]:::vanilla
        SS["SlaughterSettings — все настройки карты<br/>состав — на схеме «Настройки»"]
        IPSF["IndividualProtectionHelper — защита игры (ASM_GameComp)<br/>исключает животное из кандидатов · HasProtectedOnMap —<br/>есть ли на карте защищённое животное (подмена списка)"]
    end

    P0 --> B
    P1 --> B
    SS --> B
    IPSF --> B
    CACHE -->|"Recompute при dirty"| B
    B --> S1 --> S2 --> S3 --> S4 --> OUT
    KSX["System/KindSexHelper —<br/>пол и беременность вида<br/>по правилам игры"] -->|"вид без пола: его корзины —<br/>взрослые и молодые, Gender.None"| S2
    B -.->|"AddLine · Write"| LOG
    REG["System/ServiceRegistry"] -.->|"реализации контрактов Slaughter/Interfaces/<br/>от интеграций"| SL

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Мод: настройки

Фича `Settings/`. Хранит `Slaughter/ASM_MapComp`, скрайбит инлайн в своём узле — формат сейва main. Запас перелёта гравикорабля (Odyssey) — `Settings/Gravship/`: `GravshipSettingsStore` держит копию настроек забоя карты взлёта (узел `gravshipSettings` компонента игры), `GravshipSettingsHelper` берёт её при взлёте и отдаёт карте приземления при посадке по режиму из настроек мода (`GravshipSettingsMode`, `System/ASMSettings`); перехваты игры — `Slaughter/Patches/Patch_Gravship`. Спека — `Specs/gravship-settings.md`. Веса измерений сигнала забоя — болезни (измерение ядра) и те, что приносят интеграции со своими источниками (`SlaughterMeasurement`; в настройках мода одна строка `signalWeights` — «идентификатор=вес» по идентификаторам: 0…1000 % с шагом 5 %, по умолчанию 100 %): сигнал животного — их взвешенное среднее (`SlaughterSignalWeightsHelper`, `Slaughter/`), важны отношения весов, а не их сумма; в окне настроек мода — по ползунку на измерение (`Listing_Standard.SliderLabeled`), строка черт — только при активном Animal Traits System, генетических черт — только при активном Animal Genetics, болезней — всегда; смена веса и сброс настроек мода пересчитывают список забоя. Спека — `Specs/slaughter-list.md`, «Веса измерений в настройках мода».

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    subgraph ST["Settings/"]
        SS["SlaughterSettings<br/>корень настроек карты · ISettingsProvider<br/>map — чьи это настройки · HandDownMap — вниз, кому писать в лог"]
        GS["GlobalSettings<br/>GlobalPreferenceSettings —<br/>возраст по умолчанию"]
        IP["IndividualProtectionStore — хранилище защиты игры<br/>protectedPawnIDs · хранит ASM_GameComp"]
        GC["Settings/ASM_GameComp.cs<br/>компонент игры — держит хранилище защиты:<br/>одно хранилище на игру, запись — на каждое защищённое животное"]
        GSS["Settings/Gravship/<br/>GravshipSettingsStore — запас перелёта гравикорабля:<br/>копия настроек забоя карты взлёта · stock · Capture · Apply · ExposeData<br/>GravshipSettingsHelper — TakeStock · KeepOrDropStock · DropStock · CaptureFrom · ApplyTo<br/>Common/: GravshipSettingsMode"]
        IPH["Settings/IndividualProtection/IndividualProtectionHelper<br/>Protection · IsProtected · Toggle · HasProtectedOnMap —<br/>спрашивают список забоя, таблица менеджера, гизмо и колонка"]
        PS["PregnantSlaughterSettings<br/>pregnantModes · Resolve · FollowVanilla · DropVanillaCopies<br/>DropVanillaCopies — снимает записи-копии флажка,<br/>вид с изменившимся режимом — в лог с картой"]
        PFH["PregnantFlagHelper<br/>GetFlags · HasChange —<br/>снимок флажков ванильного окна · изменился ли"]
        KS["KindSettings — по ThingDef<br/>Customized"]
        KP["KindPreferenceSettings"]
        KPR["KindPrioritySettings<br/>Common/: RuleBucket · HediffKind · HediffAnyKind · TrainingGeneralType<br/>RuleBucket — 6 корзин × PriorityRuleSet<br/>GetBuckets · GetTitle — виду без пола две"]
        SR["SpecialRulesSettings<br/>protectRules · forceCullRules<br/>— SpecialRulesSet"]
        SRC["SpecialSettings/Rules/:<br/>ConditionSpecialRule — For (новое правило) · FitScope<br/>ConditionProtect/ (keepCount) · ConditionCull/"]
        SRCN["SpecialSettings/Conditions/:<br/>SpecialListCondition · IConditionOptionsSource · IProtectOnlyConditionSource · IConditionDefsSource<br/>Bond/ · Pregnancy/ · Disease/ · Hediff/ · Training/ · Unconditional/<br/>— условия особых списков, класс на вид"]
        SREG["SpecialSettingsRegistration<br/>— источники условий, V2-конвертеры"]
        TRK["SettingsChangeTracker<br/>Raise() при любом изменении<br/>Changed → один статический обработчик ASM_MapComp<br/>→ dirty карт Current.Game"]
        SH["Shared/PreferenceSettings<br/>BasePreferenceSettings · PreferenceSettingsEditor<br/>SlaughterPreference · AgeScope · GenderScope"]
        KSS["System/KindSexHelper<br/>пол и беременность вида —<br/>по правилам игры"]
        IIH["System/ImpossibleItemsHelper<br/>показ невозможных пунктов —<br/>ответ настройки мода<br/>(умения, импланты, болезни, черты)"]
    end

    subgraph LEG["Legacy/"]
        LSP["IndividualProtection/<br/>LegacySavedProtection — protectedPawnIDs карт<br/>сейвов до переноса: только читает"]
    end

    SS --> GS & PS & KS
    GC --> IP
    GC --> GSS
    GSS -.->|"копия настроек карты взлёта становится<br/>настройками карты приземления (Apply, по режиму)"| SS
    IPH -.->|"читает и пишет"| IP
    LSP -.->|"записи карты уходят в хранилище<br/>при загрузке карты (ASM_MapComp.FinalizeInit)"| IP
    PFH -.->|"флажок вида изменился —<br/>запись следует за ним<br/>(FollowVanilla, через Notify_ConfigChanged)"| PS
    KS --> KP & KPR & SR
    SR --- SRC & SRCN
    SREG -.->|"регистрирует источники условий и V2-конвертеры"| SRCN
    SRC -->|"условие — SpecialListCondition"| SRCN
    GS --> SH
    KP --> SH

    subgraph RU["KindPrioritySettings/Rules/ — ванильные правила"]
        BR["BasePriorityRule — правило приоритетов<br/>Matches · WorksForKind · IsSuitableFor · ToPreset · RuleGroupTypes · Validators"]
        RB["BondPriorityRule<br/>BondRuleGroup<br/>BondRuleOptionsSource"]
        RD["DiseasePriorityRule<br/>DiseaseAnyPriorityRule<br/>HealthRuleGroup"]
        RH["HediffPriorityRule · HediffAnyPriorityRule · HediffDisplay · HediffMenuDefs · HediffKindExtensions<br/>InjuryRuleGroup · ImplantRuleGroup · InfectionRuleGroup · AddictionRuleGroup<br/>HediffRuleOptionsSource<br/>HediffApplicabilityHelper (в System/) — правилу игры об импланте, болезни и виде"]
        RP["PregnancyPriorityRule<br/>PregnancyRuleGroup · PregnancyRuleOptionsSource · PregnancyRuleDefsSource<br/>PregnancyAndEggUtility"]
        RT["TrainingPriorityRule · TrainingGeneralPriorityRule<br/>TrainingApplicabilityHelper (в System/) — правилу игры о виде<br/>TrainingRuleGroup · TrainingRuleOptionsSource"]
        OPT["IRuleOptionsSource · IRuleDefsSource<br/>опции меню «Добавить условие» —<br/>общие правила названы общим названием;<br/>def'ы интеграции — вне подменю хедиффов"]:::contract
    end

    KPR -->|"PriorityRuleSet.rules"| BR
    BR --- RB & RD & RH & RP & RT
    KPR -->|"OpenAddRuleMenu: GetServices"| OPT

    subgraph VA["KindPrioritySettings/Validation/"]
        CTX["RuleValidationContext"]
        V0["HediffSetRuleGroup<br/>закрытие хедиффов одного вида"]
        V1["DuplicateValidator"]
        V3["SetClosureValidator<br/>IRuleGroup · RuleGroup"]:::contract
        V4["RuleNamingHelper<br/>имя правила и множества в сообщении валидации"]
    end

    KPR -->|"Validate"| CTX
    CTX --> V1 & V3
    V1 & V3 --> V4
    RD & RH -.->|"группы наследуют"| V0

    subgraph AT["Интеграция ATS"]
        A1["TraitPriorityRule<br/>TraitGeneralPriorityRule<br/>AnimalTraitSet<br/>TraitRuleOptionsSource · TraitRuleDefsSource"]
        A2["Legacy/: TraitProtectRule · TraitCullRule ·<br/>TraitRule — чтение сейвов прежних типов;<br/>TraitProtectRulePreset · TraitCullRulePreset —<br/>прежние файловые типы"]:::legacy
        A3["Conditions/Trait/:<br/>TraitCondition · TraitGeneralCondition<br/>TraitConditionOptionsSource · TraitConditionDefsSource — условия-черты"]
        A4["TraitSpecialRulesSource —<br/>только уведомление"]
    end

    A1 -.->|"расширяют"| BR
    A1 -.->|"реализует"| OPT
    A2 -.->|"при загрузке — правила по условию"| SR
    A3 -.->|"условия в меню «добавить»"| SRCN
    A4 -.->|"уведомление без ATS"| SR
    KPR -->|"какие корзины показывает виду"| KSS
    RT -->|"пункты подменю умений:<br/>показывать ли серые"| IIH
    RH -->|"пункты подменю имплантов и болезней:<br/>показывать ли серые"| IIH
    SRCN -->|"TrainingConditionOptionsSource:<br/>пункты подменю умений"| IIH
    SRCN -->|"HediffConditionOptionsSource:<br/>пункты подменю имплантов"| IIH
    SRCN -->|"DiseaseConditionOptionsSource:<br/>пункты подменю болезней:<br/>показывать ли серые"| IIH
    SH -->|"строки возраста: виду без пола две"| KSS
    SRC -->|"колонки пола нет<br/>у вида без пола (HasSexControl)"| KSS
    RP -->|"пометка условия; пункта меню нет, пресет и вставка буфера отсеивают,<br/>если виду не бывает (WorksForKind)<br/>или корзине не подходит (IsSuitableFor)"| KSS

    classDef contract fill:#e8f0fe,stroke:#4285f4,color:#1a73e8;
    classDef legacy fill:#f1f3f4,stroke:#9aa0a6,color:#5f6368,stroke-dasharray:4 3;
```

### Качество гибрида (Vanilla Genetics Expanded)

Правило приоритетов «Качество гибрида» и условие особых списков с тем же названием читают качество гибрида мода Vanilla Genetics Expanded через отражение, без ссылки на мод: виду положено качество, когда в `comps` его расы есть `CompProperties` с классом `GeneticRim.CompHybrid` (по полному имени), качество животного — поле `quality` его компонента этого класса, перечисление игры `QualityCategory`. Направления — «Качество не ниже «{ступень}»» и «Качество ниже «{ступень}»», клик по подписи меняет направление; уровень выбирается в строке списком шести ступеней игры (плохо … легенда) с подписями игры, качества сравниваются по порядку перечисления. Пункт меню предлагается только виду с компонентом, во всякой корзине — у вида без пола тоже; правило из сейва виду без компонента остаётся в списке с жёлтым значком и подсказкой, срабатывание — «нет», без исключения. Сейв — `above` и `quality`; пресеты — файловые типы `HybridQuality` и `HybridQualityCondition`, версию формата не поднимают. Группа валидации: дубль, избыточность по направлению и уровню, исчерпание — «ниже A» + «не ниже B» при A ≥ B. Правила и условие — свои классы на каждом слое, общий код не выносят; общий только читатель (`System/HybridQualityHelper.cs`). Спеки — `Specs/kind-settings.md`, `Specs/special-rules.md`, `Specs/validation-rules.md` («Спека 12»), `Specs/presets.md`, `Specs/save-compatibility.md`.

## Мод: пресеты

Фича `Presets/` хранит и конвертирует; модели-владельцы — в `Settings/` (и у интеграций).
Правила конвертируются по одному: конвертер для каждой версии файла лежит рядом с DTO правила.
Спека — `Specs/presets.md`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    U1["Dialog_SlaughterManager"] -->|"«Управление пресетами...»"| D1
    U2["окно вида: шапка"] -->|"«Пресеты для вида...»"| D2
    U3["окно вида: список правил корзины"] -->|"«Пресеты...»"| D3
    U4["вкладка «Особые правила»: список"] -->|"«Пресеты...»"| D4

    subgraph WIN["Presets/Windows/"]
        BASE["Dialog_PresetBrowser<br/>SearchRow · PresetList · EntryRow · SaveRow"]
        D1["Dialog_SettingsPresetBrowser<br/>All"]
        D2["Dialog_KindSettingsPresetBrowser<br/>Kind + All"]
        D3["Dialog_KindPrioritiesListPresetBrowser<br/>PriorityList + Kind + All"]
        D4["Dialog_SpecialSettingsListPresetBrowser<br/>SpecialList + Kind + All"]
    end

    D1 & D2 & D3 & D4 ---|"наследуют"| BASE
    BASE ---|"наследует"| MW["Ui/MapWindow<br/>окно настроек карты: закрывается,<br/>когда карта перестаёт быть текущей"]

    subgraph PR["Presets/"]
        REPO["PresetRepository<br/>ListPresets · Save · Delete · Read*"]
        SER["PresetSerializer<br/>PresetFile: Version · Scope · Bucket · Type · Content"]
        CF["Converters/<br/>PresetConverterFactory → IV1 · IV2"]
        RC["Converters/<br/>RuleConverters — регистрация конвертеров правил<br/>V2RuleConversion — конвертер по типу DTO<br/>(запись) и файловой модели (чтение)"]
        M2["Models/V2/<br/>файловые модели V2* — замороженный формат"]
        SCOPE["Common/<br/>PresetScope · PresetFormat"]
        STORE["IO/<br/>IPresetStore → FilePresetStore"]
        IFACE["Interfaces/<br/>IPresettable"]
    end

    DISK[("папки All/ · Kind/<br/>PriorityList/корзина/ · SpecialList/вид/")]
    REG["System/ServiceRegistry"]
    LG["Legacy/Presets<br/>LegacyPresets · LegacyListPresets · LegacyRulePresets"]:::legacy
    RCR["конвертеры правил и условий — рядом с их DTO<br/>мод: Rules/<правило>/Presets/V2<правило>Converter,<br/>SpecialSettings/Rules/<правило>/Presets/V2Condition…RuleConverter,<br/>SpecialSettings/Conditions/<вид>/Presets/V2<вид>ConditionConverter<br/>ATS: Rules/Trait/Presets/, SpecialRules/*/Trait/Presets/,<br/>SpecialSettings/Conditions/Trait/Presets/"]

    subgraph OWN["Settings/ — модели и их владельцы"]
        M1["AllKindsPreset<br/>SlaughterSettings.ToPreset · FromPreset"]
        M3["KindPreset<br/>KindSettings.ToPreset · FromPreset"]
        M4["PrioritySettingsPreset · PriorityListPreset<br/>KindPrioritySettings (IPresettable)"]
        M5["SpecialListPreset<br/>весь список: SpecialRulesSet.ToPreset · FromPreset"]
        M6["SpecialSettings/Rules/<правило>/Presets/:<br/>ConditionCullRulePreset · ConditionProtectRulePreset<br/>и их V2-конвертеры;<br/>файловые V2ConditionCullRulePreset · V2ConditionProtectRulePreset<br/>(Presets/Models/V2/)"]
        M7["SpecialSettings/Presets/: SpecialListConditionPreset;<br/>Conditions/<вид>/Presets/:<br/><вид>ConditionPreset — модель условия, его V2-конвертер;<br/>файловые V2<вид>ConditionPreset"]
    end

    BASE -->|"все операции"| REPO
    REPO --> STORE --> DISK
    REPO -->|"читать и писать файл"| SER
    REPO -->|"по версии файла"| CF
    CF -.->|"резолвит конвертеры"| REG
    CF -->|"V2: каждое правило — своим конвертером"| RC
    CF -->|"V1: старые форматы"| LG
    RC -->|"DTO ↔ V2-модель"| M2
    RCR -.->|"RuleConverters.Add: под контракт версии<br/>и в общий список файловых моделей"| RC
    SER -->|"подтипы — файловые модели<br/>зарегистрированных конвертеров"| RC
    REPO --> M1 & M3 & M4 & M5 & M6
    REPO -.->|"листинг v1-папок"| LG
    M4 & M5 & M6 -.->|"DTO правил"| RCR
    M6 -.->|"DTO условий"| M7
    M7 -.->|"DTO условий"| RCR

    classDef legacy fill:#f1f3f4,stroke:#9aa0a6,color:#5f6368,stroke-dasharray:4 3;
```

## Мод: окна

Фичи `AnimalsTab/` (кнопка, колонка, менеджер, окно вида) и `Gizmos/`. Спеки —
`Specs/slaughter-manager-window.md`, `Specs/kind-settings.md`, `Specs/hidden-elements.md` и `Specs/impossible-items.md`
(чекбокс окна настроек мода; сам помощник — в схеме «Мод: настройки»).

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    TAB["MainTabWindow_Animals<br/>вкладка животных"]:::vanilla
    PAWN["Pawn.GetGizmos"]:::vanilla
    SET["System/ASMMod · ASMSettings<br/>окно настроек мода — чекбоксы настроек, строка режима перелёта,<br/>ползунки весов измерений сигнала забоя, кнопка «Сброс настроек мода»"]:::entry

    subgraph AT["AnimalsTab/"]
        BTN["Buttons/SlaughterManager/<br/>Patch_AnimalsTab_Button"]:::entry
        COL["IndividualProtection/<br/>PawnColumnWorker_IndivProtection"]
        MGR["SlaughterManager/<br/>Dialog_SlaughterManager"]
        TBL["SlaughterManager/Elements/<br/>SlaughterTable · SlaughterTableHeader<br/>SlaughterTableRow · SlaughterRowHelper · SlaughterColumns"]
        KD["SlaughterManager/KindSlaughterSettings/<br/>Dialog_KindSlaughterSettings · BaseSettingsTab"]
        T1["Tabs/KindSlaughterPriorities<br/>KindSlaughterPrioritiesTab"]
        T2["Tabs/SpecialSettings<br/>SpecialSettingsTab · SpecialRulesListSection<br/>SpecialSettingsTabRegistration — источник правил мода"]
        T3["Tabs/GeneralSettings<br/>GeneralSettingsTab · GlobalSettingsChangeHelper"]
        CGC["SlaughterManager/KindSlaughterSettings/<br/>Dialog_ConfirmGlobalChange —<br/>Dialog_MessageBox игры + списки видов + чекбокс"]
        IFS["Tabs/SpecialSettings/Interfaces<br/>ISpecialRulesSource"]:::contract
        CSR["Tabs/SpecialSettings/<br/>ConditionSpecialRulesSource — пункты меню<br/>(из IConditionOptionsSource), заголовки, строки;<br/>замена условия — ConditionSpecialRule.WithConditions"]
        RCH["Tabs/<br/>ResetConfirmationHelper — спрашивает перед сбросом,<br/>пока сбрасывать есть что"]
    end

    subgraph GZ["Gizmos/IndividualProtection"]
        GZP["Patch_PawnGizmos"]:::entry
    end

    subgraph AL["Alerts/"]
        ACP["Alert_PriorityRuleProblems"]
        MKH["MapKindProblemsHelper<br/>перечень «карта — вид — число проблем»<br/>по картам игры и текст оповещения"]
    end

    TAB --> BTN -->|"«Менеджер забоя»"| MGR --> TBL
    TBL -->|"«Настроить»"| KD
    TAB ---|"колонка защиты:<br/>Patches/ASM_PawnTables.xml"| COL
    SET -.->|"hideVanillaSlaughterButton"| BTN
    T3 -.->|"confirmGlobalChange"| SET
    SET -.->|"showRuleProblemsAlert"| ACP
    ACP -->|"клик — окно настроек вида: без открытого окна — первый вид с проблемами (карта первой записи перечня, переход, если она не текущая), при открытом окне — следующий"| KD
    T3 -->|"изменение общей настройки —<br/>спрашивается, пока настройка включена"| CGC
    CGC -.->|"чекбокс «Больше не показывать»:<br/>confirmGlobalChange = false"| SET
    BTN -.->|"с включённой настройкой ванильная кнопка не рисуется"| TAB
    PAWN --> GZP
    GZP -->|"«Настройки забоя»"| KD
    KD --> T1 & T2 & T3
    MW["Ui/MapWindow<br/>окно настроек карты: закрывается,<br/>когда карта перестаёт быть текущей"]
    MGR & KD -->|"наследуют"| MW
    T2 -->|"GetServices"| IFS
    CSR -->|"реализует"| IFS
    T1 & T2 -->|"кнопки сброса шапки"| RCH
    SET -->|"«Сброс настроек мода»"| RCH
    RCH -->|"Dialog_MessageBox.CreateConfirmation"| MSG["Dialog_MessageBox игры"]:::vanilla

    subgraph USE["Что читают и что открывают окна"]
        CFG["ванильные AutoSlaughterConfig<br/>лимиты → Notify_ConfigChanged;<br/>allowSlaughterBonded · allowSlaughterPregnant — без уведомления"]:::vanilla
        DLG["Dialog_AutoSlaughter<br/>ванильное окно «Управление забоем»"]:::vanilla
        IPS["IndividualProtectionHelper →<br/>IndividualProtectionStore<br/>«Защитить от забоя»"]
        PS["PregnantSlaughterSettings<br/>режим беременных"]
        PTH["PregnantSlaughterToggleHelper<br/>переключатель беременных строки:<br/>клик и протягивание"]
        SLB["SlaughterListBuilder<br/>CountProtectedByRules<br/>CountIndividuallyProtected"]
        KPR["KindPrioritySettings<br/>KindPreferenceSettings"]
        GPS["GlobalPreferenceSettings<br/>и все KindPreferenceSettings"]
        ASEC["ATS: TraitSpecialRulesSource —<br/>только уведомление"]
        PD1["Dialog_SettingsPresetBrowser<br/>(All)"]
        PD2["Dialog_KindSettingsPresetBrowser<br/>(Kind + All)"]
        PD3["Dialog_KindPrioritiesListPresetBrowser<br/>(PriorityList + Kind + All)"]
        KSX["System/KindSexHelper<br/>пол и беременность вида"]
    end

    TBL -.->|"лимиты, галочка привязанных"| CFG
    TBL -->|"прочерки: самцы у вида без пола,<br/>беременные у вида без беременности"| KSX
    T1 -->|"две группы и два списка<br/>виду без пола"| KSX
    CSR -->|"область пола — только «Любой»<br/>у вида без пола"| KSX
    COL -->|"галочка"| IPS
    GZP -->|"«Защитить от забоя»"| IPS
    TBL -->|"нажатие и ведение над значком:<br/>шаг цикла, режим пройденной строки"| PTH
    TBL --> PS
    PTH -->|"Set: запись вида"| PS
    PTH -->|"режим Always / Never / Defer<br/>пишет allowSlaughterPregnant"| CFG
    DLG -->|"флажок «Беременные»: вид без записи,<br/>последнее изменение после записи"| PS
    TBL --> SLB
    ACP -->|"GetProblems: карты игры,<br/>текущая карта первой; GetExplanationLines; IsMapView"| MKH
    MKH -->|"CountProblems"| KPR
    T1 --> KPR
    T3 --> GPS
    IFS -.->|"реализует"| ASEC
    MGR -->|"«Управление пресетами...»"| PD1
    KD -->|"«Пресеты для вида...»"| PD2
    T1 -->|"«Пресеты...» корзины"| PD3

    classDef contract fill:#e8f0fe,stroke:#4285f4,color:#1a73e8;
    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Мод: зависимости фич

Сводка по папкам верхнего уровня: кто кого использует (вниз по схеме — зависимости). Движок забоя
зависит только от настроек и реестра; `Legacy/` и `Presets/` ссылаются друг на друга (чтение старых
файлов — единственная точка входа в Legacy), как и `Legacy/` с `Settings/` (конвертация старых
списков условий в правила).

```mermaid
flowchart TB
    AN["AnimalsTab/"]
    GZ["Gizmos/"]
    AL["Alerts/"]
    SL["Slaughter/"]
    PR["Presets/"]
    LG["Legacy/"]:::legacy
    ST["Settings/"]
    SY["System/"]
    UI["Ui/"]
    TR["Translations/"]

    AN --> SL & ST & PR & UI & TR
    GZ --> SL & AN & TR
    AL --> SL & AN & TR
    SL --> ST & SY
    PR --> ST & LG & SY & UI & TR
    LG --> PR & ST & SY
    ST --> PR & LG & SY & UI & TR

    classDef legacy fill:#f1f3f4,stroke:#9aa0a6,color:#5f6368,stroke-dasharray:4 3;
```

## Интеграция Animal Traits System

Сама интеграция ничего не хранит в сейве: её правила лежат в списках мода, а типы черт берутся
у чужого мода напрямую — проект ссылается на сборку ATS, но типы ATS встречаются только в `AtsApi/`
(три метода с `NoInlining`, вызываемые при активном ATS); им пользуются все остальные фичи
интеграции. Состав — в README проекта.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    MOD["Animal Traits System (мод luved.animaltraits)"]:::vanilla

    subgraph A["Integrations.AnimalTraitsSystem"]
        ACC["AtsApi/<br/>AtsApi"]:::entry
        REGA["AnimalTraitsSystemRegistration"]:::entry

        subgraph APR["Settings/KindSettings/KindPrioritySettings/Rules/Trait/"]
            TROS["TraitRuleOptionsSource"]
            TRDS["TraitRuleDefsSource"]
            TR["TraitPriorityRule<br/>Presets/: PriorityTraitRulePreset<br/>V2PriorityTraitRuleConverter"]
            TGR["TraitGeneralPriorityRule<br/>Presets/: PriorityTraitGeneralRulePreset<br/>V2PriorityTraitGeneralRuleConverter"]
            ATS_SET["Validation/AnimalTraitSet"]
            COM["Common/<br/>TraitInheritability · TraitType"]
        end

        subgraph ASR["Settings/KindSettings/SpecialSettings/SpecialRules/"]
            TSRC["TraitSpecialRulesSource<br/>только уведомление"]
        end

        subgraph AFP["Legacy/ — прежние файловые типы правил черт"]
            TPR["TraitProtectRulePreset<br/>V2TraitProtectRuleConverter"]:::legacy
            TCR["TraitCullRulePreset<br/>V2TraitCullRuleConverter"]:::legacy
        end

        subgraph ACD["Settings/KindSettings/SpecialSettings/Conditions/Trait/"]
            ATC["TraitCondition · TraitConditionOptionsSource"]
            TCDS["TraitConditionDefsSource"]
            ATGC["TraitGeneralCondition"]
            ACP["Presets/:<br/>TraitConditionPreset · TraitGeneralConditionPreset<br/>V2TraitConditionConverter · V2TraitGeneralConditionConverter"]
        end

        SLA["Slaughter/<br/>TraitSlaughterSignals<br/>AtsExternalForceCullSource"]

        subgraph APK["AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/"]
            TT["Dialog_TraitPicker"]

            subgraph ATT["TraitTable/"]
                TBL["Dialog_TraitTable<br/>TraitTableColumn · TraitTableColumnKind<br/>TraitTableColumnLayout<br/>TraitTableRow · TraitDisplay<br/>TraitApplicabilityMarks"]
            end
        end

        subgraph AEX["Extensions/"]
            PX["PawnExtensions<br/>HasTrait"]
        end

        V2["Presets/Models/V2/<br/>файловые модели V2* — замороженный формат"]
        LEGA["Legacy/<br/>LegacyTraitConditions · LegacySpecialRules<br/>TraitProtectRule · TraitCullRule · TraitRule — чтение сейвов прежних типов"]:::legacy
    end

    REGA -.->|"регистрирует:<br/>правила и условия, сигналы, забой — при активном ATS;<br/>источник правил спец‑списков, легаси-читатели, конвертеры правил и условий (и прежних файловых типов) — безусловно"| REGC["System/ServiceRegistry"]
    ACC -->|"прямые вызовы типов ATS<br/>(NoInlining, только при активном ATS)"| MOD

    TROS -->|"создаёт"| TR & TGR
    TROS -->|"пикер"| TT
    TRDS -->|"черты ATS — AtsApi.KnownTraitDefs"| ACC
    TCDS -->|"черты ATS — AtsApi.KnownTraitDefs"| ACC
    TGR & ATGC -->|"тип и наследуемость"| COM
    TT -->|"наследуют"| TBL
    ATC -->|"цвет подписи условия черты"| TBL
    TR & TGR & SLA -->|"HasTrait"| PX

    subgraph C["Контракты и базовые классы мода"]
        C1["IRuleOptionsSource · IRuleDefsSource<br/>KindPrioritySettings/Rules/"]:::contract
        C2["BasePriorityRule · BasePriorityRulePreset<br/>RuleGroup · IRuleGroup"]
        C3["IProtectRule · ISpecialRule · ConditionSpecialRule<br/>SpecialListCondition · SpecialListConditionPreset<br/>IConditionOptionsSource · IConditionDefsSource<br/>BaseProtectRulePreset<br/>BaseSpecialRulePreset · SpecialRulesSet"]:::contract
        C4["ISpecialRulesSource"]:::contract
        C5["IPawnSlaughterSignals<br/>IExternalForceCullSource<br/>Slaughter/Interfaces/"]:::contract
        C6["ILegacyConditionConverter<br/>ILegacySpecialRulesReader · ILegacySpecialRule<br/>Legacy/"]:::contract
        C7["V2RulePreset · V2SpecialRulePreset · V2ConditionPreset<br/>Presets/Models/V2/"]
        C9["IV2PriorityRuleConverter · IV2SpecialRuleConverter<br/>IV2ConditionConverter — и их базовые классы<br/>Presets/Converters/V2/"]:::contract
        C8["MapWindow<br/>Ui/ — окно настроек карты"]
        C10["ImpossibleItemsHelper<br/>System/ — показ невозможных пунктов<br/>(умения, импланты, болезни, черты)"]
    end

    TBL -->|"наследует"| C8
    TBL -->|"какие строки показывает"| C10

    TROS & TRDS -.->|"реализуют"| C1
    TR & TGR -.->|"наследуют"| C2
    ATS_SET -.->|"наследует"| C2
    TPR & TCR -.->|"читают прежние файловые типы,<br/>создают правила по условию"| C3
    TSRC -.->|"реализует"| C4
    SLA -.->|"реализуют"| C5
    LEGA -.->|"реализуют"| C6
    V2 -->|"наследуют"| C7
    TR & TGR & TPR & TCR & ACP -.->|"конвертеры реализуют"| C9
    ATC & ATGC & ACP -.->|"условия особых списков: наследуют,<br/>реализуют источник пунктов меню,<br/>заявляют свои def'ы"| C3

    classDef contract fill:#e8f0fe,stroke:#4285f4,color:#1a73e8;
    classDef legacy fill:#f1f3f4,stroke:#9aa0a6,color:#5f6368,stroke-dasharray:4 3;
    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Интеграция Animal Genetics

Как и интеграция ATS, сама ничего в сейве не хранит: её правила лежат в списках мода, а статы генетических черт
берутся у чужого мода напрямую — проект ссылается на сборку Animal Genetics, но её типы встречаются только в `AgApi/`
(семь методов с `NoInlining`, вызываемые при активном моду). Конвертеры файловой формы правила приоритетов и условия
особых списков и источник особых списков регистрируются безусловно — пресет читается и без мода, вкладка объясняет
себя уведомлением; источники пунктов меню и источник сигналов забоя — только при активном моду. Правило и условие —
независимые семейства: свои классы на каждом слое, общий только `AgApi`. Состав — в README проекта,
сверенное у мода, устройство правила, сигналов и условия — в `Docs/AnimalGenetics.md`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    AGM["Animal Genetics (мод mlie.animalgenetics)"]:::vanilla

    subgraph A["Integrations.AnimalGenetics"]
        ACC["AgApi/<br/>AgApi"]:::entry
        REGA["AnimalGeneticsRegistration"]:::entry

        subgraph APR["Settings/KindSettings/KindPrioritySettings/Rules/GeneticTrait/"]
            TROS["GeneticTraitRuleOptionsSource"]
            TR["GeneticTraitPriorityRule<br/>Presets/: PriorityGeneticTraitRulePreset<br/>V2PriorityGeneticTraitRuleConverter"]
            TGR["Validation/GeneticTraitRuleGroup"]
        end

        subgraph ASC["Settings/KindSettings/SpecialSettings/"]
            GCOS["Conditions/GeneticTrait/:<br/>GeneticTraitConditionOptionsSource"]
            GC["Conditions/GeneticTrait/:<br/>GeneticTraitCondition<br/>Presets/: GeneticTraitConditionPreset<br/>V2GeneticTraitConditionConverter"]
            GSRS["SpecialRules/GeneticTraitSpecialRulesSource"]
        end

        subgraph AFP["Presets/Models/V2/"]
            TPR["V2PriorityGeneticTraitRulePreset<br/>файловый тип GeneticTrait"]
            TPC["V2GeneticTraitConditionPreset<br/>файловый тип GeneticTraitCondition"]
        end

        GSS["Slaughter/<br/>GeneticTraitSlaughterSignals"]
        GTC["Slaughter/<br/>GeneticTraitSlaughterCheckActions<br/>отладочное действие «ASM / Genetic trait slaughter check: &lt;случай&gt;», «…: restore»"]:::entry
    end

    GTC -->|"черты мода; значение животного — чтение и запись"| ACC
    GTC -->|"настройки вида карты, конфиг вида игры; сборка списка с журналом"| SLB["SlaughterListBuilder · SlaughterSelectionLog · ASM_MapComp<br/>Source/AnimalSlaughterManager/"]

    REGA -->|"регистрирует конвертеры — безусловно"| TPR
    REGA -->|"регистрирует источник особых списков — безусловно"| GSRS
    REGA -->|"регистрирует источник сигналов забоя — только при активном моду"| GSS
    GSS -.->|"реализует"| GPS["IPawnSlaughterSignals<br/>Slaughter/Interfaces/"]:::contract
    REGA -->|"регистрирует источники пунктов — только при активном моду"| TROS
    REGA -->|"только при активном моду"| GCOS
    TROS -->|"подменю генетических черт"| TR
    GCOS -->|"подменю генетических черт — свой код"| GC
    TGR -->|"правила одной генетической черты"| TR
    TPR -->|"файловая форма ↔ DTO"| TR
    REGA -->|"регистрирует конвертер условия — безусловно"| TPC
    TPC -->|"файловая форма ↔ DTO"| GC
    TR -->|"значение генетической черты, подпись, собираемый вид"| ACC
    GSS -->|"значение генетической черты, зеркальная ли генетическая черта, собираемый вид"| ACC
    GC -->|"значение генетической черты, подпись, собираемый вид"| ACC
    ACC -->|"типы Animal Genetics — только при активном моду"| AGM

    classDef contract fill:#e8f0fe,stroke:#4285f4,color:#1a73e8;
```
