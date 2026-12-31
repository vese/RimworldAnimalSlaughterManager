# Интеграция Animal Genetics

Отдельный проект мода Animal Slaughter Manager: правило приоритетов забоя по генетической черте Animal Genetics (Continued) — «{генетическая черта} ниже/выше {порог} %», источник сигналов сортировки забоя по генетическим чертам и такое же условие особых списков вида («Защита от забоя», «Принудительный забой»). Как делается интеграция — `Docs/Integrations.md`; сверенное у мода, устройство правила, сигналов и условия — `Docs/AnimalGenetics.md`; поведение — `Specs/kind-settings.md`, `Specs/validation-rules.md`, `Specs/slaughter-list.md`, `Specs/special-rules.md`, `Specs/presets.md`, `Specs/save-compatibility.md`, `Specs/integrations.md`.

Проект ссылается на мод (`AnimalSlaughterManager.csproj`, только на компиляции) и на сборку `AnimalGenetics.dll` самого мода (путь — `AG_MOD_DIR` из `.env`; в поставку не копируется — RimWorld грузит копию игрока). Мод на проект не ссылается. Код один для 1.6 и 1.7, различия — только в `.csproj`.

Правило приоритетов и условие — правила независимых семейств: у каждого свои классы на каждом слое, общего кода между ними нет, мод оба спрашивают только через `AgApi`.

## Состав

| Папка или файл | Что в нём |
|---|---|
| `AgApi/AgApi.cs` | обёртка вызовов к Animal Genetics: активен ли мод, генетические черты мода (`Constants.AffectedStats`), их подписи (`Constants.GetLabel`), значение генетической черты животного (`Genes.GetGene`) и его запись (`GeneRecord.Value` записи в `GeneticInformation.GeneRecords` — для отладочного действия проверки), зеркальная ли черта (`Constants.InvertedStats`), собираемый ли вид (`GatherableTypes`). Типы мода — только в семи методах с `NoInlining` в конце файла, их спрашивают лишь при активном моду |
| `AnimalGeneticsRegistration.cs` | регистрация (`[StaticConstructorOnStartup]`): конвертеры файловой формы правила и условия и источник особых списков — безусловно, источники пунктов меню правила и условия и источник сигналов забоя — только при активном `mlie.animalgenetics` |
| `Slaughter/GeneticTraitSlaughterSignals.cs` | источник сигналов сортировки забоя (`IPawnSlaughterSignals`): по каждой генетической черте — отклонение от нормы от −1 до 1 (дикость — значением самого мода, `1 / max(значение, 0,1)`), значение источника — их среднее от −1 до 1; одно измерение сигнала животного (среднее значений источников) — тай-брейкер корзины после ранга и остальных совпавших правил, пока включена настройка мода |
| `Slaughter/GeneticTraitSlaughterCheckActions.cs` | отладочные действия проверки генетических черт в списке забоя (`Checks/lua/genetic-trait-slaughter.lua`): «Genetic trait slaughter check: rules / protect / cull / signals» — случай настроек вида карты на трёх коровах с заданными значениями и расклад выбора движка в лог построчно; «…: restore» — возвращает карте сохранённое до первого случая, убирает коров проверки и забывает состояние. Типов мода здесь нет: черты и значения — через `AgApi` |
| `Settings/KindSettings/KindPrioritySettings/Rules/GeneticTrait/GeneticTraitPriorityRule.cs` | правило приоритетов: генетическая черта, направление «ниже»/«выше» (клик по подписи), порог — доля нормы, поле в строке (`GetRowFieldWidth` / `DrawRowField`), совпадение, пометка о виде, `WorksForKind` (GatherYield — собираемым), сейв |
| `…/Rules/GeneticTrait/GeneticTraitRuleOptionsSource.cs` | пункт меню правил «Генетическая черта...» и подменю генетических черт мода |
| `…/Rules/GeneticTrait/Presets/` | DTO `PriorityGeneticTraitRulePreset` и конвертер версии 2 `V2PriorityGeneticTraitRuleConverter` |
| `Presets/Models/V2/V2PriorityGeneticTraitRulePreset.cs` | файловая модель версии 2 правила, тип `GeneticTrait` |
| `Presets/Models/V2/V2GeneticTraitConditionPreset.cs` | файловая модель версии 2 условия, тип `GeneticTraitCondition` |
| `…/Rules/GeneticTrait/Validation/GeneticTraitRuleGroup.cs` | группа валидации: по генетической черте две полупрямые значений |
| `Settings/KindSettings/SpecialSettings/Conditions/GeneticTrait/GeneticTraitCondition.cs` | условие особых списков: та же форма (генетическая черта, направление, порог, поле в строке — `SpecialListCondition.GetRowFieldWidth` / `DrawRowField`), совпадение, пометка о виде, `WorksForKind`, сейв и его пост-загрузочный проход порога в `ExposeData` |
| `…/SpecialSettings/Conditions/GeneticTrait/GeneticTraitConditionOptionsSource.cs` | пункт меню условий «Генетическая черта...» и подменю генетических черт мода — свой код |
| `…/SpecialSettings/Conditions/GeneticTrait/Presets/` | DTO `GeneticTraitConditionPreset` и конвертер версии 2 `V2GeneticTraitConditionConverter` |
| `…/SpecialSettings/SpecialRules/GeneticTraitSpecialRulesSource.cs` | присутствие интеграции в особых списках вне условий: только уведомление «Animal Genetics не обнаружен» |

## Сборка

`dotnet build AnimalSlaughterManager.sln -c Release` из корня — DLL кладётся в `1.6/Assemblies/` (в ветке 1.7 — `1.7/Assemblies/`). Нужна строка `AG_MOD_DIR` в `.env` (или переменная окружения, или свойство `-p:AgModDir=…`); без неё собирается только проект мода. Сборка мода под 1.6 сделана под .NET Framework 4.8, поэтому ссылка передаётся компилятору после разрешения ссылок (`ReferencePath`), а не элементом `Reference`.

## Проверка вне игры

Харнессы набора проверок — на настоящих сборках мода и этой интеграции со стабами игры и Animal Genetics (`ag-stub`, `ag-stub17`). `genetic-trait-rule-check` — правило приоритетов: меню и подменю, строка и порог, совпадение, генетическая черта без данных, загрузка без мода, сейв, пресет, группа валидации. Харнесс `genetic-trait-signals-check` того же набора — источники сигналов (генетические черты и черты Animal Traits System) и сигнал ядра: отклонение каждой генетической черты на границах (дикость — по значению самого мода), среднее без квантования, доля черт, среднее ядра и источник, упавший при вызове, регистрация и порядок корзины при равных рангах (`SlaughterListBuilder.SortBucket`). `genetic-trait-condition-check` — условие особых списков: меню и подменю, совпадение ниже и выше порога, выбор защищённых и обязательный забой на животных с заданными значениями, пометки, загрузка без мода, сейв, пресет и файловая форма; независимость семейств с его классами — `condition-scope-check`. Прогон в игре — `node Checks/run-game-check.mjs --ag` (смоук-сценарий знает параметр `ag`).
