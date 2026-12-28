# AGENTS.md — справка для агента

Репозиторий `vese/RimworldAnimalSlaughterManager`: мод **Animal Slaughter Manager** для **RimWorld 1.6**; эта ветка — 1.6.

Этот файл — индекс и то, что нужно в каждой задаче: читайте по разделам (`grep -n "^#"`, затем нужный). Остальное берите под задачу:

| Задача | Читать |
|---|---|
| Собрать, закоммитить, переводы, текстуры, перечисления | этот файл: «Сборка», «Коммит», «Типичные правки / грабли» |
| Поведение фичи; новое поведение | спека из «Карты фич» — по заголовку; новое поведение — сначала спека (`Specs/README.md`) |
| Новое правило, условие, конвертер, контракт, интеграция; куда положить тип | `Docs/Architecture.md` |
| Что уже сверено у игры и у ATS по декомпиляции | `Docs/RimworldApi.md`, `Docs/AnimalTraitsSystem.md` |
| Кто на кого ссылается (схемы фич) | `Docs/Features.md`; интеграция чужого мода — `Docs/Integrations.md` |
| Проверить | «Тестирование» |

Схемы фич по проектам (Mermaid; рёбра — ссылки на типы, вычисленные по коду) — `Docs/Features.md`:
проекты мода, точки входа и патчи, поток забоя, настройки, пресеты, окна, зависимости фич,
интеграции ATS и Animal Genetics. При переносе типа между фичами — править и схему.

Что куда пишется, чтобы справка не росла: поведение — в спеку, не сюда; сверенное у игры или чужого мода — одной строкой в `Docs/RimworldApi.md` или `Docs/AnimalTraitsSystem.md`; новый слой или правило устройства — в `Docs/Architecture.md`; новая фича — строка в «Карте фич». Где какой тип лежит, здесь не перечисляют — в карте только точка входа.

## Раскладка репозитория

```
About/, Defs/, Patches/      метаданные мода; колонка индивидуальной защиты: def и её вставка в таблицу «Животные»
1.6/Assemblies/              DLL 1.6 (мод, интеграции ATS и Animal Genetics)
Languages/                   переводы (English, Russian)
Textures/                    иконки: UI/Icons/ASM_<имя>_932daf
Docs/, Specs/                справка (этот файл — индекс), схемы фич, спеки поведения
Checks/                      автоматические проверки — внешний набор целиком, с 18.12.2026 (состав и запуск — Checks/README.md): Harnesses/ (харнессы вне игры — консольные проекты над настоящими DLL мода и заменами сборок игры, Unity и ATS из Stubs/; там же оракулы — переборные сверки валидаторов, со своим run.sh), Mutations/ (ломают строку логики — харнесс должен покраснеть), Data/ (таблицы дефов игры), Tools/ (статика, таблицы, судья исходного прогона мутаций), lua/ (сценарии моста и пробы окон), run-all.sh, run-game-check.mjs; путей машины нет — относительные пути и .env
Source/AnimalSlaughterManager/                                  мод, один проект; фичи — в «Карте фич»
Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/  интеграция ATS: отдельный проект и DLL,
                                                              ссылается на мод (не наоборот); состав — в её README
Source/AnimalSlaughterManager.Integrations.AnimalGenetics/  интеграция Animal Genetics: отдельный проект и DLL,
                                                              ссылается на мод (не наоборот); Docs/AnimalGenetics.md
```

## Карта фич

Спека — поведение и критерий приёмки; «Код» — точка входа в `Source/AnimalSlaughterManager/`.

