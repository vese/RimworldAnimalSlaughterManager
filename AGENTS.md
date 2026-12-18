# AGENTS.md — справка для агента

Репозиторий `vese/RimworldAnimalSlaughterManager`: мод **Animal Slaughter Manager** для **RimWorld 1.6 и 1.7**; эта ветка — 1.7.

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
интеграция ATS. При переносе типа между фичами — править и схему.

Что куда пишется, чтобы справка не росла: поведение — в спеку, не сюда; сверенное у игры или чужого мода — одной строкой в `Docs/RimworldApi.md` или `Docs/AnimalTraitsSystem.md`; новый слой или правило устройства — в `Docs/Architecture.md`; новая фича — строка в «Карте фич». Где какой тип лежит, здесь не перечисляют — в карте только точка входа.

## Раскладка репозитория

```
About/, Defs/, Patches/      метаданные мода; колонка индивидуальной защиты: def и её вставка в таблицу «Животные»
1.6/Assemblies/              DLL 1.6 (мод, интеграция ATS) — в этой ветке не собираются, приходят из release/1.6 вливанием
1.7/Assemblies/              DLL 1.7 (.NET 10): мод и интеграция ATS
Languages/                   переводы (English, Russian)
Textures/                    иконки: UI/Icons/ASM_<имя>_932daf
Docs/, Specs/                справка (этот файл — индекс), схемы фич, спеки поведения
Source/AnimalSlaughterManager/                                  мод, один проект; фичи — в «Карте фич»
Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/  интеграция ATS: отдельный проект и DLL,
                                                              ссылается на мод (не наоборот); состав — в её README
```

## Карта фич

Спека — поведение и критерий приёмки; «Код» — точка входа в `Source/AnimalSlaughterManager/`.

| Фича | Спека | Код |
|---|---|---|
| Список забоя: подмена ванильного списка, корзины и лимиты, порядок выбора, вид без пола в движке, лог выбора | `Specs/slaughter-list.md` | `Slaughter/`: `SlaughterListBuilder`, `CullBucket`, `ASM_MapComp` |
| Правила приоритетов вида: списки правил, возраст вида, правила по тренировке, хедиффам, беременности, чертам | `Specs/kind-settings.md` | `Settings/KindSettings/KindPrioritySettings/`: `KindPrioritySettings`, `Rules/`, `Common/RuleBucket` |
| Спец-правила вида (защита, обязательный забой) и условия особых списков | `Specs/special-rules.md` | `Settings/KindSettings/SpecialSettings/`: `SpecialRulesSet`, `Rules/ConditionSpecialRule`, `Conditions/SpecialListCondition` |
| Валидация списков правил | `Specs/validation-rules.md` | `KindPrioritySettings/Validation/`, `Alerts/` |
| Окно настроек вида: вкладки «Приоритеты», «Особые правила», «Общие» | `Specs/kind-settings.md` | `AnimalsTab/SlaughterManager/KindSlaughterSettings/` |
| Окно «Менеджер забоя» | `Specs/slaughter-manager-window.md` | `AnimalsTab/SlaughterManager/Dialog_SlaughterManager` |
| Колонка беременных и беременные в списке забоя | `Specs/pregnant-slaughter.md` | `Settings/PregnantSlaughter/` |
| Индивидуальная защита | `Specs/individual-protection.md` | `Settings/IndividualProtection/`, `Gizmos/IndividualProtection/`, `AnimalsTab/IndividualProtection/` |
| Скрытие ванильной кнопки забоя | `Specs/hidden-elements.md` | `System/ASMMod` (`hideVanillaSlaughterButton`), `AnimalsTab/Buttons/` |
| Пресеты: файл, окна, применение | `Specs/presets.md` | `Presets/`: `PresetRepository`, `PresetSerializer`, `Converters/`, `Windows/` |
| Совместимость сейвов, форматы main | `Specs/save-compatibility.md` | `Legacy/`, `Presets/Converters/V1/` |
| Контракты с чужими модами | `Specs/integrations.md` | `System/ServiceRegistry`, `Docs/Integrations.md` |
| Черты Animal Traits System | — | `Docs/AnimalTraitsSystem.md`, проект интеграции |

## Сборка

Мод — два SDK-style .csproj, `net10.0` (RimWorld 1.7 = .NET 10), ссылается на API через NuGet **`Krafs.Rimworld.Ref` 1.7.\***
(reference-only, игра для сборки не нужна) и **`Lib.Harmony` 3.0.0-\*** (только компиляция; в 1.7 Harmony 3 — отдельный мод
Harmony). Нужен .NET SDK 10.

```bash
dotnet build AnimalSlaughterManager.sln -c Release   # две DLL в 1.7/Assemblies/: мод и интеграция ATS (мод ни на что не ссылается, поэтому одного его проекта мало)
```

