# ThirdParty

Сюда кладутся бесплатные ассеты из Asset Store.

## Как подключить

1. В Unity: **Window → Package Manager → Asset Store**.
2. Добавьте нужные пакеты (Unity скачает их в `Assets/` — при необходимости
   перетащите содержимое в `Assets/ThirdParty/`, чтобы каталог был понятен).
3. **Tools → Aim Trainer → Connect Imported Assets**.

Инструмент найдёт файлы по именам и разложит их по категориям:

| Категория      | Ищет по словам                                   | Куда попадёт      |
|----------------|--------------------------------------------------|-------------------|
| Выстрелы       | shot, gun, fire, pistol, rifle, shotgun, snipe  | звук выстрела     |
| Попадания      | impact, hit, smash, metal, punch                | попадание/промах  |
| Интерфейс      | click, hover, ui, confirm, select, error        | клики меню        |
| Финал          | success, complete, win, fanfare, star, coin     | итог уровня       |
| Частицы        | particle, spark, smoke, circle, flare, light    | вспышка попадания |
| Прицел         | crosshair                                       | прицел на экране  |
| Текстуры пола/стен | файлы с `_albedo`/`_diff`, `_normal`, `_rough` | материалы арены |

Что не найдено — остаётся на встроенных ассетах проекта, игра всегда работоспособна.
Путь можно поменять в `AssetCatalog.ExternalRoot`.