| Фича | Спека | Код |
|---|---|---|
| Список забоя: подмена ванильного списка, корзины и лимиты, порядок выбора, вид без пола в движке, лог выбора | `Specs/slaughter-list.md` | `Slaughter/`: `SlaughterListBuilder`, `CullBucket`, `ASM_MapComp` |
| Правила приоритетов вида: списки правил, возраст вида, правила по тренировке, хедиффам, беременности, чертам и генетическим чертам Animal Genetics | `Specs/kind-settings.md` | `Settings/KindSettings/KindPrioritySettings/`: `KindPrioritySettings`, `Rules/`, `Common/RuleBucket` |
| Спец-правила вида (защита, обязательный забой) и условия особых списков | `Specs/special-rules.md` | `Settings/KindSettings/SpecialSettings/`: `SpecialRulesSet`, `Rules/ConditionSpecialRule`, `Conditions/SpecialListCondition` |
| Валидация списков правил | `Specs/validation-rules.md` | `KindPrioritySettings/Validation/`, `Alerts/` |
| Окно настроек вида: вкладки «Приоритеты», «Особые правила», «Общие» | `Specs/kind-settings.md` | `AnimalsTab/SlaughterManager/KindSlaughterSettings/` |
| Окно «Менеджер забоя» | `Specs/slaughter-manager-window.md` | `AnimalsTab/SlaughterManager/Dialog_SlaughterManager` |
| Колонка беременных и беременные в списке забоя | `Specs/pregnant-slaughter.md` | `Settings/PregnantSlaughter/` |
| Индивидуальная защита | `Specs/individual-protection.md` | `Settings/IndividualProtection/`, `Gizmos/IndividualProtection/`, `AnimalsTab/IndividualProtection/` |
| Скрытие ванильной кнопки забоя | `Specs/hidden-elements.md` | `System/ASMMod` (`hideVanillaSlaughterButton`), `AnimalsTab/Buttons/` |
| Перелёт гравикорабля (Odyssey): настройки мода едут с кораблём по режиму в настройках мода — B, A или C; запас — копия настроек карты взлёта в компоненте игры | `Specs/gravship-settings.md` | `Settings/Gravship/`, `Slaughter/Patches/Patch_Gravship`, `System/ASMSettings` (`gravshipSettingsMode`) |
| Показ невозможных пунктов (настройка мода) | `Specs/impossible-items.md` | `System/ImpossibleItemsHelper` (`ASMMod.Settings.showImpossibleItems`); подменю умений обоих семейств, таблица выбора черт интеграции |
| Пресеты: файл, окна, применение | `Specs/presets.md` | `Presets/`: `PresetRepository`, `PresetSerializer`, `Converters/`, `Windows/` |
| Совместимость сейвов, форматы main | `Specs/save-compatibility.md` | `Legacy/`, `Presets/Converters/V1/` |
| Контракты с чужими модами | `Specs/integrations.md` | `System/ServiceRegistry`, `Docs/Integrations.md` |
| Черты Animal Traits System; их доля — измерение сигнала сортировки забоя | `Specs/slaughter-list.md` (сигналы) | `Docs/AnimalTraitsSystem.md`, проект интеграции |
| Генетические черты Animal Genetics — правило приоритетов «{генетическая черта} ниже/выше {порог} %», сигналы сортировки забоя и такое же условие особых списков | `Specs/slaughter-list.md` (сигналы), `Specs/special-rules.md` (условие) | `Docs/AnimalGenetics.md`, проект интеграции |

## Сборка

Мод — три SDK-style .csproj, `net472` (RimWorld 1.6 = Unity 2022.3 / Mono), ссылается на API через NuGet **`Krafs.Rimworld.Ref` 1.6.\*** (reference-only, игра для сборки не нужна) и **`Lib.Harmony` 2.\*** (только компиляция; сама библиотека уже в игре).

```bash
dotnet build AnimalSlaughterManager.sln -c Release   # три DLL в 1.6/Assemblies/: мод и две интеграции — ATS и Animal Genetics (мод ни на что не ссылается, поэтому одного его проекта мало)
```

Интеграции компилируются против `AnimalTraits.dll` самого ATS (`ATS_MOD_DIR`) и `AnimalGenetics.dll` самого Animal Genetics (`AG_MOD_DIR`); без них решение не собирается — только проект мода `Source/AnimalSlaughterManager/AnimalSlaughterManager.csproj`. Сборка мода от них не зависит.

Собранные DLL коммитятся (в `.gitignore` исключены только `**/bin`, `**/obj`, `**/Assemblies/*.pdb|*.xml`). **Перед коммитом — собрать.**

