# Интеграция: Animal Traits System (ATS)

Чужой мод: Animal Traits System (`luved.animaltraits`, Steam 3652630316) — черты животных как
`HediffDef` (`AnimalTrait_*`). Интеграция делает черты частью приоритетов забоя.

Проект `AnimalSlaughterManager.Integrations.AnimalTraitsSystem` ссылается на
`AnimalSlaughterManager.Core` и регистрирует свои сервисы в `IntegrationServices`
(механизм — `Docs/Integrations.md`).

## Состав

- **`AnimalTraitsAccess`** — обёртка чужого API: перечисление дефов черт, наличие черты у
  пешки, цвет/тултип, наследуемость, ATS-собственный force-cull. Единственное место, трогающее
  чужие внутренности (рефлексия там, где API нет).
- **Адаптеры контрактов** (по классу на контракт): `TraitRuleOptionsSource` (опции меню правил),
  `TraitSettingsSections` (секции вкладки «Особые правила»: keep/force-cull списки, или
  уведомление, если черт нет), `TraitSlaughterSignals` (тай-брейкеры сортировки),
  `AtsExternalForceCull` (гейт решений самого ATS). Движок спрашивает сами правила
  (`TraitCullRule.Matches`, `TraitProtectRule.SelectKeepReserved`) — контрактов «источник правил» нет.
- **`AnimalTraitsSystemRegistration`** — саморегистрация: сервисы при активном ATS;
  легаси-читатели (`LegacySpecialRules`, `LegacyTraitConditions`) — безусловно, чтобы настройки
  и сейвы пережили выключение ATS.
- **`Settings/KindTraitsSettings`** — типизированное представление keep/force-cull правил вида
  над общими списками Core (`SpecialRulesSettings`, скрайб — там же, лейблы
  `keepTraits`/`forceCullTraits`); `IEditableTraitsRuleSet` — редактируемые списки для UI.
  Легаси-пресет-секция `atsTraits` читается `LegacySpecialRules`.
- **`Rules/`** — правила приоритетов: `TraitPriorityRule` (конкретная черта, с дропдауном
  наследуемости), `TraitGeneralPriorityRule` (положительная/отрицательная), keep/cull списки.
- **`Common/`** — понятия ATS `TraitInheritability` и `TraitType` (живут здесь, Core их не
  знает; в сейвах/пресетах — строковые имена).
- **`Validation/AnimalTraitSet`** — сет оси черт для общей валидации списков правил
  (`Specs/validation-rules.md`).
- **`Models/`** — DTO пресетов (`PriorityTraitRulePreset`, `TraitProtectRulePreset`,
  `TraitCullRulePreset` и их V2-двойники).
- **`UI/`** — вкладка «Особые правила», секции списков, пикеры черт/флагов, кнопка дефа.

## Поведение (специфика ATS)

- ATS не активен: черт нет нигде (меню, движок); на вкладке «Особые правила» — уведомление
  ниже секций других интеграций; настройки вида сохраняются.
- Правила черт участвуют в общей валидации наравне с ванильными.
- Keep-резервация: племенная пара (наследуемая черта) + добор до keepCount; защита
  перевешивает force-cull.