Интеграция компилируется против `AnimalTraits.dll` самого ATS (`ATS_MOD_DIR`); без неё решение не собирается — только проект мода `Source/AnimalSlaughterManager/AnimalSlaughterManager.csproj`. Сборка мода от ATS не зависит.

Собранные DLL коммитятся (в `.gitignore` исключены только `**/bin`, `**/obj`, `**/Assemblies/*.pdb|*.xml`). **Перед коммитом — собрать.** Ветка поддерживает только свою версию игры: `1.6/Assemblies` в ней не собираются и не меняются,
они приходят из `release/1.6` вливанием. Правки, которых нет в IL (например nullable-аннотации), оставляют DLL байт-в-байт.

`CopyToGame.bat` — на машине с игрой: копирует `About`, `1.6/Assemblies`, `1.7/Assemblies` (как лежат в рабочей папке — ничего не собирает и git не трогает), `Defs`, `Patches`, `Languages`, `Textures` в папку мода `DEST` из `.env` и запускает игру. `BuildAndCopyToGame.bat` — то же после `dotnet build AnimalSlaughterManager.sln -c Release` (для проверки ещё не закоммиченных изменений). Перед копированием удаляет `DEST` целиком — это должна быть папка самого мода, а не корень Mods, не папка другого мода и не папка игры; какую папку удалять, решает только `DEST` из `.env` (одноимённая переменная окружения не учитывается). Скрипт останавливается с ошибкой, ничего не удаляя, когда в `DEST` лежит `.git`, `.env` или `CopyToGame.bat` (репозиторий), существующая непустая папка не несёт `About/About.xml` (не папка мода) или `About/About.xml` в ней называет другой `packageId` (чужой мод; у `Data/Core` игры тоже есть `About/About.xml`) — папка этого мода узнаётся по `packageId` из `About/About.xml`; файл разбирается как XML (средствами PowerShell), поэтому аддон, зависящий от этого мода, — чужой, а нет PowerShell или файл не разбирается — отказ.

Пути, зависящие от машины (папка мода в игре, декомпиляции RimWorld и ATS, папка мода ATS), в
репозитории не лежат — они в `.env` в корне (`KEY=VALUE`; файл в UTF-8 без BOM, в `.gitignore`, образец с описанием
переменных — `.env.example`). Файл построчно читает `CopyToGame.bat` (а `BuildAndCopyToGame.bat` — через него), поэтому комментарии в нём —
строки с `;` в начале (строку с `#` скрипт примет за переменную). Нужен такой путь — прочитать
`.env`; файла нет — создать из `.env.example` и спросить значения. В документах и коде — только
имена переменных, без значений.

## Коммит

- Сообщение — `<тип>: <что сделано>` по-русски (`feat`, `fix`, `refactor`, `docs`, …); один смысл на коммит. Документация — отдельным коммитом `docs:`, код и сборки он не меняет.
- Перед коммитом собрать; собранные DLL коммитятся вместе с кодом (см. «Сборка»).

## Ветки версий

`release/1.6` и `release/1.7` — по ветке на версию игры, и каждая поддерживает только свою: в ветке 1.7 проекты
собирают только `net10.0`, ветвлений по версиям в коде и сборке нет — новые фичи могут выходить только для 1.7.
В ветке 1.7 лежат DLL обеих версий: собственные `1.7/Assemblies` и пришедшие из `release/1.6` `1.6/Assemblies`;
в ветке 1.6 — только 1.6.
- **Фича для 1.6** — два PR, в обе версии: ветка от `release/1.6` вливается в обе, либо у каждой версии своя ветка,
  но в ветку 1.7 подливается `release/1.6`, чтобы принести её DLL. После подливания DLL 1.7 пересобираются в ветке 1.7.
- **Фича только для 1.7** — один PR: ветка от `release/1.7` вливается в неё же.

## Проверенный API

Сверенное по декомпиляции: игра — `Docs/RimworldApi.md`, ATS — `Docs/AnimalTraitsSystem.md`. Заново не сверять; новое сверенное — одной строкой туда.

## Типичные правки / грабли

