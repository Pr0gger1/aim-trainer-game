# AGENTS.md

Unity 6000.6.0f1, URP, Input System, UI Toolkit, TextMesh Pro.
Спецификация — `Aim_Trainer_тз.docx`.
Нет CI: всё проверяется локально через редактор или batchmode.

## Главное ограничение: Unity должна быть закрыта

Batchmode отказывается работать, пока проект открыт в редакторе:

```
Aborting batchmode due to fatal error:
It looks like another Unity instance is running with this project open.
```

Признак открытого проекта — `Temp/UnityLockfile`.

**Сообщение об отказе уходит в stdout, а не в лог-файл.** Никогда не перенаправляй
stdout в `/dev/null`, если проверяешь сборку, иначе получишь «exit 1 без единой ошибки».

Перед любой batchmode-командой закрывай редактор и предупреждай об этом пользователя.

## Проверка и тесты

```bash
UNITY=/home/progger/Unity/Hub/Editor/6000.6.0f1/Editor/Unity
PROJ="/home/progger/Projects/unity/Aim Trainer Project/Aim Trainer"

# компиляция
"$UNITY" -projectPath "$PROJ" -batchmode -nographics -quit -logFile /tmp/unity.log

# тесты: EditMode или PlayMode, итог парсится из XML
"$UNITY" -projectPath "$PROJ" -batchmode -nographics \
  -runTests -testPlatform EditMode -testResults /tmp/editmode.xml -logFile /tmp/tests.log
```

`-runTests` сам завершает Unity, `-quit` с ним несовместим.

В наборе **75 EditMode-тестов** в десяти файлах и **40 PlayMode-тестов**
в пяти файлах. Число считается по атрибутам `[Test]` и `[UnityTest]`,
параметризованных случаев нет. Прогон надо подтверждать локально: перед
коммитом прогони оба набора и смотри XML, а не только код возврата.

Тесты не трогают настоящее сохранение игрока: `ProgressSandbox` подменяет путь
через `ProgressStore.PathOverride` и удаляет временный файл после прогона.

## Кэш компилятора врёт после переименований

`error CS2001: Source file .../WeaponViewmodel.cs could not be found`, хотя
файл на диске называется иначе и существует. В `Library/Bee/*.rsp` осталась старая
документная строка. Лечится удалением кэша при закрытом редакторе:

```bash
rm -rf Library/Bee Library/ScriptAssemblies
```

Никогда не правь `.meta` вручную при открытом редакторе — он перезапишет файл.

## Границы сборок (asmdef)

| Путь | Сборка | Ссылается на |
|---|---|---|
| `Assets/Scripts/Foundation` | `AimTrainer.Foundation` | Input System, Localization, ResourceManager, TMP |
| `Assets/Scripts/Data` | `AimTrainer.Data` | `Foundation` |
| `Assets/Scripts/Progress` | `AimTrainer.Progress` | `Data` |
| `Assets/Scripts/Gameplay` | `AimTrainer.Gameplay` | `Foundation`, `Data`, `Progress`, TMP |
| `Assets/Scripts/Core` | `AimTrainer.Core` | `Foundation`, `Data`, `Progress`, `Gameplay` |
| `Assets/Scripts/UI` | `AimTrainer.UI` | все пять нижних сборок |
| `Assets/Editor/AimTrainer` | `AimTrainer.Editor` | все runtime-слои, кроме UI, плюс `Unity.Localization.Editor` |
| `Assets/Tests/EditMode` | `AimTrainer.EditModeTests` | runtime-слои, `AimTrainer.Tests.Shared`, TestRunner |
| `Assets/Tests/PlayMode` | `AimTrainer.PlayModeTests` | runtime-слои, `AimTrainer.Tests.Shared`, TestRunner, TMP |
| `Assets/Tests/Shared` | `AimTrainer.Tests.Shared` | `AimTrainer.Progress` |

**Тесты намеренно не ссылаются на `AimTrainer.Editor`:** проверяется игровая
логика, а не пункты меню. Нужные константы путей дублируются в тестах строковым
литералом, и тест проверяет, что литерал совпадает с продакшн-кодом.
`AimTrainer.Editor` существует только в редакторе и не попадает в билд.

`using System;` рядом с `Object.DestroyImmediate` даёт CS0104 — нужен алиас
`using Object = UnityEngine.Object;`.

## Что генерируется кодом, а что руками

