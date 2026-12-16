# Диаграммы архитектуры Aim Trainer

Исходники PlantUML. Собираются в SVG одним запуском, артефакты в `.gitignore`.

## Отрисовка

```bash
# один раз: скачать plantuml.jar (нужны java и graphviz)
curl -sL -o /tmp/plantuml.jar \
  https://github.com/plantuml/plantuml/releases/download/v1.2024.7/plantuml-1.2024.7.jar

# все диаграммы в SVG рядом с исходниками
java -jar /tmp/plantuml.jar -tsvg Docs/architecture/*.puml

# только проверить синтаксис, ничего не рисуя
java -jar /tmp/plantuml.jar -checkonly Docs/architecture/*.puml
```

Так же работает любой PlantUML-сервер, VS Code extension или IntelliJ-плагин —
достаточно открыть `.puml` файл.

## Состав

| Файл | Что показывает |
|---|---|
| `01-layers.puml` | Слои проекта и правило зависимостей |
| `02-data.puml` | ScriptableObject-описания, Serializable, енамы, пути на диске |
| `03-services.puml` | Статические сервисы: прогресс, улучшения, оценки |
| `04-core.puml` | `GameManager` и `LevelManager` |
| `05-gameplay.puml` | Оружие, мишени, очки, бонусы, эффекты, игрок |
| `06-ui.puml` | UI Toolkit: `UiManager`, `ToolkitScreen`, UXML/USS и служебный оверлей |
| `07-controllers.puml` | Контроллеры всех экранов на `ToolkitScreen` |
| `08-scene-objects.puml` | Что лежит на объектах сцен и в префабе мишени |
| `09-seq-boot.puml` | Последовательность старта игры |
| `10-seq-shot.puml` | Последовательность одного выстрела |
| `11-seq-target.puml` | Последовательность жизненного цикла мишени |
| `12-seq-finish.puml` | Последовательность финиша уровня и смены сцены |
| `13-editor.puml` | Редакторный слой: генерация контента и настройка сборки |

## Что важно помнить при правке

- **`WeaponController` не знает про `ScoreManager`.** Все подписки собирает
  `LevelManager.ConfigureWeapon` и разбирает в `OnDisable → Unsubscribe`.
  Появление прямой ссылки ломает тест `GameScene_TargetIsResolvedOnlyOnce`.
- **`TargetVisual` уничтожает объект мишени**, а не `TargetManager`.
  Менеджер только ведёт состояние и списки.
- **`Clear()` не стреляет событиями завершения**, иначе прерванный уровень
  засчитался бы как пройденный.
- **Прогресс пишется не сразу.** `ProgressManager` помечает данные грязными
  (`_dirty`), а файл сохраняется на смене сцены, выходе, потере фокуса и явном
  `Save()`. В диаграммах не должно быть `Save()` сразу после `RecordResult`.
- **Сцены лежат готовыми ассетами.** Композиторов сцен нет: все
  `Assets/Scenes/*.unity` правятся руками. `NewScene()` стирал модель игрока,
  привязку аниматора и раскладку экранов.