`CopyToGame.bat` — на машине с игрой: копирует `About`, `1.6/Assemblies` (как лежат в рабочей папке — ничего не собирает и git не трогает), `Defs`, `Patches`, `Languages`, `Textures` в папку мода `DEST` из `.env` и запускает игру. `BuildAndCopyToGame.bat` — то же после `dotnet build AnimalSlaughterManager.sln -c Release` (для проверки ещё не закоммиченных изменений). Перед копированием удаляет `DEST` целиком — это должна быть папка самого мода, а не корень Mods, не папка другого мода и не папка игры; какую папку удалять, решает только `DEST` из `.env` (одноимённая переменная окружения не учитывается). Скрипт останавливается с ошибкой, ничего не удаляя, когда в `DEST` лежит `.git`, `.env` или `CopyToGame.bat` (репозиторий), существующая непустая папка не несёт `About/About.xml` (не папка мода) или `About/About.xml` в ней называет другой `packageId` (чужой мод; у `Data/Core` игры тоже есть `About/About.xml`) — папка этого мода узнаётся по `packageId` из `About/About.xml`; файл разбирается как XML (средствами PowerShell), поэтому аддон, зависящий от этого мода, — чужой, а нет PowerShell или файл не разбирается — отказ.

Пути, зависящие от машины (папка мода в игре, декомпиляции RimWorld и ATS, папки модов ATS и Harmony, папки игры и её данных, `gabs.exe`), в
репозитории не лежат — они в `.env` в корне (`KEY=VALUE`; файл в UTF-8 без BOM, в `.gitignore`, образец с описанием
переменных — `.env.example`). Файл построчно читает `CopyToGame.bat` (а `BuildAndCopyToGame.bat` — через него), поэтому комментарии в нём —
строки с `;` в начале (строку с `#` скрипт примет за переменную). Нужен такой путь — прочитать
`.env`; файла нет — создать из `.env.example` и спросить значения. В документах и коде — только
имена переменных, без значений.

## Коммит

- Сообщение — `<тип>: <что сделано>` по-русски (`feat`, `fix`, `refactor`, `docs`, …); один смысл на коммит. Документация — отдельным коммитом `docs:`, код и сборки он не меняет.
- Перед коммитом собрать; собранные DLL коммитятся вместе с кодом (см. «Сборка»).

## Проверенный API

Сверенное по декомпиляции: игра — `Docs/RimworldApi.md`, ATS — `Docs/AnimalTraitsSystem.md`. Заново не сверять; новое сверенное — одной строкой туда.

## Типичные правки / грабли

