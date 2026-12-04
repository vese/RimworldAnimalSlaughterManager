# Интеграция: Animal Traits System (ATS)

Чужой мод: Animal Traits System (`luved.animaltraits`, Steam 3652630316) — черты животных как
`HediffDef` (`AnimalTrait_*`). Интеграция делает черты частью забоя: правила приоритетов по
чертам, защита и обязательный забой по чертам.

Проект `AnimalSlaughterManager.Integrations.AnimalTraitsSystem` ссылается на
`AnimalSlaughterManager` (DLL мода; на сборке — ссылка без копирования) и регистрирует свои сервисы в `ServiceRegistry`
(механизм — `Docs/Integrations.md`).

Схема фич интеграции и её контрактов с модом (Mermaid) — `Docs/Features.md`, раздел
«Интеграция Animal Traits System».

## Состав

Раскладка — по образцу мода: верхний уровень — фичи, внутри фичи — по функциональности.

- **`AtsApi/AtsApi`** — обращения к моду ATS: активен ли он, перечисление def'ов черт (по
  префиксу `AnimalTrait_`), наследуемость черты (`IsInheritable`), применимость черты к виду
  (`IsTraitApplicableToKind`), список черт «на забой» самого ATS (`GetCullTraits`). Единственное
  место, трогающее типы ATS: проект ссылается на `AnimalTraits.dll` на сборке (путь — `ATS_MOD_DIR`
  из `.env`, в поставку мода DLL не попадает), а типы ATS живут только в трёх его методах с
  `NoInlining`, вызываемых при активном ATS — без ATS остальная интеграция грузится. Что к ATS не
  ходит, в нём не живёт: проверка черты у пешки, цвет и тултип — ванильные, они в `Extensions/`
  и `TraitPickers/TraitTable/`.
- **`Extensions/PawnExtensions`** — `HasTrait`: есть ли у пешки черта (хедиф); общее для правил черт
  и сигналов.
- **`Settings/KindSettings/KindPrioritySettings/Rules/Trait/`** — правило приоритетов по чертам,
  разложено как ванильные правила мода: `TraitPriorityRule` (конкретная черта),
  `TraitGeneralPriorityRule` (положительная/отрицательная черта с фильтром наследуемости —
  только у правила на набор черт фильтр имеет смысл: у одной черты наследуемость постоянна),
  `TraitRuleOptionsSource` (опции меню правил); `Presets/` — их DTO и конвертеры V2
  (`V2PriorityTraitRuleConverter`, `V2PriorityTraitGeneralRuleConverter`: DTO ↔ файловая модель);
  `Validation/AnimalTraitSet` — группа оси черт (`IRuleGroup`) для общей валидации списков
  правил (`Specs/validation-rules.md`); `Common/` — понятия ATS `TraitInheritability` и
  `TraitType` (живут здесь, мод их не знает; в сейвах/пресетах — строковые имена).
- **`Settings/KindSettings/SpecialSettings/SpecialRules/`** — элементы списков спец-правил мода,
  разложены по спискам: `Protect/Trait/TraitProtectRule` (защита: держать N животных с чертой) и
  `Cull/Trait/TraitCullRule` (обязательный забой: животные с чертой), их DTO и конвертеры V2
  (`V2TraitProtectRuleConverter`, `V2TraitCullRuleConverter`) — в `Presets/` рядом;
  `Rules/ITraitRule` — общий интерфейс элемента; `TraitSpecialRulesSource` — вклад интеграции в
  списки мода: пункт меню «добавить черту», заголовки колонок и содержимое строк. Сами списки — у
  мода (`SpecialRulesSet<T>`: правка, скрайб, пресеты списков; на вкладке —
  `SpecialRulesListSection<T>`); своих секций и обёрток интеграция не держит.
- **`Presets/Models/V2/`** — файловые V2-модели правил: замороженный формат (как
  `Presets/Models/V2/` в моде). После релиза не меняются; если меняется DTO — правится конвертер
  правила.
- **`Slaughter/`** — `TraitSlaughterSignals` (хорошие/плохие черты — тай-брейкер сортировки),
  `AtsExternalForceCullSource` (решения самого ATS из его интерфейса).
- **`AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/`** — окна выбора черт:
  `Dialog_TraitPicker` (пикер черт) и кнопка черты в строке правила (`TraitRuleListButton`);
  открываются из окна настроек вида и знают его вид — таблица помечает черты, неприменимые к нему.
  - **`TraitPickers/TraitTable/`** — таблица черт, один компонент: окно `Dialog_TraitTable`
    (колонки имени, типа, наследуемости, применимости к виду и модификаторов; сортировка, поиск,
    перестановка и скрытие колонок), его модель — `TraitTableColumn`,
    `TraitTableColumnKind`, `TraitTableRow` — и вид черты `TraitDisplay` (цвет, тултип, проценты
    статов).
- **`AnimalTraitsSystemRegistration`** (в корне проекта) — саморегистрация: сервисы, которым нужны
  черты, — только при активном ATS; источник правил спец-списков, легаси-читатели и конвертеры файловой формы
  правил (`RuleConverters.Add`) — безусловно.
- **`Legacy/`** — читатели v1-форматов и правил main в сейвах: элемент списка без имени класса читается
  как `TraitProtectRule`/`TraitCullRule` — те же классы, что были в main (`ReadSaveRule`); удаляется вместе
  с остальным Legacy.

## Поведение (специфика ATS)

- ATS не активен: черт нет нигде (меню, движок, сигналы); на вкладке «Особые правила» —
  уведомление ниже списков. Правила, ссылающиеся на черты, при загрузке сейва
  отбрасываются: def'ы черт не разрешаются.
- Правила черт участвуют в общей валидации наравне с ванильными.
- Не каждая черта бывает у каждого вида: у черты есть свой список видов (`occurOnlyInAnimals` в
  `AnimalTraitExtension`), а в настройках ATS вид можно исключить — из всех черт или из отдельных.
  Отбирая животному черты, ATS проверяет оба списка
  (`AnimalTraitAssignmentSystem.GetAvailableTraitsForAnimal`); то же по одному ThingDef вида
  повторяет `AtsApi.IsTraitApplicableToKind` — без кэша, так что правка настроек ATS видна в пометках
  сразу. Неприменимая к виду черта только помечается: колонкой «Применимость» в таблице выбора и
  жёлтым значком в списках правил. Выбрать её и написать с ней правило можно — черту назначают и
  иначе (режим разработчика, другие моды). Пометка — уведомление (`BasePriorityRule.GetKindWarning`
  у правил приоритетов, значок `TraitRuleListButton` в особых правилах), не проблема валидации.
- Защита: первые `keepCount` животных, подходящих под критерии правила, в порядке, который задаёт
  мод по настройкам возраста вида; защита перевешивает обязательный забой.
- Решения самого ATS (его список черт «на забой») попадают в список забоя мода через
  `IExternalForceCullSource`: собственный патч ATS на ванильный список наш патч подменяет.
