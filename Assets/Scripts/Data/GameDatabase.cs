using System;
using System.Collections.Generic;
using UnityEngine;

namespace AimTrainer.Data {
    /// <summary>
    ///     Корневой конфигурационный объект игры: ссылки на все данные.
    ///     Позволяет расширять игру, добавляя ассеты и не трогая код.
    ///
    ///     Только данные: запросы к сохранению игрока (звёзды, сумма очков,
    ///     открытые уровни) живут в <c>ProgressQuery</c>. Иначе слой данных
    ///     ссылался бы на слой прогресса, а тот — обратно.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject {
        [Header("Контент")] public WeaponEntity[] weapons = Array.Empty<WeaponEntity>();

        public LevelEntity[] levels = Array.Empty<LevelEntity>();
        public UpgradeEntity[] upgrades = Array.Empty<UpgradeEntity>();
        public BonusEntity[] bonuses = Array.Empty<BonusEntity>();

        [Header("Правила прогрессии")] [Tooltip("Сколько звёзд получает игрок за каждый пройденный уровень.")] [Range(1, 3)]
        public int starsPerLevel = 3;

        [Tooltip("Награда за уровень в кредитах за каждую звезду.")] [Min(1)]
        public int creditsPerStar = 60;

        [Tooltip("Награда за достижение нового рекорда уровня.")] [Min(0)]
        public int creditsForRecord = 40;

        private readonly Dictionary<int, LevelEntity> _levelIndex = new Dictionary<int, LevelEntity>();
        private readonly Dictionary<string, WeaponEntity> _weaponIndex = new Dictionary<string, WeaponEntity>();
        private LevelEntity[] _sortedLevels;

        /// <summary>
        ///     Уровни, отсортированные по номеру.
        ///
        ///     Кэш сбрасывается в OnValidate, а не при изменении длины массива:
        ///     раньше правка номеров двух уровней оставляла старый порядок,
        ///     потому что длина оставалась прежней, и карта показывала уровни
        ///     не по порядку до перезагрузки домена.
        /// </summary>
        public LevelEntity[] SortedLevels {
            get {
                if (_sortedLevels == null)
                    RebuildIndex();

                return _sortedLevels;
            }
        }

        public int LevelCount => levels?.Length ?? 0;

        public int TotalStars => LevelCount * starsPerLevel;

        private void OnValidate() {
            if (levels != null) {
                for (int i = 0; i < levels.Length; i++)
                    levels[i]?.SanitizeThresholds();
            }

            _sortedLevels = null;
        }

        /// <summary>
        ///     Строит отсортированный список и индексы поиска. Поиск по номеру
        ///     и по идентификатору идёт из навигации и интерфейса, поэтому
        ///     линейный перебор на каждом переходе здесь не нужен.
        /// </summary>
        private void RebuildIndex() {
            LevelEntity[] source = levels ?? Array.Empty<LevelEntity>();
            _sortedLevels = (LevelEntity[])source.Clone();
            Array.Sort(_sortedLevels, (a, b) => {
                if (a == null) return b == null ? 0 : 1;
                if (b == null) return -1;
                return a.number.CompareTo(b.number);
            });

            _levelIndex.Clear();

            foreach (LevelEntity level in _sortedLevels) {
                if (level != null)
                    _levelIndex[level.number] = level;
            }

            _weaponIndex.Clear();

            if (weapons == null)
                return;

            foreach (WeaponEntity weapon in weapons) {
                if (weapon != null && !string.IsNullOrEmpty(weapon.id))
                    _weaponIndex[weapon.id] = weapon;
            }
        }

        public LevelEntity FindLevel(int number) {
            if (_sortedLevels == null)
                RebuildIndex();

            return _levelIndex.TryGetValue(number, out LevelEntity level) ? level : null;
        }

        public WeaponEntity FindWeapon(string id) {
            if (_sortedLevels == null)
                RebuildIndex();

            if (string.IsNullOrEmpty(id))
                return null;

            return _weaponIndex.TryGetValue(id, out WeaponEntity weapon) ? weapon : null;
        }

        /// <summary>Все бонусы, доступные игроку.</summary>
        public BonusEntity[] AllBonuses() {
            if (bonuses == null)
                return Array.Empty<BonusEntity>();

            List<BonusEntity> result = new List<BonusEntity>(bonuses.Length);

            foreach (BonusEntity bonus in bonuses) {
                if (bonus != null)
                    result.Add(bonus);
            }

            return result.ToArray();
        }
    }
}
