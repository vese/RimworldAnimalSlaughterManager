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
  `TraitRuleOptionsSource` (опции меню правил), `TraitRuleDefsSource` (заявляет черты ATS через
  `IRuleDefsSource` — подменю эффектов мода их не предлагает вторично); `Presets/` — их DTO и конвертеры V2
  (`V2PriorityTraitRuleConverter`, `V2PriorityTraitGeneralRuleConverter`: DTO ↔ файловая модель);
  `Validation/AnimalTraitSet` — группа оси черт (`IRuleGroup`) для общей валидации списков
  правил (`Specs/validation-rules.md`); состояния группы — классы черт «полярность ×
  наследуемость», поэтому замыкание различает и фильтр наследуемости; `Common/` — понятия
  ATS `TraitInheritability` и `TraitType` (живут здесь, мод их не знает; в сейвах/пресетах —
  строковые имена); классов правил `Common/` не знает. Правило на набор черт держит свой код метки,
  смены варианта и срабатывания: условие особых списков на набор черт с ним совпадает в том, что
  проверяет, но общий код между ними не выносится — семейства независимы.
- **`Settings/KindSettings/SpecialSettings/Conditions/Trait/`** — условия черт особых списков:
  отдельное правило особых списков, а не правило приоритетов. `TraitCondition` (конкретная черта),
  `TraitGeneralCondition` (набор черт: полярность × наследуемость) — наследники `SpecialListCondition`
  мода; `TraitConditionOptionsSource` (`IConditionOptionsSource`) — пункты меню «добавить» особых
  списков (пикер черт, «есть черта»), `TraitConditionDefsSource` (`IConditionDefsSource` — заявляет
  черты ATS, подменю эффектов мода их не предлагает вторично); `Presets/` — их DTO (`TraitConditionPreset`,
  `TraitGeneralConditionPreset`) и конвертеры V2 (`V2TraitConditionConverter`,
  `V2TraitGeneralConditionConverter`: DTO ↔ файловая модель). Правила приоритетов об этих классах не
  знают, а эти — о правилах приоритетов: общих помощников метки, срабатывания, смены варианта и
  подменю выбора между семействами нет, хотя условие и правило одного вида совпадают в том, что
  проверяют.
- **`Settings/KindSettings/SpecialSettings/SpecialRules/`** — вклад интеграции в спец-правила:
  `TraitSpecialRulesSource` — только доступность черт и уведомление «Animal Traits System не
  обнаружен»; особые правила с чертами — правила по условию мода (`ConditionSpecialRule`) с
  условие `TraitCondition`. Прежние файловые типы `TraitProtect`/`TraitCull` читают
  `TraitProtectRulePreset` с `V2TraitProtectRuleConverter` и `TraitCullRulePreset` с
  `V2TraitCullRuleConverter` — в `Legacy/` (`[Obsolete]`), создают правило по условию; файловые модели —
  `Presets/Models/V2/V2TraitProtectRulePreset.cs` и
  `V2TraitCullRulePreset.cs`, пишутся уже только `ConditionProtect`/`ConditionCull`. Сами списки —
  у мода (`SpecialRulesSet<T>`: правка, скрайб, пресеты списков; на вкладке —
  `SpecialRulesListSection<T>`); своих секций и обёрток интеграция не держит.
- **`Presets/Models/V2/`** — файловые V2-модели правил и условий: замороженный формат (как
  `Presets/Models/V2/` в моде). После релиза не меняются; если меняется DTO — правится конвертер
  правила или условия.
- **`Slaughter/`** — `TraitSlaughterSignals` (хорошие/плохие черты — тай-брейкер сортировки),
  `AtsExternalForceCullSource` (решения самого ATS из его интерфейса).
