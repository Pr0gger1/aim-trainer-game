# AGENTS.md

Unity 6000.6.0f1, URP, Input System, TextMesh Pro. Спецификация — `Aim_Trainer_тз.docx`.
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
PROJ="/home/progger/Projects/unity/Aim Trainer"

# компиляция
"$UNITY" -projectPath "$PROJ" -batchmode -nographics -quit -logFile /tmp/unity.log

# тесты:EditMode или PlayMode, итог парсится из XML
"$UNITY" -projectPath "$PROJ" -batchmode -nographics \
  -runTests -testPlatform EditMode -testResults /tmp/editmode.xml -logFile /tmp/tests.log
```

`-runTests` сам завершает Unity,`-quit` с ним несовместим.

Подтверждённая база: **25 EditMode + 18 PlayMode зелёные**. После миграции мишени
на префаб добавлено 5 тестов, так что ожидается 29 + 20. Коммиты после этого
порога **не компилировались** — проверь первым делом.

## Кэш компилятора врёт после переименований

`error CS2001: Source file .../WeaponViewmodel.cs could not be found`, хотя
файл на диске называется иначе и существует. В `Library/Bee/*.rsp` осталась старая
документная строка. Лечится удалением кэша при закрытом редакторе:

```bash
rm -rf Library/Bee Library/ScriptAssemblies
```

Никогда не правь `.meta` вручную при открытом редакторе — он перезапишет файл.

## Границы сборок (asmdef)

| Путь | Сборка |
|---|---|
| `Assets/Scripts/**` | `AimTrainer` (asmdef) |
| `Assets/Editor/**` | `Assembly-CSharp-Editor` (asmdef нет) |
| `Assets/Tests/EditMode`, `Assets/Tests/PlayMode` | свои asmdef, ссылаются **только** на `AimTrainer` |

**Тесты не могут ссылаться на редакторный код.** `using Editor.AimTrainer;`
в тесте не компилируется — Unity не даёт asmdef ссылаться на заранее
определённые сборки. Нужные константы дублируются в тесте строковым литералом,
и тест проверяет, что значение совпадает с продакшн-кодом.

`using System;` рядом с `Object.DestroyImmediate` даёт CS0104 — нужен алиас
`using Object = UnityEngine.Object;`.

## Что генерируется кодом, а что руками

Генерируется (`Tools → Aim Trainer → …`):

- `Assets/Resources/Config/**` — описания уровней, оружия, улучшений, бонусов и сводная база (`Generate Content`)
- сцены меню и результатов (`Rebuild Menu Scenes`, `Rebuild Results Scene`)
- привязка сторонних ассетов (`Connect Imported Assets`)

Спрайты, звук и префаб мишени **не генерируются**: `Assets/Resources/Sprites`,
`Assets/Resources/Audio` и `Assets/Resources/Prefabs/Target.prefab` — готовые
файлы в репозитории. Рисование спрайтов и сборка префаба кодом убраны: картинка
и состав объектов менялись от любой правки алгоритма и требовали перегенерации.

**`Assets/Scenes/Game.unity` собирается руками и намеренно.** Её композитор
(`GameSceneComposer`) удалён: сцена не зависит от описаний уровней, а `NewScene()`
стирал всё ручное — модель игрока и привязку аниматора. Не возвращай генерацию
и не запускай ничего, что её перезапишет.

Порядок в `Rebuild Everything` важен: `Generate Content` → `Connect Imported Assets`
→ сцены меню → результаты → `Register Scenes In Build`. Подключение ассетов
идёт **после** генерации, иначе пересозданные описания оружия теряют ссылки
на модели и вспышки.

## Ссылки в сценах ставятся по имени поля

Композиторы вызывают `SceneComposer.SetObjectReference(s)` со строковым именем
поля. Переименование `[SerializeField]` ломает сборку сцены:

```
[SceneComposer] Поле 'viewmodel' не найдено в LevelManager.
```

`[FormerlySerializedAs]` здесь не помогает — поиск идёт рефлексией по имени.

`Connect Imported Assets` обязан помечать оружейные ассеты через
`EditorUtility.SetDirty`, иначе ссылки на префабы не сохраняются.

## `Connect Imported Assets` и паки

Сканирует **весь** `Assets` и отсекает `AssetCatalog.ExcludedFolders`. Там
зашит устаревший путь `Assets/Gang members - characters pack` — паки уже
в `Assets/ThirdParty/`. При переносе пака правь список.

Модели оружия подбираются по подстрокам в именах файлов (`AssetCatalog.WeaponModelKeys`,
ключ — id оружия: `pistol`, `rifle`, `shotgun`, `sniper`). Новый пак без
совпадения имён подключится молча, без модели. Инструкция для пользователя —
`Assets/ThirdParty/README.md`.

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
`Assets/Localization/Tables/Game_ru.asset`, ключи объявлены в `Assets/Scripts/Core/Loc.cs`.
В коде строк нет: `Loc.T(ключ)` и `Loc.F(ключ, аргументы)`.

```bash
# пересоздать таблицу из списка ключей
"$UNITY" -projectPath "$PROJ" -batchmode -nographics -quit \
  -executeMethod AimTrainer.EditorTools.LocalizationSetup.BuildTable
```

Правила, которые стоили отладки:

- **`LocalizationSettings.HasSettings` проверяет `EditorBuildSettings`, а не
  `LocalizationSettings.Instance`.** Пока ассет не назначен активным, все строки
  возвращают ключ, и это выглядит как «таблица пустая».
- **Вне Play Mode пакет выбирает локаль из `EditorPrefs`, а не из настроек
  проекта.** EditMode-тесты поэтому не видят строки — проверять надо саму
  таблицу через `AssetDatabase.LoadAssetAtPath<StringTable>`, а разрешение
  проверять PlayMode-тестом.
- **Таблицы лежат в Addressables и грузятся лениво.** Синхронный
  `GetLocalizedString` до загрузки отдаёт пустую строку, поэтому `Loc` берёт
  асинхронный вариант и ждёт его.
- **Локаль выбирается последним.** `SelectLocale` до создания таблиц молча
  отбрасывается: список доступных локалей ещё пуст.
- **Ассет локали обязан лежать на диске до `AddLocale`**, иначе
  `AssetNotPersistentException`.
- Перегенерация таблицы затирает правки переводчика — их надо вносить в инспекторе.

Тесты не видят `UnityEditor.Localization`: это редакторная сборка пакета.

## Соглашения

- Коммиты — Conventional Commits, тема и тело по-русски, тело объясняет **почему**
- Комментарии и XML-doc по-русски; комментарий объясняет причину, а не действие
- Интерфейс строится только через `UiNode<TSelf>` / `UiKit` / `UiGrid`.
  Ручные `anchorMin`, `pivot`, `anchoredPosition` в прикладном коде — признак ошибки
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