- Гизмо и кнопки для животных — гейтить `RaceProps.Animal`: `CanEverAutoSlaughter` его не проверяет (`Docs/RimworldApi.md`).
- Группа валидации: состояние (блок, флаг) помнит каждую заявку подходящего правила, а не только первую — из заявок `RuleGroup.GetNeededClaimers` выбирает те, что назовёт сообщение об избыточности; одна первая заявка — сообщение называет лишние правила (ASM-0068, `TrainingRuleGroup`).
- Сообщение валидации о закрытии (избыточность, исчерпание) — несколько строк: первая — заголовок с именами правил, остальные — множества (`RuleGroup.GetSetsInfo`; имя множества — `RuleNamingHelper.GetSetName`). Группа передаёт в `MarkRedundant`/`MarkExhausts` закрывшие правила (`GetClosers`) — каждое не избыточное правило выше закрывает хотя бы одно состояние и должно быть в списке; в `TrainingRuleGroup` это первые закрывшие блоки, не `GetAllClaimers` (там и поздние матчеры закрытого блока); в `HediffSetRuleGroup` и `AnimalTraitSet` — `GetAllClaimers` (каждая заявка — закрывшее правило). Харнессы, читающие имена правил из сообщения, берут первую строку.
- Кэш списка забоя: сбрасывать через ванильные `Notify_*` (Postfix); изменения настроек — через `SettingsChangeTracker.Raise()`.
- На статическое событие (`SettingsChangeTracker.Changed`) не подписывать экземпляры карты: игра не деинициализирует карты при смене игры, подписанный компонент держит свою карту (утечка, #166). Подписка одна — статический обработчик `ASM_MapComp` по `Current.Game.Maps` (`Docs/Architecture.md`, «Движок забоя»).
- Списки def'ов — только через `DefListCache` (`System/`); чужой def (вставить колонку в таблицу) меняют XML-патчем из `Patches/`, не из статического конструктора — почему, в `Docs/RimworldApi.md`, «Сейвы и def'ы».
- Переводы: новый ключ — константа в `ASMKeys` + строка в обоих `Languages/*/Keyed/ASM.xml`; без строки в файле в интерфейсе появится сырой ключ.
- Код, пришедший из `release/1.6`, под 1.7 может дать предупреждения `CS86xx`: у API 1.7 и у .NET 10 есть nullable-разметка, у ссылок 1.6 её нет. Место проверяется и правится в коде (`!`, `T?`), а не заглушкой; такая правка IL не меняет, поэтому её можно вносить и в ветке 1.6.
- Окно, производное от `Dialog_MessageBox` игры (подтверждение с чекбоксом — `Dialog_ConfirmGlobalChange`): в инициализаторе базового конструктора нельзя назвать метод наследника (CS0120) — действия базе передаёт держатель; свою строку — она над кнопками базы, как чекбоксы в `Dialog_ConfirmModUpload` игры, — окно рисует после базы, вызванной с тем же `inRect`: кнопки базы привязаны к нижнему краю прямоугольника (`inRect.height - ButtonHeight`), укороченный прямоугольник поднимает их вместе с текстом, и строка оказывается под ними (замечание пользователя, 17.12.2026); строка стоит в нижней части поля текста, текст в неё заходить не должен (`Docs/RimworldApi.md`, «Окна и виджеты»). Такое окно — не `MapWindow` (базовый класс занят окном игры): с картой оно само не уходит, его закрывает владелец в своём `PreClose`; это единственное окно мода не на `MapWindow`, и `mapwindow-check` ждёт ровно его.
- Настройка мода, сменённая вне окна настроек мода, в файл сама не попадает: игра пишет настройки только в `Dialog_ModSettings.PreClose` и в `Dialog_Options` — после смены поля зовите `ASMMod.Settings.Write()` (`Dialog_ConfirmGlobalChange`). Окно, открытое из окна мода и не закрытое с ним само, закрывайте в `PreClose` владельца — стек меняется под циклом, идите сверху по индексатору (`Dialog_KindSlaughterSettings`).
- Перечисление — в `Common/` своей области (`KindPrioritySettings/Common/`, `SpecialSettings/Common/`, `Shared/PreferenceSettings/Common/`, `PregnantSlaughter/Common/`, `Presets/Common/`), в своём файле, одним типом; класс-помощник остаётся при своём модуле, в файле своего имени (`Rules/Hediff/HediffKindExtensions.cs`, `Conditions/Hediff/HediffConditionKinds.cs`); вложенное в класс перечисление остаётся в классе.
- Текстуры мода лежат под путями `UI/Icons/ASM_<имя>_932daf` (`ASM_ModIcon_932daf`, `ASM_Settings_932daf`, `ASM_Shield_932daf`, `ASM_Warning_932daf`; исходник SVG рядом, PNG — его снимок): `ContentFinder` ищет текстуру по пути во всех загруженных модах, с конца списка к началу, и возвращает первую найденную — путь, совпавший с чужим модом, отдаст обоим модам одну картинку. Новую текстуру называть по этой схеме.
- Окно, показывающее настройки карты (менеджер забоя, настройки вида, окна пресетов, таблица выбора черт интеграции), — наследник `MapWindow` (`Ui/`): оно закрывается само при смене карты. Окно не на нём ловит `mapwindow-check`.

## Тестирование

Компиляция — против `Krafs.Rimworld.Ref`. На машине с игрой сборки из `1.7/Assemblies` проверяются вживую
(игра 1.7, Harmony и Animal Traits System включены): мод копируется в папку мода скриптом, а не `CopyToGame.bat`,
лог — `<папка данных игры>\Logs\Player.log`. Сборки 1.6 в игре не проверяются: установленная версия уже 1.7.