- **`AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/`** — окна выбора черт:
  `Dialog_TraitPicker` (пикер черт); открывается из окна настроек вида и знает его вид — таблица
  помечает черты, неприменимые к нему.
  - **`TraitPickers/TraitTable/`** — таблица черт, один компонент: окно `Dialog_TraitTable`
    (колонки имени, типа, наследуемости, применимости к виду и модификаторов; сортировка, поиск,
    перестановка и скрытие колонок), его модель — `TraitTableColumn`,
    `TraitTableColumnKind`, `TraitTableRow` — и вид черты `TraitDisplay` (цвет, тултип, проценты
    статов); здесь же `TraitApplicabilityMarks` — ответы на вопросы применимости, которые строки
    правил задают на каждой отрисовке: держатся секунду и спрашиваются у ATS заново.
- **`AnimalTraitsSystemRegistration`** (в корне проекта) — саморегистрация: сервисы, которым нужны
  черты (правила приоритетов, условия, сигналы), — только при активном ATS; источник спец-списков
  (теперь даёт только уведомление), легаси-читатели и конвертеры файловой формы правил и условий
  (`RuleConverters.Add`; специальные читают прежние файловые типы `TraitProtect`/`TraitCull`) —
  безусловно.
- **`Legacy/`** — читатели v1-форматов и правил main в сейвах: элемент списка без имени класса читается
  как `TraitProtectRule`/`TraitCullRule` (`ReadSaveRule`); `TraitProtectRule.cs`, `TraitCullRule.cs`,
  `TraitRule.cs` (`[Obsolete]`, `ILegacySpecialRule`) читают сейвы под прежними именами классов
  (`ASM.TraitProtectRule`, `ASM.TraitCullRule`, `ASM.TraitRule`) и при загрузке становятся правилами
  по условию (`TraitCondition { has = true }` — «есть черта») с теми же количеством, возрастом и
  полом. `TraitProtectRulePreset.cs`, `TraitCullRulePreset.cs` с их V2-конвертерами (`[Obsolete]`)
  читают прежние файловые типы `TraitProtect`/`TraitCull` и создают правило по условию. Сейвы
  невыпущенных сборок, где условие было записано правилом приоритетов, не читаются: такое правило
  отбрасывается с ошибкой в логе, остальные читаются. Всё удаляется вместе с остальным Legacy.

## Поведение (специфика ATS)

- ATS не активен: черт нет нигде (меню, движок, сигналы); на вкладке «Особые правила» —
  уведомление ниже списков. Правила, ссылающиеся на черты, при загрузке сейва
  отбрасываются: def'ы черт не разрешаются.
- Правила черт участвуют в общей валидации наравне с ванильными.
- Не каждая черта бывает у каждого вида: у черты есть свой список видов (`occurOnlyInAnimals` в
  `AnimalTraitExtension`), а в настройках ATS вид можно исключить — из всех черт или из отдельных.
  Отбирая животному черты, ATS проверяет оба списка
  (`AnimalTraitAssignmentSystem.GetAvailableTraitsForAnimal`); то же по одному ThingDef вида
  повторяет `AtsApi.IsTraitApplicableToKind` — сам по себе без кэша (таблица выбора спрашивает его
  при открытии окна). Строки правил спрашивают на каждой отрисовке, поэтому ходят через
  `TraitApplicabilityMarks`: ответ держится секунду, и правка настроек ATS видна в пометках в
  течение секунды. Неприменимая к виду черта только помечается: колонкой «Применимость» в таблице
  выбора и жёлтым треугольником с восклицательным знаком в списках правил. Выбрать её и
  написать с ней правило можно — черту назначают и иначе (режим разработчика, другие моды).
  Пометка — уведомление (`BasePriorityRule.GetKindWarning` у правил приоритетов; в особых правилах
  её даёт условие правила — `SpecialListCondition.GetKindWarning`, строку рисует источник мода
  `ConditionSpecialRulesSource`), не проблема валидации. Сбой внутри ATS при вопросе
  пишется в лог один раз, и до перезапуска игры каждая черта считается применимой.
- Защита: первые `keepCount` животных, подходящих под критерии правила, в порядке, который задаёт
  мод по настройкам возраста вида; защита перевешивает обязательный забой.
- Решения самого ATS (его список черт «на забой») попадают в список забоя мода через
  `IExternalForceCullSource`: собственный патч ATS на ванильный список наш патч подменяет.
