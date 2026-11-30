# Схемы фич

Какие фичи есть в каждом проекте и как они связаны. Фича — папка верхнего уровня (в `Settings/`
и `AnimalsTab/` Core — второй уровень). Рёбра между фичами — ссылки на типы, вычисленные по коду;
подписи поясняют отношение. Поведение — в `Specs/`, контракты — в `Integrations.md`.

Условные обозначения:

- сплошная стрелка — прямая ссылка на тип или вызов;
- пунктирная — через `ServiceRegistry` (Core не знает реализацию), Harmony-патч или обращение к чужому моду;
- синим — контракты (интерфейсы), серым — `Legacy/`, зелёным — точки входа и патчи, жёлтым — RimWorld.

Оглавление: [Три проекта](#три-проекта) · [Точки входа и патчи](#точки-входа-и-патчи) ·
[Core: поток забоя](#core-поток-забоя) · [Core: настройки](#core-настройки) ·
[Core: пресеты](#core-пресеты) · [Core: окна](#core-окна) ·
[Core: зависимости фич](#core-зависимости-фич) ·
[Интеграция ATS](#интеграция-animal-traits-system)

## Три проекта

На выходе три DLL в `1.6/Assemblies/`; главный проект тянет сборку остальных двух.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart LR
    MAIN["Главный проект<br/>AnimalSlaughterManager.dll<br/>ASMMod · ASMSettings · HarmonyInit"]:::entry
    ATS["Интеграция ATS<br/>…Integrations.AnimalTraitsSystem.dll<br/>черты в правилах приоритетов,<br/>защите и обязательном забое"]
    CORE["Core<br/>AnimalSlaughterManager.Core.dll<br/>движок забоя · настройки · пресеты<br/>окна и таблица · гизмо · алерт<br/>реестр контрактов · Legacy · Ui · Translations"]
    RW["RimWorld 1.6<br/>авто-забой<br/>вкладка животных<br/>гизмо пешек"]:::vanilla
    ATSM["Animal Traits System<br/>чужой мод"]:::vanilla

    MAIN -->|"ссылается на сборки;<br/>применяет патчи Core"| CORE
    MAIN -->|"ProjectReference —<br/>только собрать вместе"| ATS
    ATS -->|"реализует контракты,<br/>расширяет базовые классы"| CORE
    CORE -.->|"резолвит реализации<br/>в ServiceRegistry"| ATS
    CORE -->|"Harmony-патчи"| RW
    ATS -.->|"API по имени,<br/>без ссылки на сборку"| ATSM

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Точки входа и патчи

Все Harmony-патчи лежат в Core; применяет их один статический конструктор главного проекта.
Патчей у интеграции ATS нет — только саморегистрация в `ServiceRegistry`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart LR
    H["Main: Patches/HarmonyInit<br/>ASM_HarmonyInit"]:::entry -->|"PatchAll(сборка Core)"| P

    subgraph P["Патчи Core"]
        PA["Slaughter/Patches/Patch_AutoSlaughter<br/>AutoSlaughterManager.AnimalsToSlaughter"]
        PN["Slaughter/Patches/Patch_Notify<br/>Notify_PawnSpawned · Notify_PawnDespawned<br/>Notify_PawnChangedFaction · Notify_ConfigChanged"]
        PB["AnimalsTab/Buttons/SlaughterManager/<br/>Patch_AnimalsTab_Button<br/>MainTabWindow_Animals.DoWindowContents"]
        PG["Gizmos/IndividualProtection/Patch_PawnGizmos<br/>Pawn.GetGizmos"]
    end

    subgraph RW["RimWorld"]
        ASM["AutoSlaughterManager"]:::vanilla
        TAB["MainTabWindow_Animals"]:::vanilla
        PAWN["Pawn"]:::vanilla
        ALERTS["Alert<br/>(автообнаружение)"]:::vanilla
    end

    PA -->|"подменяет список,<br/>если есть настройки мода"| ASM
    PN -->|"сбрасывает кэш списка"| ASM
    PB -->|"кнопка «Менеджер забоя»"| TAB
    PG -->|"гизмо «Защитить от забоя»<br/>и «Настройки забоя»"| PAWN
    COL["Defs/ASM_PawnColumns.xml →<br/>AnimalsTab/IndividualProtection/<br/>PawnColumnWorker_IndivProtection"] -->|"колонка защиты"| TAB
    AL["Alerts/Alert_ConditionProblems"] --> ALERTS

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Core: поток забоя

Фича `Slaughter/`. Ванильный геттер списка забоя получает кэш компонента карты; кэш
пересобирается, когда он грязный. Этапы — в `Specs/slaughter-list.md`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    GET["RimWorld:<br/>AutoSlaughterManager.AnimalsToSlaughter"]:::vanilla
    GET -->|"Patch_AutoSlaughter: подменяет результат,<br/>если есть настройки мода (AnyCustomization)"| CACHE
    DIRTY["Patch_Notify: Notify_* менеджера<br/>SettingsChangeTracker"]:::entry -.->|"dirty"| CACHE

    subgraph SL["Slaughter/"]
        CACHE["ASM_MapComp — компонент карты<br/>settings · dirty · markedForSlaughterPawns"]
        B["SlaughterListBuilder.Build"]
        S1["1. Защита правилами<br/>SpecialRulesSettings.protectRules → IProtectRule.SelectProtected<br/>защищённые не забиваются, но занимают место в лимитах"]
        S2["2. Лимиты вида<br/>корзины CullBucket «пол × возраст», затем общий лимит<br/>порядок: ранг по правилам приоритетов вида →<br/>сигналы IPawnSlaughterSignals → настройка возраста<br/>кандидаты — по PregnantSlaughterSettings вида"]
        S3["3. Обязательный забой чужих модов<br/>IExternalForceCullSource"]
        S4["4. Обязательный забой по правилам<br/>SpecialRulesSettings.forceCullRules → ISpecialRule.Matches<br/>вне лимитов"]
        OUT["список забоя — markedForSlaughterPawns"]
    end

    subgraph IN["Входы Build"]
        P0["животные карты<br/>MapPawns.SpawnedColonyAnimals"]
        P1["ванильные AutoSlaughterConfig видов<br/>лимиты · allowSlaughterPregnant · allowSlaughterBonded"]:::vanilla
        SS["SlaughterSettings — все настройки карты<br/>индивидуальная защита исключает животное из кандидатов<br/>состав — на схеме «Настройки»"]
    end

    P0 --> B
    P1 --> B
    SS --> B
    CACHE -->|"Recompute при dirty"| B
    B --> S1 --> S2 --> S3 --> S4 --> OUT
    REG["System/ServiceRegistry"] -.->|"реализации контрактов Slaughter/Interfaces/<br/>от интеграций"| SL

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Core: настройки

Фича `Settings/`. Хранит `Slaughter/ASM_MapComp`, скрайбит инлайн в своём узле — формат сейва main.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    subgraph ST["Settings/"]
        SS["SlaughterSettings<br/>корень настроек карты · ISettingsProvider"]
        GS["GlobalSettings<br/>GlobalPreferenceSettings —<br/>возраст по умолчанию"]
        IP["IndividualProtectionSettings<br/>protectedPawnIDs"]
        PS["PregnantSlaughterSettings<br/>pregnantModes · Resolve · ImportVanilla"]
        KS["KindSettings — по ThingDef<br/>Customized"]
        KP["KindPreferenceSettings"]
        KPR["KindPrioritySettings<br/>4 корзины × PriorityRuleSet"]
        SR["SpecialRulesSettings<br/>protectRules · forceCullRules<br/>— SpecialRulesSet"]
        TRK["SettingsChangeTracker<br/>Raise() при любом изменении<br/>Changed → ASM_MapComp.dirty"]
        SH["Shared/PreferenceSettings<br/>BasePreferenceSettings · PreferenceSettingsEditor<br/>SlaughterPreference · AgeScope · GenderScope"]
    end

    SS --> GS & IP & PS & KS
    KS --> KP & KPR & SR
    GS --> SH
    KP --> SH

    subgraph RU["KindPrioritySettings/Rules/ — правила Core"]
        BR["BasePriorityRule<br/>Matches · ToPreset · RuleGroupTypes · Validators"]
        RB["BondPriorityRule<br/>BondRuleGroup<br/>BondRuleOptionsSource"]
        RD["DiseasePriorityRule<br/>DiseaseAnyPriorityRule<br/>HealthRuleGroup · DiseaseRuleOptionsSource"]
        RP["PregnancyPriorityRule<br/>PregnancyRuleGroup · PregnancyRuleOptionsSource<br/>PregnancyUtility"]
        RT["TrainingPriorityRule<br/>TrainingGeneralPriorityRule<br/>TrainingRuleGroup · TrainingRuleOptionsSource"]
        OPT["IRuleOptionsSource<br/>опции меню «Добавить условие»"]:::contract
    end

    KPR -->|"PriorityRuleSet.rules"| BR
    BR --- RB & RD & RP & RT
    KPR -->|"OpenAddRuleMenu: GetServices"| OPT

    subgraph VA["KindPrioritySettings/Validation/"]
        CTX["RuleValidationContext"]
        V1["DuplicateValidator"]
        V2["CoverageValidator<br/>ICoversRule"]:::contract
        V3["SetClosureValidator<br/>IRuleGroup · RuleGroup"]:::contract
    end

    KPR -->|"Validate"| CTX
    CTX --> V1 & V2 & V3

    subgraph AT["Интеграция ATS"]
        A1["TraitPriorityRule<br/>TraitGeneralPriorityRule<br/>AnimalTraitSet<br/>TraitRuleOptionsSource"]
        A2["TraitProtectRule<br/>TraitCullRule"]
    end

    A1 -.->|"расширяют"| BR
    A1 -.->|"реализует"| OPT
    A2 -.->|"элементы списков"| SR

    classDef contract fill:#e8f0fe,stroke:#4285f4,color:#1a73e8;
```

## Core: пресеты

Фича `Presets/` хранит и конвертирует; модели-владельцы — в `Settings/` (и у интеграций).
Спека — `Specs/presets.md`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    U1["Dialog_SlaughterManager"] -->|"«Управление пресетами...»"| D1
    U2["окно вида: шапка"] -->|"«Пресеты для вида...»"| D2
    U3["окно вида: список правил корзины"] -->|"«Пресеты...»"| D3
    U4["вкладка «Особые правила»: секция"] -->|"«Пресеты...»"| D4

    subgraph WIN["Presets/Windows/"]
        BASE["BasePresetBrowserDialog<br/>SearchRow · PresetList · EntryRow · SaveRow"]
        D1["SettingsPresetBrowserDialog<br/>All"]
        D2["KindSettingsPresetBrowserDialog<br/>Kind + All"]
        D3["KindPrioritiesListPresetBrowserDialog<br/>PriorityList + Kind + All"]
        D4["SpecialSettingsListPresetBrowserDialog<br/>SpecialList + Kind + All"]
    end

    D1 & D2 & D3 & D4 ---|"наследуют"| BASE

    subgraph PR["Presets/"]
        REPO["PresetRepository<br/>ListPresets · Save · Delete · Read*"]
        SER["PresetSerializer<br/>PresetFile: Version · Scope · Bucket · Type · Content"]
        CF["Converters/<br/>PresetConverterFactory → IV1 · IV2"]
        M2["Models/V2/<br/>файловые модели V2*"]
        SCOPE["Common/<br/>PresetScope · PresetFormat"]
        STORE["IO/<br/>IPresetStore → FilePresetStore"]
        IFACE["Interfaces/<br/>IPresettable · IPresettableRuleSet"]
    end

    DISK[("папки All/ · Kind/<br/>PriorityList/корзина/ · SpecialList/вид/")]
    REG["System/ServiceRegistry"]
    LG["Legacy/Presets<br/>LegacyPresets · LegacyListPresets · LegacyRulePresets"]:::legacy

    subgraph OWN["Settings/ — модели и их владельцы"]
        M1["AllKindsPreset<br/>SlaughterSettings.ToPreset · FromPreset"]
        M3["KindPreset<br/>KindSettings.ToPreset · FromPreset"]
        M4["PrioritySettingsPreset · PriorityListPreset<br/>KindPrioritySettings (IPresettable)"]
        M5["SpecialListPreset<br/>список интеграции (IPresettableRuleSet)"]
    end

    BASE -->|"все операции"| REPO
    REPO --> STORE --> DISK
    REPO -->|"читать и писать файл"| SER
    REPO -->|"по версии файла"| CF
    CF -.->|"резолвит конвертеры"| REG
    CF -->|"V2: serialize ↔ V2-модель"| M2
    CF -->|"V1: старые форматы"| LG
    SER -->|"подтипы V2RulePreset · V2SpecialRulePreset<br/>по всем загруженным сборкам — Core и интеграций"| M2
    REPO --> M1 & M3 & M4 & M5
    REPO -.->|"листинг v1-папок"| LG
    M5 -.->|"элементы"| A["ATS: KindTraitsRuleSet<br/>ProtectRuleSet · ForceCullRuleSet"]

    classDef legacy fill:#f1f3f4,stroke:#9aa0a6,color:#5f6368,stroke-dasharray:4 3;
```

## Core: окна

Фичи `AnimalsTab/` (кнопка, колонка, менеджер, окно вида) и `Gizmos/`. Спеки —
`Specs/slaughter-manager-window.md` и `Specs/kind-settings.md`.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    TAB["MainTabWindow_Animals<br/>вкладка животных"]:::vanilla
    PAWN["Pawn.GetGizmos"]:::vanilla

    subgraph AT["AnimalsTab/"]
        BTN["Buttons/SlaughterManager/<br/>Patch_AnimalsTab_Button"]:::entry
        COL["IndividualProtection/<br/>ASM_AnimalsTabColumns<br/>PawnColumnWorker_IndivProtection"]
        MGR["SlaughterManager/<br/>Dialog_SlaughterManager"]
        TBL["SlaughterManager/Elements/<br/>SlaughterTable · SlaughterTableHeader<br/>SlaughterTableRow · SlaughterColumns"]
        KD["SlaughterManager/KindSlaughterSettings/<br/>KindSlaughterSettingsDialog · BaseSettingsTab"]
        T1["Tabs/KindSlaughterPriorities<br/>KindSlaughterPrioritiesTab"]
        T2["Tabs/SpecialSettings<br/>SpecialSettingsTab"]
        T3["Tabs/GeneralSettings<br/>GeneralSettingsTab"]
        IFS["Tabs/SpecialSettings/Interfaces<br/>ISpecialSettingsSectionSource<br/>ISpecialSettingsSection"]:::contract
    end

    subgraph GZ["Gizmos/IndividualProtection"]
        GZP["Patch_PawnGizmos"]:::entry
    end

    subgraph AL["Alerts/"]
        ACP["Alert_ConditionProblems"]
    end

    TAB --> BTN -->|"«Менеджер забоя»"| MGR --> TBL
    TBL -->|"«Настроить»"| KD
    TAB --- COL
    PAWN --> GZP
    GZP -->|"«Настройки забоя»"| KD
    KD --> T1 & T2 & T3
    T2 -->|"GetServices"| IFS
    ACP -->|"клик: первый проблемный вид"| KD

    subgraph USE["Что читают и что открывают окна"]
        CFG["ванильные AutoSlaughterConfig<br/>лимиты · allowSlaughterBonded<br/>→ Notify_ConfigChanged"]:::vanilla
        IPS["IndividualProtectionSettings<br/>«Защитить от забоя»"]
        PS["PregnantSlaughterSettings<br/>режим беременных"]
        SLB["SlaughterListBuilder<br/>CountProtectedByRules<br/>CountIndividuallyProtected"]
        KPR["KindPrioritySettings<br/>KindPreferenceSettings"]
        GPS["GlobalPreferenceSettings<br/>и все KindPreferenceSettings"]
        ASEC["ATS: Ui/SpecialRules<br/>TraitSettingsSections<br/>→ TraitSettingsSection"]
        PD1["SettingsPresetBrowserDialog<br/>(All)"]
        PD2["KindSettingsPresetBrowserDialog<br/>(Kind + All)"]
        PD3["KindPrioritiesListPresetBrowserDialog<br/>(PriorityList + Kind + All)"]
    end

    TBL -.->|"лимиты, галочка привязанных"| CFG
    COL -->|"галочка"| IPS
    GZP -->|"«Защитить от забоя»"| IPS
    TBL --> PS
    TBL --> SLB
    ACP -.->|"CountProblems"| KPR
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

## Core: зависимости фич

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

Сама интеграция ничего не хранит в сейве: её правила лежат в списках Core, а типы черт берутся
у чужого мода по имени — единственное место, трогающее чужой API, это `Access/`; им пользуются
все остальные фичи интеграции. Состав — в README проекта.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 340}}}%%
flowchart TB
    MOD["Animal Traits System (мод luved.animaltraits)"]:::vanilla

    subgraph A["Integrations.AnimalTraitsSystem"]
        ACC["Access/<br/>AnimalTraitsAccess"]:::entry
        REGA["Registration/<br/>AnimalTraitsSystemRegistration"]:::entry

        subgraph APR["Settings/KindSettings/KindPrioritySettings/Rules/Trait/"]
            TROS["TraitRuleOptionsSource"]
            TR["TraitPriorityRule<br/>Presets/PriorityTraitRulePreset"]
            TGR["TraitGeneralPriorityRule<br/>Presets/PriorityTraitGeneralRulePreset"]
            ATS_SET["Validation/AnimalTraitSet"]
        end

        subgraph ASR["Settings/KindSettings/SpecialSettings/SpecialRules/"]
            KTS["KindTraitsSettings<br/>KindTraitsRuleSet · ProtectRuleSet<br/>ForceCullRuleSet<br/>типизированные представления<br/>над списками Core"]
            TPR["Protect/Trait/TraitProtectRule<br/>Presets/TraitProtectRulePreset"]
            TCR["Cull/Trait/TraitCullRule<br/>Presets/TraitCullRulePreset"]
        end

        SLA["Slaughter/<br/>TraitSlaughterSignals<br/>AtsExternalForceCull"]

        subgraph AUI["Ui/"]
            TSE["SpecialRules/<br/>TraitSettingsSections → TraitSettingsSection<br/>TraitProtectRulesListSection<br/>TraitCullRulesListSection"]
            TT["TraitTable/<br/>Dialog_TraitTable → Dialog_TraitPicker<br/>Dialog_TraitFlagPicker"]
        end

        V2["Presets/Models/V2/<br/>V2-двойники DTO"]
        LEGA["Legacy/<br/>LegacyTraitConditions<br/>LegacySpecialRules"]:::legacy
    end

    REGA -.->|"регистрирует в ServiceRegistry:<br/>правила, сигналы, забой — при активном ATS;<br/>секцию и легаси-читатели — безусловно"| REGC["System/ServiceRegistry"]
    ACC -.->|"чужой API по имени"| MOD

    TROS -->|"создаёт"| TR & TGR
    TROS -->|"пикер"| TT
    TSE -->|"редактирует"| KTS
    KTS -->|"элементы"| TPR & TCR
    TSE -->|"пикер"| TT

    subgraph C["Контракты и базовые классы Core"]
        C1["IRuleOptionsSource<br/>KindPrioritySettings/Rules/"]:::contract
        C2["BasePriorityRule · BasePriorityRulePreset<br/>ICoversRule · RuleGroup · IRuleGroup"]
        C3["IProtectRule · ISpecialRule<br/>BaseProtectRulePreset<br/>BaseSpecialRulePreset · SpecialRulesSet"]:::contract
        C4["ISpecialSettingsSectionSource<br/>ISpecialSettingsSection"]:::contract
        C5["IPawnSlaughterSignals<br/>IExternalForceCullSource<br/>Slaughter/Interfaces/"]:::contract
        C6["ILegacyConditionConverter<br/>ILegacySpecialRulesReader<br/>Legacy/"]:::contract
        C7["V2RulePreset · V2SpecialRulePreset<br/>Presets/Models/V2/"]
        C8["IPresettableRuleSet · SpecialListPreset"]:::contract
    end

    TROS -.->|"реализует"| C1
    TR & TGR -.->|"наследуют"| C2
    ATS_SET -.->|"наследует"| C2
    TPR & TCR -.->|"элементы списков"| C3
    KTS -.->|"реализует"| C8
    TSE -.->|"реализуют"| C4
    SLA -.->|"реализуют"| C5
    LEGA -.->|"реализуют"| C6
    V2 -->|"наследуют"| C7

    classDef contract fill:#e8f0fe,stroke:#4285f4,color:#1a73e8;
    classDef legacy fill:#f1f3f4,stroke:#9aa0a6,color:#5f6368,stroke-dasharray:4 3;
    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```
