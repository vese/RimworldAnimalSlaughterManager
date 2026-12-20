# Интеграция Animal Genetics

Отдельный проект мода Animal Slaughter Manager: правило приоритетов забоя по генетической черте Animal Genetics (Continued) — «{генетическая черта} ниже/выше {порог} %» — и источник сигналов сортировки забоя по генетическим чертам. Как делается интеграция — `Docs/Integrations.md`; сверенное у мода и устройство правила — `Docs/AnimalGenetics.md`; поведение — `Specs/kind-settings.md`, `Specs/validation-rules.md`, `Specs/presets.md`, `Specs/save-compatibility.md`, `Specs/integrations.md`, `Specs/slaughter-list.md`.

Проект ссылается на мод (`AnimalSlaughterManager.csproj`, только на компиляции) и на сборку `AnimalGenetics.dll` самого мода (путь — `AG_MOD_DIR` из `.env`; в поставку не копируется — RimWorld грузит копию игрока). Мод на проект не ссылается. Код один для 1.6 и 1.7, различия — только в `.csproj`.

## Состав

| Папка или файл | Что в нём |
|---|---|
| `AgApi/AgApi.cs` | обёртка вызовов к Animal Genetics: активен ли мод, генетические черты мода (`Constants.AffectedStats`), их подписи (`Constants.GetLabel`), значение генетической черты животного (`Genes.GetGene`), зеркальная ли черта (`Constants.InvertedStats`), собираемый ли вид (`GatherableTypes`). Типы мода — только в шести методах с `NoInlining` в конце файла, их спрашивают лишь при активном моду |
| `AnimalGeneticsRegistration.cs` | регистрация (`[StaticConstructorOnStartup]`): конвертер файловой формы — безусловно, источник пунктов меню и источник сигналов забоя — только при активном `mlie.animalgenetics` |
| `Slaughter/GeneSlaughterSignals.cs` | источник сигналов сортировки забоя (`IPawnSlaughterSignals`): по каждой генетической черте — отклонение от нормы от −1 до 1 (дикость — значением самого мода, `1 / max(значение, 0,1)`), значение источника — их среднее от −1 до 1; одно измерение сигнала животного (среднее значений источников) — тай-брейкер корзины при равном ранге правил |
| `Settings/KindSettings/KindPrioritySettings/Rules/Gene/GenePriorityRule.cs` | правило: генетическая черта, направление «ниже»/«выше» (клик по подписи), порог — доля нормы, поле в строке (`GetRowFieldWidth` / `DrawRowField`), совпадение, пометка о виде, `WorksForKind` (GatherYield — собираемым), сейв |
| `…/Rules/Gene/GeneRuleOptionsSource.cs` | пункт меню «Генетическая черта...» и подменю генетических черт мода |
| `…/Rules/Gene/Presets/` | DTO `PriorityGeneRulePreset` и конвертер версии 2 `V2PriorityGeneRuleConverter` |
| `Presets/Models/V2/V2PriorityGeneRulePreset.cs` | файловая модель версии 2, тип `Gene` |
| `…/Rules/Gene/Validation/GeneRuleGroup.cs` | группа валидации: по генетической черте две полупрямые значений |

## Сборка

`dotnet build AnimalSlaughterManager.sln -c Release` из корня — DLL кладётся в `1.6/Assemblies/` (в ветке 1.7 — `1.7/Assemblies/`). Нужна строка `AG_MOD_DIR` в `.env` (или переменная окружения, или свойство `-p:AgModDir=…`); без неё собирается только проект мода. Сборка мода под 1.6 сделана под .NET Framework 4.8, поэтому ссылка передаётся компилятору после разрешения ссылок (`ReferencePath`), а не элементом `Reference`.

## Проверка вне игры

Харнесс `gene-rule-check` набора проверок — на настоящих сборках мода и этой интеграции со стабами игры и Animal Genetics (`ag-stub`, `ag-stub17`): меню и подменю, строка и порог, совпадение, генетическая черта без данных, загрузка без мода, сейв, пресет, группа валидации. Харнесс `gene-signals-check` того же набора — источники сигналов (генетические черты и черты Animal Traits System) и сигнал ядра: отклонение каждой генетической черты на границах (дикость — по значению самого мода), среднее без квантования, доля черт, среднее ядра и источник, упавший при вызове, регистрация и порядок корзины при равных рангах (`SlaughterListBuilder.SortBucket`). Прогон в игре — `node Checks/run-game-check.mjs --ag` (смоук-сценарий знает параметр `ag`).