- Гизмо и кнопки для животных — гейтить `RaceProps.Animal`: `CanEverAutoSlaughter` его не проверяет (`Docs/RimworldApi.md`).
- Группа валидации: состояние (блок, флаг) помнит каждую заявку подходящего правила, а не только первую — из заявок `RuleGroup.GetNeededClaimers` выбирает те, что назовёт сообщение об избыточности; одна первая заявка — сообщение называет лишние правила (ASM-0068, `TrainingRuleGroup`).
- Сообщение валидации о закрытии (избыточность, исчерпание) — несколько строк: первая — заголовок с именами правил, остальные — множества (`RuleGroup.GetSetsInfo`; имя множества — `RuleNamingHelper.GetSetName`). Группа передаёт в `MarkRedundant`/`MarkExhausts` закрывшие правила (`GetClosers`) — каждое не избыточное правило выше закрывает хотя бы одно состояние и должно быть в списке; в `TrainingRuleGroup` это первые закрывшие блоки, не `GetAllClaimers` (там и поздние матчеры закрытого блока); в `HediffSetRuleGroup` и `AnimalTraitSet` — `GetAllClaimers` (каждая заявка — закрывшее правило). Харнессы, читающие имена правил из сообщения, берут первую строку.
- Замыкание тренировки с видом перебирает животных вида — подмножества умений, которые игра даёт виду (`TrainingRuleGroup.ValidateKindClosure`); вид передаётся из окна правил через `IKindRuleGroup`, без вида — прежние три блока (`ValidateKindlessClosure`). Дубликат замыкание избыточным не помечает (`RuleGroup.HasTwin` — правило, у которого в группе есть дубль, выше или ниже): о нём говорит одно сообщение о дубле. Правила — «Умения вида», «Дубликат» `Specs/validation-rules.md` (ASM-0070).
- Кэш списка забоя: сбрасывать через ванильные `Notify_*` (Postfix); изменения настроек — через `SettingsChangeTracker.Raise()` — и подтверждённый сброс тоже: каждый метод сброса зовёт его сам (возраст вида и списки правил — когда есть что отменять; особые списки — всегда), а не надеется на сообщение соседней части (ASM-0071). Флажок «Беременные» ванильного окна забоя менеджера не уведомляет (`Docs/RimworldApi.md`, `Dialog_AutoSlaughter`) — за ним следит `Patch_AutoSlaughter_Window` и сообщает сам; новое место, где игра пишет `allowSlaughterPregnant`, требует того же.
- На статическое событие (`SettingsChangeTracker.Changed`) не подписывать экземпляры карты: игра не деинициализирует карты при смене игры, подписанный компонент держит свою карту (утечка, #166). Подписка одна — статический обработчик `ASM_MapComp` по `Current.Game.Maps` (`Docs/Architecture.md`, «Движок забоя»).

- Данные, которые должны ехать с пешкой между картами (караван, капсула, гравикорабль), — не в `ASM_MapComp`: компонент карты принадлежит карте. Для игры целиком — компонент игры (`ASM_GameComp`, `Settings/IndividualProtection/`): его создаёт сама игра (`Game.FillComponents`), def не нужен; читатели спрашивают `IndividualProtectionHelper`, который ищет хранилище в `Current.Game` при каждом вопросе (`Docs/Architecture.md`, «Движок забоя»). То же для запаса перелёта гравикорабля — `GravshipSettingsHelper` (`Settings/Gravship/`).
- Патчи игры с типами Odyssey в сигнатуре (`Gravship`, `Building_GravEngine` — `Patch_Gravship`) на стабах набора не загружаются: харнесс проверяет чистую логику в хранилище и помощнике (`GravshipSettingsStore`, `GravshipSettingsHelper.BeforeLaunch`/`AfterLaunch`/`LaunchBroke`/`ApplyTo`), патч только называет карты и следует порядку игры: `GenerateGravship` под конец деспавнит двигатель (его `Map` — `null`), поэтому запас берётся префиксом, постфикс подтверждает при корабле, финалайзер сбрасывает при исключении — харнесс играет этот порядок своим stand-in двигателя; `[HarmonyPrepare]` → `ModsConfig.OdysseyActive` — без DLC патч не ставится. Копия настроек — раунд-трип Scribe через файл (`ScribeSaver.InitSaving`/`ScribeLoader.InitLoading`, `GravshipSettingsStore.Capture`); стабам нужны тонкие члены того же API (`Checks/Stubs/asm-stub/ScribeTree.cs`). `Scribe_Deep.Look<T>` в 1.6 не требует `IExposable` на этапе компиляции, а без него игра пишет ошибку и узла не даёт: класс, который бывает глубоким узлом, объявляется `IExposable` (`SlaughterSettings`).
- Окно, рисующее строку с `Dropdown.Draw` (`ASMMod.DoSettingsWindowContents` — режим перелёта), на стабах идёт через `Widgets.ButtonText`, `Text.Anchor`, `GUI.enabled`, `UIConstants.ButtonHeight`, `Listing.GetRect` и `TooltipHandler.TipRegion`; `TextAnchor` и `GUI` лежат в `UnityEngine.TextRenderingModule` и `UnityEngine.IMGUIModule`, которых у стаба нет — харнесс перенаправляет их на его одну сборку (`reset-confirm-check`: `AssemblyResolve`).
- Списки def'ов — только через `DefListCache` (`System/`); чужой def (вставить колонку в таблицу) меняют XML-патчем из `Patches/`, не из статического конструктора — почему, в `Docs/RimworldApi.md`, «Сейвы и def'ы».
- Строка мода в логе — только через `LogHelper` (`System/`): карта первым аргументом, `null` — только для строк правила «Карта в строке лога» (`Specs/slaughter-list.md`: файлы пресетов, интеграции, отладка); прямой вызов `Log.*` или литерал `[ASM]`/`ASM:` вне помощника красит `Checks/Tools/static.js`.
- Переводы: новый ключ — константа в `ASMKeys` + строка в обоих `Languages/*/Keyed/ASM.xml`; без строки в файле в интерфейсе появится сырой ключ.
- Окно, производное от `Dialog_MessageBox` игры (подтверждение с чекбоксом — `Dialog_ConfirmGlobalChange`): в инициализаторе базового конструктора нельзя назвать метод наследника (CS0120) — действия базе передаёт держатель; свою строку — она над кнопками базы, как чекбоксы в `Dialog_ConfirmModUpload` игры, — окно рисует после базы, вызванной с тем же `inRect`: кнопки базы привязаны к нижнему краю прямоугольника (`inRect.height - ButtonHeight`), укороченный прямоугольник поднимает их вместе с текстом, и строка оказывается под ними (замечание пользователя, 17.12.2026); строка стоит в нижней части поля текста, текст в неё заходить не должен (`Docs/RimworldApi.md`, «Окна и виджеты»). Такое окно — не `MapWindow` (базовый класс занят окном игры): с картой оно само не уходит, но, пока оно открыто, сменить карту нельзя (`Docs/RimworldApi.md`); это единственное окно мода не на `MapWindow`, и `mapwindow-check` ждёт ровно его.
- Настройка мода, сменённая вне окна настроек мода, в файл сама не попадает: игра пишет настройки только в `Dialog_ModSettings.PreClose` и в `Dialog_Options` — после смены поля зовите `ASMMod.Settings.Write()` (`Dialog_ConfirmGlobalChange`). Окно, открытое из окна мода и не закрытое с ним само, закрывайте в `PreClose` владельца, кроме окна, производного от `Dialog_MessageBox`: пока оно открыто, владелец не закрывается (правило — строкой выше); стек меняется под циклом, идите сверху по индексатору (`Dialog_KindSlaughterSettings`).
- Перечисление — в `Common/` своей области (`KindPrioritySettings/Common/`, `SpecialSettings/Common/`, `Shared/PreferenceSettings/Common/`, `PregnantSlaughter/Common/`, `Presets/Common/`), в своём файле, одним типом; класс-помощник остаётся при своём модуле, в файле своего имени (`Rules/Hediff/HediffKindExtensions.cs`, `Conditions/Hediff/HediffConditionKinds.cs`); вложенное в класс перечисление остаётся в классе.
- Концы строк: тексты в рабочем дереве — CRLF, только `Checks/**/*.sh` — LF (`.gitattributes`: bash останавливается на CR). После скриптовой правки — `node Checks/Tools/static.js`.
- Текстуры мода лежат под путями `UI/Icons/ASM_<имя>_932daf` (`ASM_ModIcon_932daf`, `ASM_Settings_932daf`, `ASM_Shield_932daf`, `ASM_Warning_932daf`; исходник SVG рядом, PNG — его снимок): `ContentFinder` ищет текстуру по пути во всех загруженных модах, с конца списка к началу, и возвращает первую найденную — путь, совпавший с чужим модом, отдаст обоим модам одну картинку. Новую текстуру называть по этой схеме.
- Окно, показывающее настройки карты (менеджер забоя, настройки вида, окна пресетов, таблица выбора черт интеграции), — наследник `MapWindow` (`Ui/`): оно закрывается само при смене карты. Окно не на нём ловит `mapwindow-check`.
- Класс, чья база есть только в игре (`Alert`, `PawnColumnWorker`), на стабах набора не загружается — вместе с каждым типом, вложенным в него; `condition-scope-check` ходит по типам сборки и падает на таком. Метод-группа, переданная как делегат (`helper.F(x, Method)`), заставляет компилятора вложить в класс свой `<>O` — передавайте функцию статическим полем (`private static readonly Func<…> Name = Get…;`), не лямбдой (та вкладывает `<>c`).

## Тестирование

Проверки лежат в `Checks/` (состав, запуск и карта «харнесс → правило спеки» — `Checks/README.md`). Три слоя, от дешёвого к дорогому:

1. **Статика** — `node Checks/Tools/static.js`, `node Checks/Tools/spec-checks.js` и `node Checks/Tools/lua-subset-check.js`: ключи переводов, оба языка, файловые имена моделей пресетов (по исходникам обеих сборок: условие особых списков — `<вид>Condition`, правило приоритетов — `<вид>`), концы строк рабочего дерева; разделы «Проверка» спек — названные харнессы и сценарии существуют, названные правила есть в своей спеке; сценарии `Checks/lua/` — внутри подмножества Lua моста (мост отказывает сценарию целиком до его первой строки, без стража это видно только прогоном в игре). Без сборки и игры.
2. **Харнессы вне игры** — `bash Checks/run-all.sh 1.6|1.7 [<харнесс>…]`: консольные проекты, которые ссылаются на настоящие DLL мода и на замены `Assembly-CSharp`, Unity и ATS (`Checks/Stubs/`), вызывают статические конструкторы мода и печатают `ok/FAIL имя: факт` и итог `N checks, M failures`. Для логики: расчёты, правила, приоритеты, сохранение и загрузку, валидацию. Харнесс пишется под ветку: `BUILD FAILED` у харнесса чужой ветки — норма; `composite-conditions-check` в наборе по умолчанию красен (`BUILD FAILED`) до вливания PR #60/#61 — тоже норма. Переборные оракулы идут своим `run.sh` (в `run-all.sh` не входят). Для 1.7 нужны .NET 10 SDK и `RIMWORLD_GAME_DIR` в `.env`; `sexless-animals-check` читает декомпиляцию игры — `RIMWORLD_DECOMPILED`. Сборки, харнессы, мутации, оракулы, `export-check.sh` и `jit17.sh` идут по одной на машину: сценарии `Checks/` сами берут общую блокировку (`solo`) через `tools\machine-lock.mjs` репозитория инструкций — его корень `AGENTSDOCS_ROOT` (окружение, затем `.env`); обёртка не нужна, без него — стоп с кодом 2.
3. **Прогон в игре** — `node Checks/run-game-check.mjs`: одной командой собирает дерево, кладёт мод в `Mods\` игры, переключает `ModsConfig.xml`, `Prefs.xml` и файл настроек мода, запускает игру через GABS, гоняет сценарии `Checks/lua/` (каждый печатает `FAIL …` и итог `N checks, M failures`; предел одного сценария — `--scenario-timeout`, 240 с: старт отладочной карты идёт внутри вызова; сам мост останавливает скрипт после 60 с, поэтому сценарий со стартом карты пишется фазами `-- @phase <имя>` (`Checks/Tools/lua-phases.mjs`): каждая фаза — свой вызов со своим итогом, раннер суммирует итоги), читает ошибки `Player.log` и всегда останавливает игру — только запущенную им самим, чужую не трогает — и возвращает всё как было, конфиги — лишь когда игра не работает вовсе. Для того, чему нужна живая карта. Без `--scenario` — `mod-settings.lua` и `smoke.lua`; `--ats` добавляет Animal Traits System. Раннер сам берёт общую блокировку машины (`game`) сразу после предпроверок — до сборки — и держит её до возврата конфигов: второй прогон и тяжёлая работа других сессий ждут его. Инструмент — `tools\machine-lock.mjs` репозитория инструкций, его корень задаёт `AGENTSDOCS_ROOT` (окружение или `.env`); обёртка не нужна. В `--manual` блокировка берётся с арендой и живёт до `--finish`, а игра, запущенная агентом, известна `--finish` только по pid (`--pid`).

Правила:

- Правило спеки о логике получает проверку в харнессе под тем же именем, что правило, в той же задаче; новый харнесс — в `DEFAULT` списка `run-all.sh`, новый сценарий — в `DEFAULT_SCENARIOS` раннера и в таблицу `Checks/README.md`, и спека называет их в своём разделе «Проверка». Поведение на карте — сценарием; правило окна или графики, чему нужен вид, остаётся ручным (мост RimBridgeServer 1.7 не рисует кадры), и в отчёте так и пишут.
- Сломайте одну строку логики — харнесс должен покраснеть: `bash Checks/Mutations/mutate-<набор>.sh <дерево> [1.6|1.7]`; иначе он ничего не проверяет. Мутации — когда менялись логика правил или сам харнесс. Запускатель сначала гоняет харнесс без мутаций (`Tools/baseline.sh`): красный харнесс ловит любую мутацию и ничего не доказывает. Строка, которую ломала мутация, ушла из кода — мутация в том же PR переезжает на новое место или уходит из таблицы с записью в её комментарии: `NOT APPLIED` у запускателя — тоже неудача.
- Перед коммитом с пересобранными DLL: `bash Checks/export-check.sh <дерево> <1.6|1.7>` — DLL в коммите побайтово равна чистой сборке дерева; для 1.7 ещё `bash Checks/jit17.sh` — каждый метод сборок компилируется, как в игре.
- Машина без игры: статика работает всегда; харнессы 1.6, мутации и оракулы — при `AGENTSDOCS_ROOT` (блокировка машины); прогон в игре, харнессы 1.7 и `jit17.sh` — нет.
