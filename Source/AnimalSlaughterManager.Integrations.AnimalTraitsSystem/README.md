# Интеграция: Animal Traits System (ATS)

Чужой мод: Animal Traits System (`luved.animaltraits`, Steam 3652630316) — черты животных как
`HediffDef` (`AnimalTrait_*`). Интеграция делает черты частью приоритетов забоя.

Проект `AnimalSlaughterManager.Integrations.AnimalTraitsSystem` ссылается на
`AnimalSlaughterManager.Core` и регистрирует свои сервисы в `ServiceRegistry`
(механизм — `Docs/Integrations.md`).

## Состав

Раскладка — по образцу Core: верхний уровень — фичи, внутри фичи — по функциональности.

- **`Access/AnimalTraitsAccess`** — обёртка чужого API: перечисление дефов черт, наличие черты у
  пешки, цвет/тултип, наследуемость, ATS-собственный force-cull. Единственное место, трогающее
  чужие внутренности (рефлексия там, где API нет).
- **`Settings/PriorityRules/`** — правила приоритетов: `TraitPriorityRule` (конкретная черта),
  `TraitGeneralPriorityRule` (положительная/отрицательная, с фильтром наследуемости — только у
  правила на набор черт фильтр имеет смысл: у одной черты наследуемость постоянна),
  `TraitRuleOptionsSource` (опции меню правил); `Presets/` — их DTO (`PriorityTraitRulePreset`,
  `PriorityTraitGeneralRulePreset`); `Validation/AnimalTraitSet` — сет оси черт для общей
  валидации списков правил (`Specs/validation-rules.md`).
- **`Settings/SpecialRules/`** — спец-правила (защита / обязательный забой): `KindTraitsSettings`
  — типизированное представление keep/force-cull правил вида над общими списками Core
  (`SpecialRulesSettings`, скрайб — там же, лейблы `keepTraits`/`forceCullTraits`);
  `Rules/` — `TraitProtectRule`, `TraitCullRule`;
  `Presets/` — их DTO (`TraitProtectRulePreset`, `TraitCullRulePreset`).
- **`Presets/Models/V2/`** — файловые V2-модели DTO (как `Presets/Models/V2/` в Core).
- **`Slaughter/`** — движковые контракты: `TraitSlaughterSignals` (тай-брейкеры сортировки),
  `AtsExternalForceCull` (гейт решений самого ATS). Движок спрашивает сами правила
  (`TraitCullRule.Matches`, `TraitProtectRule.SelectKeepReserved`) — контрактов «источник правил» нет.
- **`Ui/`** — `SpecialRules/` (секции вкладки «Особые правила»: keep/force-cull списки или
  уведомление, если черт нет; кнопка дефа) и `TraitTable/` (общая таблица черт, пикеры черт/флагов).
- **`Common/`** — понятия ATS `TraitInheritability` и `TraitType` (живут здесь, Core их не
  знает; в сейвах/пресетах — строковые имена).
- **`Registration/AnimalTraitsSystemRegistration`** — саморегистрация: сервисы при активном ATS;
  легаси-читатели (`LegacySpecialRules`, `LegacyTraitConditions`) — безусловно, чтобы настройки
  и сейвы пережили выключение ATS.
- **`Legacy/`** — v1-форматы (читатели и DTO); удаляется вместе с остальным Legacy.

## Поведение (специфика ATS)

- ATS не активен: черт нет нигде (меню, движок); на вкладке «Особые правила» — уведомление
  ниже секций других интеграций; настройки вида сохраняются.
- Правила черт участвуют в общей валидации наравне с ванильными.
- Keep-резервация: первые keepCount животных, подходящих под критерии правила, в порядке,
  который задаёт Core по настройкам возраста вида; защита перевешивает force-cull.
