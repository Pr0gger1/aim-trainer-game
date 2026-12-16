# ThirdParty

Сюда кладутся бесплатные ассеты из Asset Store. Папка — рекомендация, а не
жёсткое требование: `Connect Imported Assets` сканирует **весь** `Assets`
и отсекает только служебные папки из `AssetCatalog.ExcludedFolders`.

## Как подключить

1. В Unity: **Window → Package Manager → Asset Store**.
2. Добавьте нужные пакеты. Unity распакует их в `Assets/`; для порядка
   перенесите содержимое в `Assets/ThirdParty/<Название пака>/`.
3. **Tools → Aim Trainer → Connect Imported Assets**.
4. Проверьте `Assets/Resources/Config/GameAssets.asset` и описания оружия
   в `Assets/Resources/Config/Weapons`.

Инструмент ищет файлы по именам по всему проекту и раскладывает ссылки
по категориям:

| Категория | Ищет по словам | Куда попадёт |
|---|---|---|
| Выстрелы | shot, gun, fire, shoot, pistol, rifle, shotgun, snipe | `GameAssets.shotSounds` |
| Попадания | impact, hit, hit1, smash, metal, explosion, flesh, punch | `GameAssets.impactSounds` |
| Интерфейс | click, hover, ui, interface, confirm, select, back, switch, error | `GameAssets.uiSounds` |
| Финал | success, complete, win, fanfare, reward, star, coin, achievement | `GameAssets.completeSounds` |
| Частицы | particle, spark, smoke, star_, circle, flare, fire, magic, light | `GameAssets.particleTextures` |
| Прицелы | crosshair, crosshairs | `GameAssets.crosshairSprites` |
| Спрайт мишени | target, bullseye, circle, disc, aim | `GameAssets.targetSprite` |
| Музыка | music, theme, song; клип длиннее 20 с | `GameAssets.gameMusic` |

Текстуры пола и стен собираются в PBR-материалы, если у карт совпадает префикс
имени: `*_albedo` / `*_diff`, `*_normal`, `*_rough`, `*_metal` и т. п.
Материалы кладутся в `Assets/Materials/Imported`. Без карт остаются материалы,
уже назначенные в сценах.

## Модели оружия

Модель ищется по подстрокам в имени префаба. Ключ — `id` оружия, значения
перебираются по порядку, берётся первый найденный:

| Оружие | Ключи |
|---|---|
| `pistol` | `m1911`, `1911`, `pistol`, `uzi`, `glock` |
| `rifle` | `ak74`, `ak-74`, `m4_8`, `m4a1`, `m4`, `m249`, `rifle` |
| `shotgun` | `bennelli`, `m4_`, `shotgun`, `12ga` |
| `sniper` | `m107_scoped`, `m107`, `m2_50cal`, `sniper`, `awm` |

Снайперской винтовке назначается вариант `Assets/Resources/Prefabs/M107_Scoped.prefab`,
а не исходный `M107` из пака: прицел добавлен в вариант, потому что бинарные
префабы пака перезаписываются при переимпорте. Ключ `m107_scoped` стоит первым,
иначе подстрока `m107` нашла бы обычный префаб.

## Что важно знать

- **Поиск идёт по всему `Assets`.** Служебные папки проекта перечислены
  в `AssetCatalog.ExcludedFolders`. Если пак перенесли в другую папку, а он
  не находится, проверьте этот список. Там остался устаревший путь
  `Assets/Gang members - characters pack` — паки уже лежат в `Assets/ThirdParty`.
- **`ExternalRoot` — не корень поиска.** Константа `Assets/ThirdParty` нужна
  только для создания папки. Менять её, чтобы «указать путь к паку», бесполезно.
- **Нет совпадения — нет модели.** Новый пак с другими именами файлов
  подключится молча: звуки и текстуры найдутся, а модель оружия останется
  пустой. Добавьте ключи в `AssetCatalog.WeaponModelKeys`.
- **Повторный запуск безопасен.** Назначения пересобираются заново,
  а `EditorUtility.SetDirty` сохраняет ссылки на префабы в ассетах оружия.
- **Чего не нашлось — остаётся на встроенных ассетах проекта.** Игра всегда
  собирается и запускается.
