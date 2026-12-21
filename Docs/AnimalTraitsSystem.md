# Animal Traits System (ATS) — интеграция

ATS (`packageId = luved.animaltraits`), Steam-Workshop ID 3652630316. Исходников публично нет; API изучен из декомпиляции DLL: папка мода — `ATS_MOD_DIR` из `.env`, декомпиляция — `ATS_DECOMPILED` из `.env`.

Сверенное у ATS — здесь; новое сверенное — одной строкой сюда. Состав проекта интеграции — `README.md` в
`Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/`; как делается интеграция — `Docs/Integrations.md`.

## Черта и её def

- **Черта ATS — это `HediffDef` с `defName` вида `AnimalTrait_*`** (`AnimalTrait_Common` — маркер «без черт»). Хранится на животном как Hediff (`pawn.health.hediffSet`). Проверка наличия: `hediffSet.HasHediff(def)`.
- **`AnimalTraitExtension`** (`DefModExtension`, namespace `AnimalTraitExtension`): поля `isAnimalTrait`, `traitName`, `inheritChance` (int, %), `IsInheritable => inheritChance>0`, `occurOnlyInAnimals` (список defName рас, `CanOccurInAnimal`). Имя `AnimalTraitExtension` — одновременно namespace: в коде интеграции простое имя — это namespace, тип пишется как `AnimalTraitExtension.AnimalTraitExtension`. Интеграция ссылается на сборку ATS на компиляции (`AnimalTraits.dll`; путь — свойство `AtsModDir`, переменная окружения `ATS_MOD_DIR` или строка `ATS_MOD_DIR` в `.env`). Типы ATS встречаются только в трёх методах `AtsApi` с `NoInlining`, вызываемых лишь при активном ATS: остальная часть интеграции загружается без сборки ATS. Типы ATS в сигнатурах, полях и базовых классах интеграции недопустимы.
- **Цвет черты**: vanilla `HediffDef.isBad` (true→плохая/красная). Модификаторы — во всех стадиях `def.stages` (`statOffsets`/`statFactors`/`capMods`). Цвет (`TraitDisplay.GetColor`: полезная — зелёный, вредная — красный) носят имя черты в таблице выбора черт, подпись условия черты в строке особого правила (`SpecialListCondition.LabelColor`) и подпись правила черты в строке списка приоритетов (`BasePriorityRule.LabelColor`) — свойства отдельных семейств, общего кода между ними нет. Подсказка о черте (`TraitDisplay.GetTip`: описание, затем прибавки и множители характеристик и прибавки способностей по стадиям) показывается над именем черты в таблице выбора и — под строкой о клике, через пустую строку — над подписью правила об этой черте в списках приоритетов и особых списках (`GetInfoTip`); правило об одной черте названо «Есть черта: …» / «Нет черты: …» (`Specs/kind-settings.md`, «Названия правил о черте и о болезни», «Подсказка правила»).

## Сборка ATS

- **Сборка ATS одна на обе версии игры** (`1.6/Assemblies/AnimalTraits.dll`, `net472`; тег 1.7 в её `About.xml`) — интеграция компилируется против неё под `net10.0`. На игре 1.7 ссылки этой сборки на UnityEngine перенаправляются на `UnityStubs` (`WaylithClr.AssemblyNameRedirects` в `RimWorld.runtimeconfig.json` игры).

## Правила ATS о чертах

- **Наследуемость — свойство def'а черты, не животного**: при рождении `AnimalTraitAssignmentSystem.CollectInheritableTraits` перебирает хедифы родителей (для бабушек/дедушек шанс ×0.5) и берёт только `hediff.def` — его `inheritChance`, умноженный на глобальный `inheritanceChanceMultiplier`. Пометок «как получена» у хедифа нет, ванильные гены ATS не использует. Фильтр по наследуемости есть только у общего правила приоритетов на набор черт (`TraitGeneralPriorityRule`, `TraitInheritability.Matches(def)`); у правил с одной чертой его нет — для одной черты результат постоянен. `AtsApi.IsInheritable` зовёт готовый `AnimalTraitsGameComponent.GetTraitInheritanceChance(defName)` ATS (внутри уже `inheritanceChanceMultiplier`) и проверяет его переключатель `enableTraitInheritance`.
- **Применимость черты к виду — правило ATS по ThingDef расы, не свойство животного**: `AnimalTraitAssignmentSystem.GetAvailableTraitsForAnimal(pawn)` берёт черту, если вид не исключён для неё в настройках ATS (`AnimalTraitsSettings.animalExclusions` — `AnimalExclusion.animalKindDefName` (несмотря на имя, это defName расы), `noTraitsAtAll` или `forbiddenTraitDefNames`) и `AnimalTraitExtension.occurOnlyInAnimals` пуст или содержит вид. Оба уровня правятся в настройках ATS (вкладки Exclusions и Trait Config; правки Trait Config применяются к расширению def'а сразу), веса ATS на применимость не влияют. `AtsApi.IsTraitApplicableToKind(trait, kind)` повторяет это по ThingDef (сам по себе без кэша; таблица выбора спрашивает его при открытии окна, а строки правил, спрашивающие на каждом кадре, ходят через `TraitApplicabilityMarks` — ответ держится секунду, правка настроек ATS видна в пометках в течение секунды) и только помечает неприменимые черты (колонка «Применимость» в таблице выбора, жёлтый треугольник с восклицательным знаком в строках правил) — не отключает и не фильтрует. Первый сбой вопроса пишется в лог один раз, и до перезапуска игры каждая черта считается применимой. Колонку ATS на вкладке животных прячет сам ATS (`AnimalTraitsSettings.showSpareTraitsColumn`).

## Забой

- **Свои патчи ATS на авто-забой**: `CanAutoSlaughterNow` (не трогать «щадимых» ATS) и `AnimalsToSlaughter` (досыпает животных с cull-чертами). Наш патч того же геттера подменяет список целиком, поэтому решения ATS переносит в наш список контракт `IExternalForceCullSource`.
- **Сигналы сортировки забоя**: `TraitSlaughterSignals` (`Slaughter/`) — реализация `IPawnSlaughterSignals` (`Docs/Integrations.md`): доля хороших черт животного, (хорошие − плохие) / все его черты, — от −1 (одни плохие: режется первым) до 1 (одни хорошие: последним), без черт — 0; хорошая или плохая — флаг `isBad` определения черты. С активным Animal Genetics сигнал животного — среднее двух измерений (`Docs/AnimalGenetics.md`, «Сигналы сортировки забоя»). Спека — `Specs/slaughter-list.md`, «Значение черт Animal Traits System» и «Сигнал животного».

## Без ATS

- **Без ATS**: def'ов черт нет, и правила, ссылающиеся на черты, при загрузке отбрасываются (`Specs/save-compatibility.md`).