Генерируется (`Tools → Aim Trainer → …`):

- `Assets/Resources/Config/**` — описания уровней, оружия, улучшений, бонусов и сводная база (`Generate Content`)
- привязка сторонних ассетов (`Connect Imported Assets`)

Спрайты, звук, префаб мишени и сцены **не генерируются**:
`Assets/Resources/Sprites`, `Assets/Resources/Audio`,
`Assets/Resources/Prefabs/Target.prefab`, `Assets/Resources/Prefabs/M107_Scoped.prefab`
и `Assets/Scenes/*.unity` — готовые
файлы в репозитории. Рисование спрайтов, сборка префаба и композиторы сцен
убраны: картинка и состав объектов менялись от любой правки алгоритма и
требовали перегенерации.

**Все сцены собираются руками и намеренно.** `NewScene()` стирал ручное —
модель игрока, привязку аниматора, раскладку экранов. Не возвращай генерацию
сцен и не запускай ничего, что их перезапишет.

Порядок в `Rebuild Content` важен: `Generate Content` → `Connect Imported Assets`
→ `Register Scenes In Build`. Подключение ассетов идёт **после** генерации,
иначе пересозданные описания оружия теряют ссылки на модели и вспышки.

`Connect Imported Assets` обязан помечать оружейные ассеты через
`EditorUtility.SetDirty`, иначе ссылки на префабы не сохраняются.

У каждого оружия свой наследник `WeaponEntity` в `Assets/Scripts/Data/Weapons`
(`Pistol`, `Rifle`, `Shotgun`, `SniperRifle`); исходный баланс — в конструкторе.
Новый вид оружия добавляется в массив `WeaponFactory.WeaponTypes`. Порядок
массива — порядок в базе, а первое оружие в базе стартовое и открыто всегда. Ограничения:

- **Класс — в сборке `AimTrainer.Data`, каждый в своём файле с тем же именем.**
  Ассеты грузятся в игре из `Resources`; класс из `Assets/Editor` в билд не
  попадёт, а без совпадения имени файла Unity не найдёт скрипт — ассет останется
  без класса.
- **В конструкторе нельзя трогать Unity API** (`name`, `Theme.Hex`): он может
  выполняться в потоке загрузки. Имя ассета ставит фабрика, цвет — литерал `Color32`.
- Тест `Weapons_KeepTheirOwnClass` ловит ассет, откатившийся к `WeaponEntity`.

## `Connect Imported Assets` и паки

Сканирует **весь** `Assets` и отсекает `AssetCatalog.ExcludedFolders`. Там
зашит устаревший путь `Assets/Gang members - characters pack` — паки уже
в `Assets/ThirdParty/`. При переносе пака правь список.

Модели оружия подбираются по подстрокам в именах файлов. Ключ в
`AssetCatalog.WeaponModelKeys` — id оружия, значение — варианты по порядку:
`pistol` (`m1911`, `1911`, `pistol`, `uzi`, `glock`), `rifle` (`ak74`, `ak-74`,
`m4_8`, `m4a1`, `m4`, `m249`, `rifle`), `shotgun` (`bennelli`, `m4_`, `shotgun`,
`12ga`), `sniper` (`m107_scoped`, `m107`, `m2_50cal`, `sniper`, `awm`). Берётся
первый найденный вариант. Новый пак без совпадения имён подключится молча,
без модели. Инструкция для пользователя — `Assets/ThirdParty/README.md`.

Снайперской винтовке назначается не `M107` из пака, а его вариант
`Assets/Resources/Prefabs/M107_Scoped.prefab` с вложенным прицелом
`TAN_LR_Scope_01` (кольца стоят на планке: y = 0.0995, z = 0.03 в системе M107).
Префабы пака бинарные (Unity 2018) и при переимпорте пака перезаписываются,
поэтому прицел живёт в варианте, а не в самом `M107.prefab`. Ключ
`m107_scoped` стоит в `WeaponModelKeys` первым: подстрока `m107` совпадает
с обоими префабами.

Звуки генерируются `Tools/generate_sfx.py`. Спрайты (`TargetDisc`, `Spark`,
`White`, `Star`) лежат в `Assets/Resources/Sprites` готовыми файлами — правятся
в графическом редакторе, а не кодом.

Знака «★» в шрифте интерфейса нет, поэтому звезда оценки — спрайт `Star`,
а не символ текста: TMP показывал на его месте пустой квадрат.

