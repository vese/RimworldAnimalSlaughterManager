# Интеграция: Animal Traits System (ATS)

Чужой мод: Animal Traits System (`luved.animaltraits`, Steam 3652630316) — черты животных как
`HediffDef` (`AnimalTrait_*`). Интеграция делает черты частью забоя: правила приоритетов по
чертам, защита и обязательный забой по чертам.

Проект `AnimalSlaughterManager.Integrations.AnimalTraitsSystem` ссылается на
`AnimalSlaughterManager.Core` и регистрирует свои сервисы в `ServiceRegistry`
(механизм — `Docs/Integrations.md`).

Схема фич интеграции и её контрактов с Core (Mermaid) — `Docs/Features.md`, раздел
«Интеграция Animal Traits System».

## Состав

Раскладка — по образцу Core: верхний уровень — фичи, внутри фичи — по функциональности.

- **`Access/AnimalTraitsAccess`** — обёртка чужого API: перечисление def'ов черт, наличие черты у
  пешки, цвет/тултип, наследуемость, список черт «на забой» самого ATS. Единственное место,
  трогающее чужие внутренности (рефлексия там, где API нет).
- **`Settings/KindSettings/KindPrioritySettings/Rules/Trait/`** — правило приоритетов по чертам,
  разложено как ванильные правила Core: `TraitPriorityRule` (конкретная черта),
  `TraitGeneralPriorityRule` (положительная/отрицательная черта с фильтром наследуемости —
  только у правила на набор черт фильтр имеет смысл: у одной черты наследуемость постоянна),
  `TraitRuleOptionsSource` (опции меню правил); `Presets/` — их DTO и конвертеры V2
  (`V2PriorityTraitRuleConverter`, `V2PriorityTraitGeneralRuleConverter`: DTO ↔ файловая модель);
  `Validation/AnimalTraitSet` — группа оси черт (`IRuleGroup`) для общей валидации списков
  правил (`Specs/validation-rules.md`); `Common/` — понятия ATS `TraitInheritability` и
  `TraitType` (живут здесь, Core их не знает; в сейвах/пресетах — строковые имена).
- **`Settings/KindSettings/SpecialSettings/SpecialRules/`** — элементы списков спец-правил Core,
  разложены по спискам: `Protect/Trait/TraitProtectRule` (защита: держать N животных с чертой) и
  `Cull/Trait/TraitCullRule` (обязательный забой: животные с чертой), их DTO и конвертеры V2
  (`V2TraitProtectRuleConverter`, `V2TraitCullRuleConverter`) — в `Presets/` рядом;
  `Rules/ITraitRule` — общий интерфейс элемента. Сами списки — Core (`SpecialRulesSet<T>`: правка,
  скрайб, пресеты списков); своих обёрток над ними интеграция не держит.
- **`Presets/Models/V2/`** — файловые V2-модели правил: замороженный формат (как
  `Presets/Models/V2/` в Core). После релиза не меняются; если меняется DTO — правится конвертер
  правила.
- **`Slaughter/`** — `TraitSlaughterSignals` (хорошие/плохие черты — тай-брейкер сортировки),
  `AtsExternalForceCull` (решения самого ATS из его интерфейса).
- **`AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/`** — секция вкладки
  «Особые правила»: списки защиты и обязательного забоя либо уведомление, если черт нет (путь —
  как у самой вкладки в Core). Секция берёт списки вида из Core напрямую и правит их.
- **`Ui/TraitTable/`** — общая таблица черт, пикеры черт/флагов.
- **`Registration/AnimalTraitsSystemRegistration`** — саморегистрация: сервисы, которым нужны
  черты, — только при активном ATS; источник секции, легаси-читатели и конвертеры файловой формы
  правил (`RuleConverters.Add`) — безусловно.
- **`Legacy/`** — читатели v1-форматов; удаляется вместе с остальным Legacy.

## Поведение (специфика ATS)

- ATS не активен: черт нет нигде (меню, движок, сигналы); на вкладке «Особые правила» —
  уведомление ниже секций других интеграций. Правила, ссылающиеся на черты, при загрузке сейва
  отбрасываются: def'ы черт не разрешаются.
- Правила черт участвуют в общей валидации наравне с ванильными.
- Защита: первые `keepCount` животных, подходящих под критерии правила, в порядке, который задаёт
  Core по настройкам возраста вида; защита перевешивает обязательный забой.
- Решения самого ATS (его список черт «на забой») попадают в список забоя мода через
  `IExternalForceCullSource`: собственный патч ATS на ванильный список наш патч подменяет.
