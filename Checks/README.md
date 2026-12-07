# Checks — автоматические проверки мода

Два слоя вне игры, от дешёвого к дорогому. Каким слоем что проверять — `AGENTS.md`, раздел «Тестирование». Каждая
команда печатает итог одной последней строкой и выходит с нулём только при успехе.

## Запуск

| Команда | Что делает | Нужно от машины |
|---|---|---|
| `node Checks/Tools/static.js` | ключи переводов, оба языка, концы строк рабочего дерева | Node.js |
| `bash Checks/run-all.sh 1.6` или `1.7` `[<харнесс>…]` | статика, затем харнессы версии; без имён — набор по умолчанию; `WORKTREE=<папка>` — другое дерево | для 1.7: .NET 10 SDK и `RIMWORLD_GAME_DIR` |
| `bash Checks/export-check.sh <дерево> <1.6\|1.7>` | DLL в HEAD — чистая сборка дерева: `git archive` во временную папку, сборка, побайтовое сравнение | `ATS_MOD_DIR` в `.env` дерева |
| `bash Checks/jit17.sh` | каждый метод сборок 1.7 компилируется, как их грузит игра: отсутствующий тип или член виден здесь | `RIMWORLD_GAME_DIR`, `HARMONY_MOD_DIR`, `ATS_MOD_DIR` |
| `bash Checks/Mutations/mutate-<имя>.sh <дерево> [1.6\|1.7]` | ломает по одной строке логики и ждёт красный харнесс; `MUTATIONS="M3 M4"` — только эти мутации | как у харнесса |

Имена переменных и их смысл — `.env.example` в корне репозитория.

## Устройство

| Папка или файл | Что там |
|---|---|
| `Harnesses/<имя>/` | харнесс: консольный проект, который ссылается на настоящие DLL мода и на замены сборок игры, Unity и ATS, вызывает статические конструкторы мода и печатает `ok/FAIL имя: факт` и итог `N checks, M failures` |
| `Stubs/` | замены: `asm-stub` (`Assembly-CSharp`, с `unity-stub` для `UnityEngine.CoreModule`), `ats-stub` (`AnimalTraits`) и их копии `*17` для .NET 10, где `asm-stub17` берёт типы Unity из `UnityStubs.dll` самой игры |
| `Mutations/` | мутации: `mutate-<имя>.js` ломает одну строку логики (по буквальной строке или регулярному выражению), `mutate-<имя>.sh` гоняет все мутации набора и возвращает дерево как было |
| `Data/hediffs/` | таблицы игры для `hediff-groups-check`: `kinds.csv` (виды хедиффов), `hediffs.csv`, `effective.csv`; `survey.ps1`, `survey2.ps1` — как они собраны из `Data` игры |
| `Tools/static.js` | статика: константы ключей и `<ASM.…>` обоих языков, использования `XxxKeys.Y`, одинаковые ключи и подстановки двух языков, концы строк |
| `Tools/sex-table.js`, `Tools/train-table.js` | таблицы данных игры «вид × пол и беременность» и «вид × умение» (наследование XML): откуда взяты ожидания харнессов |
| `build-stubs.sh`, `run-all.sh`, `run-net10.sh`, `export-check.sh`, `jit17.sh`, `env.sh` | запускатели; `env.sh` читает `.env` репозитория |

Харнесс пишется под ветку: он собирается против сборок мода в `<версия>/Assemblies` и называет типы этой ветки.
`BUILD FAILED` у харнесса чужой ветки — норма.

## Харнессы и правила спек

Какие именно правила закрыты — раздел «Проверка» в самой спеке.

| Харнесс | Что проверяет | Спеки |
|---|---|---|
| `applicability-check` | пометки «не применима к виду» у черт ATS: таблица выбора черт и строки правил | `kind-settings` |
| `marks-check` | те же пометки и пометки условий, которых у вида не бывает | `kind-settings`, `special-rules` |
| `preset-check` | пресеты списков: свой скоуп, срез более широкого, отсутствующие def'ы | `presets` |
| `save-roundtrip` | каждое поле правил списков приоритетов и спец-правил пишется и читается назад | `save-compatibility` |
| `scrolllayout-check` | раскладка прокрутки таблицы менеджера забоя | `slaughter-manager-window` |
| `composite-conditions-check` | составные условия спец-правил: кого находят, подписи, группы, замены, файловая форма | `special-rules`, `save-compatibility` |
| `hediff-groups-check` | меню хедиффов по видам, правила «имеет хедифф» и «любое из вида», их валидация, дефы интеграции | `kind-settings`, `integrations`, `validation-rules`, `special-rules` |
| `sexless-animals-check` | виды без пола и без беременности: корзины, лимиты, пометки, колонки таблицы, условия | `kind-settings`, `slaughter-list`, `slaughter-manager-window`, `pregnant-slaughter`, `special-rules` |
| `special-conditions-check` | условия спец-правил: списки, мёртвые элементы, защита и обязательный забой, замены, пресеты, файловые формы | `special-rules`, `save-compatibility` |
| `training-applicability-check` | уровни обучения и умения, которым животное вида не обучится: пометки строк, подменю, условия | `kind-settings`, `special-rules` |

Вне набора по умолчанию:

| Харнесс | Почему вне набора |
|---|---|
| `trait-pairs-check` | пары правил черт общими валидаторами (`validation-rules`); нужно дерево, где эти валидаторы есть |
| `traittable-layout-check` | раскладка прокрутки таблицы черт; нужно дерево, где эта раскладка есть |
| `closure-test` | печатает проблемы замыкания синтетических списков правил (`validation-rules`) и ничего не утверждает — инструмент отладки валидаторов |
| `rank-log-check` | после `bash Checks/build-stubs.sh 1.6`: `dotnet run --project Checks/Harnesses/rank-log-check -c Release -- <папка сборок>` — порядок забоя в корзине и строки подробного лога; одна сборка харнесса служит обеим сторонам «до и после» |

Мутации:

| Набор | Харнесс, который должен покраснеть |
|---|---|
| `mutate-sexless` | `sexless-animals-check` |
| `mutate-training` | `training-applicability-check` |
| `mutate-composite` | `composite-conditions-check` |
| `mutate-hediff` | `hediff-groups-check` |
| `mutate-conditions` | `special-conditions-check` |
| `mutate-layout.js` | раскладка таблицы черт (`traittable-layout-check`); применяется вручную: `node mutate-layout.js <Dialog_TraitTable.cs> <M1..M4>` |

## Что харнессами не закрыто

Спеки `hidden-elements`, `individual-protection` и большая часть `presets`, `slaughter-list`,
`slaughter-manager-window`, `special-rules` проверками вне игры не закрыты — в каждой спеке это сказано в разделе
«Проверка». Непокрытые правила закрываются харнессом, когда задачу всё равно трогают эту спеку. Поведение на
настоящей карте и вид окон и таблиц проверяются в игре вручную.

## Новый харнесс

1. Папка в `Harnesses/`, проект — копия любого харнесса: те же ссылки по относительным путям, тот же `AsmDir`.
2. Итог — последняя строка `N checks, M failures`, код выхода не ноль при неудачах; имя проверки — как имя правила спеки.
3. Имя — в `DEFAULT` списка `Checks/run-all.sh`; правило спеки — в раздел «Проверка» спеки.
4. Сломайте строку логики, которую проверяет новый харнесс: он должен покраснеть.