**Звуки выстрелов скрипт не генерирует:** `shot_pistol`/`shot_rifle`/
`shot_shotgun`/`shot_sniper` приходят извне и лежат в `Assets/Resources/Audio/Sfx`,
а `AudioManager` берёт их из `GameAssets.shotSounds`, куда их раскладывает
`Connect Imported Assets`. Запуск скрипта их не трогает — иначе он затирал бы
присланные файлы.

## Локализация

Пакет `com.unity.localization`. Русский текст лежит в строковой таблице
`Assets/Localization/Tables/Game_ru.asset`, ключи объявлены вложенными классами
в `Assets/Scripts/Foundation/Localization.cs` (`Localization.Common`,
`Localization.MainMenu`, `Localization.Weapon` и т. д.). В коде строк нет:
`Localization.T(ключ)` и `Localization.F(ключ, аргументы)`, `Localization.AllKeys`
собирает ключи рефлексией.

```bash
# добавить в таблицу только отсутствующие ключи, не затирая переводы
"$UNITY" -projectPath "$PROJ" -batchmode -nographics -quit \
  -executeMethod Editor.AimTrainer.LocalizationSetup.SeedNewTranslations
```

`Create Localization Structure` — разовая команда: создаёт локаль `ru`, настройки
и пустую таблицу. Для готового проекта она не нужна.

Правила, которые стоили отладки:

- **`LocalizationSettings.HasSettings` проверяет `EditorBuildSettings`, а не
  `LocalizationSettings.Instance`.** Пока ассет не назначен активным, все строки
  возвращают ключ, и это выглядит как «таблица пустая».
- **Вне Play Mode пакет выбирает локаль из `EditorPrefs`, а не из настроек
  проекта.** EditMode-тесты поэтому не видят строки — проверять надо саму
  таблицу через `AssetDatabase.LoadAssetAtPath<StringTable>`, а разрешение
  проверять PlayMode-тестом.
- **Таблицы лежат в Addressables и грузятся только асинхронно.** На WebGL
  `WaitForCompletion` бросает исключение, и `Start` экрана обрывается до
  заполнения подписей — интерфейс остаётся без текста. Поэтому `Localization`
  один раз читает таблицу в словарь, а экраны ждут `WaitForReady()`; до
  готовности `T`/`F` возвращают ключ, а не пустую строку.
- **Локаль выбирается последним.** `SelectLocale` до создания таблиц молча
  отбрасывается: список доступных локалей ещё пуст.
- **Ассет локали обязан лежать на диске до `AddLocale`**, иначе
  `AssetNotPersistentException`.
- Перегенерация таблицы затирает правки переводчика — их надо вносить в инспекторе.

Тесты не видят `UnityEditor.Localization`: это редакторная сборка пакета.

## UI Toolkit

Экранный интерфейс полностью на UI Toolkit. В каждой сцене один объект `UI`
с `UIDocument` и контроллерами; разметка — `Assets/UI/Screens/<Screen>/<Screen>Screen.uxml`
(например, `Assets/UI/Screens/MainMenu/MainMenuScreen.uxml`), общие части —
`Assets/UI/Components/*.uxml`. Общие стили лежат в `Assets/UI/Theme.uss`.

- **Стили разделены по экранам.** `Theme.uss` содержит только палитру, шрифт,
  каркас экрана и повторяющиеся элементы (кнопки, подписи, сводку). Всё, что
  относится к одному экрану, лежит в его папке
  `Assets/UI/Screens/<Screen>/<Screen>Screen.uss` и подключается в UXML после
  `Theme.uss`; правила компонентов (`level-row`, `weapon-card`, `setting-row`,
  `pause`) — в стилях экрана, который их использует. Не складывать экранные
  правила обратно в `Theme.uss`.

- **`PanelSettings` назначается после включения объекта.** У неактивного
  `UIDocument` свойство не сохраняется в сцене. Документ без панели строит
  дерево, но не раскладывает его: `layout.width` возвращает NaN, а
  `resolvedStyle` — пустые значения. В рантайме порядок обратный: настройки
  назначаются неактивному объекту и только потом объект включается, иначе
  `OnEnable` построит дерево с пустой панелью.
- **Служебный слой** (затемнение, FPS) собирается в рантайме из
  `Assets/Resources/UI/Overlay.uxml` и `PanelOverlay.asset`; у панели
  `sortingOrder` 100, поэтому она поверх экранов.
