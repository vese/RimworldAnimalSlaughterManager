# Animal Genetics (AG) — интеграция

AG (Continued) (`packageId = Mlie.AnimalGenetics`, в нижнем регистре — `mlie.animalgenetics`), Steam-Workshop ID 2830943477. API изучен из декомпиляции сборки `AnimalGenetics.dll` (1.6 и 1.7).

Сверенное у AG — здесь; новое сверенное — одной строкой сюда. Как делается интеграция — `Docs/Integrations.md`.

## Генетическая черта и её значение

- **Генетическая черта AG — множитель около 1.0 (100 %), а не ген Biotech**: `StatDef` из `AnimalGenetics.Constants.AffectedStats` — Health, Damage, MoveSpeed, CarryingCapacity, MeatAmount, LeatherAmount, Wildness, GatherYield, в этом порядке. Свои статы мод добавляет в `DefDatabase` из статического конструктора `AnimalGenetics.HarmonyPatches.AnimalGeneticsAssemblyLoader` (Health, Damage и GatherYield — defName `GatherYield`) вместе с обёртками `AnimalGenetics_<stat>` для своего окна.
- **Дикость — генетическая черта только при включённой настройке `wildnessMode`** (`CoreSettings`, по умолчанию включена): `VerifyWildness` держит её в `AffectedStats` или убирает оттуда. Для людей-гуманоидов AG дикость не применяет — `Genes.GetGene` отдаёт 1.0.
- **Значение генетической черты животного** читает `AnimalGenetics.Genes.GetGene(pawn, stat)` — запись `GeneRecord.Value` компонента `BaseGeneticInformation`; без записи — норма 1.0. AG не создаёт значений ниже 0 (без родителей — не ниже 0.1), дикость — не выше 1.0, верхней границы для остальных нет; значения — гауссовы вокруг среднего (`CoreSettings.mean` = 1, `stdDev` = 0.12) плюс мутация (`mutationMean` = 0.03, `mutationStdDev` = 0.05).
- **Собираемые животные** (`Genes.Gatherable(pawn)`): вид имеет компоновку из `AnimalGeneticsAssemblyLoader.GatherableTypes` — ванильные `CompShearable`, `CompMilkable`, `CompEggLayer`, а с Combat Extended и Vanilla Expanded Framework — и их компоновки. Генетическая черта GatherYield имеет смысл только для таких животных.
- **Подпись генетической черты** — `AnimalGenetics.Constants.GetLabel(stat)`, локализация самого мода (русский: «Здоровье», «Урон», «Скорость», «Выносливость», «Мясо», «Кожа», «Дикость», «Молоко/Шерсть»; английский: "Health", "Damage", "Speed", "Capacity", "Meat", "Leather", "Wildness", "Resource-yield").

## Ссылка на сборку

Проект `Source/AnimalSlaughterManager.Integrations.AnimalGenetics` ссылается на `AnimalGenetics.dll` на компиляции: путь — свойство `AgModDir`, переменная окружения `AG_MOD_DIR` или строка `AG_MOD_DIR` в `.env` (по образцу `ATS_MOD_DIR`; в поставку мода DLL не попадает, RimWorld грузит копию игрока, интеграция связывается с ней по имени). Сборка AG 1.6 сделана под .NET Framework 4.8, проекты мода — под net472: решатель ссылок отбрасывает такую ссылку с предупреждением MSB3274, поэтому csproj передаёт DLL компилятору после разрешения ссылок — элемент `ReferencePath` в цели `AddAnimalGeneticsReference`. Типы AG встречаются только в методах `AgApi` с `NoInlining`, вызываемых лишь при активном моду; в сигнатурах, полях и базовых классах интеграции их нет.

## Правило по генетической черте

`GenePriorityRule` (папка `Settings/KindSettings/KindPrioritySettings/Rules/Gene/` проекта интеграции): одна генетическая черта, направление «ниже»/«выше» — клик по подписи строки — и порог в целых процентах от 0 до 200 (поле в строке: `BasePriorityRule.GetRowFieldWidth` и `DrawRowField`), по умолчанию 100 %. Совпадает животное со значением генетической черты строго ниже (выше) порога; значение ровно на пороге — ни то, ни другое. Пункт меню «Генетическая черта...» открывает подменю генетических черт из `AffectedStats` в порядке AG; пункт назван названием черты, без направления и порога, а добавляет правило «{генетическая черта} ниже 100 %». Вид без собираемых компоновок пункт GatherYield не получает, и пресет такому виду правило не приносит (`WorksForKind`).

Валидация — `GeneRuleGroup` (`Specs/validation-rules.md`, «Спека 11»): по генетической черте две полупрямые значений. «Ниже B» под «ниже A» избыточно при B ≤ A, «выше B» под «выше A» — при B ≥ A; «ниже A %» и «выше B %» исчерпывают генетическую черту при A > B.

Пресеты: тип `Gene` формата версии 2 (`V2PriorityGeneRulePreset`, конвертер регистрируется безусловно — пресет читается и без мода); порог — доля нормы (1.0 — 100 %), вне диапазона 0–2 приводится к ближайшей границе, не числом — к норме. Сейв: стат по defName (`Scribe_Defs`), `above`, `threshold` — та же доля нормы, по умолчанию 1.0. Значение генетической черты, которое не является конечным числом (NaN, бесконечность — испорченная запись чужого сейва), читается как отсутствие значения: правило не совпадает ни в одну сторону.

## Без AG

- **Без AG**: своих статов мод нет, и правило по ним при загрузке отбрасывается (def не разрешается, `BasePriorityRule.HasNullDef`) — как черты без ATS. Правило по ванильному стату и по дикости при выключенной `wildnessMode` остаётся в списке и никогда не совпадает: данных генетической черты нет, строка несёт жёлтую пометку. Пункта «Генетическая черта...» в меню нет — источник пунктов регистрируется только при активном моду.