- **`ListView` переиспользует строки.** Подписки на кнопки — в `makeItem`,
  данные — в `bindItem`. Подписка в `bindItem` копится при каждом
  переиспользовании, и одно нажатие покупает несколько уровней.
- **Имя `<ui:Instance name="...">` достаётся обёртке `TemplateContainer`, а не
  корню шаблона.** Стили и `display` корня (например `.pause`) на обёртку не
  действуют: панель паузы включалась, но оставалась внутри скрытого корня.
  Элементы шаблона ищите по классу (`Q(className: "pause")`), а не по имени
  экземпляра.
- **`display: none` в USS перебивается inline-стилем** `style.display`.
  Элементы, которые контроллер трогает из кода, прячутся через код.
- **`<ui:Instance>` создаёт промежуточный `TemplateContainer`.** Если содержимое
  шаблона позиционировано абсолютно, контейнер схлопывается в нулевую высоту,
  и `top: 50%` внутри считается от нуля. Полноэкранный слой задаётся классом
  на самом `Instance` и растягивается, а содержимое центрируется flex-ом,
  не процентным `top`.
- **`<Style src="...">` в UXML считается от файла разметки**, а не от корня
  проекта.
- **`Cursor` неоднозначен** при `using UnityEngine.UIElements`: нужен
  `UnityEngine.Cursor` или алиас.
- **В batchmode курсор нельзя захватить** (`lockState` остаётся `None`).
  Оружие поэтому проверяет ещё и `Cursor.visible`, иначе выстрел уходит в точку
  (0,0). Тесты ждут по игровому времени, а не по числу кадров: в batchmode
  кадров в секунду намного больше.

Все семь сцен уже переведены на UI Toolkit. Инструмента миграции в проекте
больше нет: старые uGUI-контроллеры удалены, сцены правятся руками. Не
возвращай `Canvas`, `RectTransform` и `UnityEngine.UI` в экранный интерфейс.

## Соглашения

- Коммиты — Conventional Commits, тема и тело по-русски, тело объясняет **почему**
- Комментарии и XML-doc по-русски; комментарий объясняет причину, а не действие
- Интерфейс — UI Toolkit. Разметка лежит в `Assets/UI/Screens/<Screen>/`
  (например, `MainMenu/MainMenuScreen.uxml`), общие части — в
  `Assets/UI/Components`, общие стили — в `Assets/UI/Theme.uss`, стили экрана —
  рядом с его UXML, логика — в контроллерах на `ToolkitScreen`. `Canvas`,
  `RectTransform` и `UnityEngine.UI` в экранном интерфейсе не используются;
  мировые подписи остаются на TextMeshPro
- Значения аниматора — производные от данных, а не случайные: `WeaponViewModel`
  срезает коллайдеры с модели в руках, иначе она перехватывает луч

## Git

`git commit` берёт **весь индекс**, а не только добавленные файлы. Любая
заранее staged- правка (например, `git rm`) попадёт в любой коммит. Перед каждым
коммитом проверяй `git diff --cached --name-only`.

## Анимация игрока: подводные камни, уже оплаченные

- Поле `Animator` в инспекторе легко заполнить **ассетом префаба** вместо инстанса
  в сцене. У ассета нет ни родителя, ни сцены, объект не активен, анимация не
  идёт, и Unity пишет `Animator is not playing an AnimatorController`. Поэтому
  `FirstPersonController.ResolveAnimator` ищет аниматор среди объектов игрока
- В префабе игрока не должно быть лишнего Animator на `PlayerCamera`: он конкурирует
  с `HandleLook()` за `playerCamera.localRotation` и первым попадает в поиск
- `Culling Mode` должен быть `Always Animate`: камера первого лица внутри модели,
  и при `Cull Update Transforms` кости не двигаются
- Для анимаций Mixamo и модели из другного пака нужен общий мост — Avatar.
  Проверяй не `animationType`, а содержимое `humanDescription`: у модели
  персонажа может быть ноль записей `boneName`, и ретаргетинг не заработает

## Журнал редактора

`Logs/Editor.log` (проектный, а не пользовательский) быстро растёт до сотен
мегабайт. Сообщения консоли **не очищаются между запусками Play** — ошибка может
быть из прошлой сессии. Сверяй позицию строки с последним `Entering Playmode`,
а не смотри на дату файла.