using System;
using System.Collections.Generic;
using AimTrainer.Progress;
using UnityEngine;

namespace AimTrainer.Data {
    /// <summary>
    ///     Корневой конфигурационный объект игры: ссылки на все данные.
    ///     Позволяет расширять игру, добавляя ассеты и не трогая код.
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

        private LevelEntity[] _sortedLevels;

        /// <summary>Уровни, отсортированные по номеру. Кэшируется.</summary>
        public LevelEntity[] SortedLevels {
            get {
                if (_sortedLevels == null || _sortedLevels.Length != levels.Length) {
                    _sortedLevels = (LevelEntity[])levels.Clone();
                    Array.Sort(_sortedLevels, (a, b) => a.number.CompareTo(b.number));
                }
                
                return _sortedLevels;
            }
        }

        public int LevelCount => levels?.Length ?? 0;

        public int TotalStars => LevelCount * starsPerLevel;

        public int EarnedStars {
            get {
                int total = 0;
                for (int i = 0; i < LevelCount; i++)
                    total += ProgressManager.StarsFor(SortedLevels[i].number);
                
                return total;
            }
        }

        public int TotalScore {
            get {
                int total = 0;
                for (int i = 0; i < LevelCount; i++)
                    total += ProgressManager.BestScoreFor(SortedLevels[i].number);
                return total;
            }
        }

        private void OnValidate() {
            if (levels == null) return;

            for (int i = 0; i < levels.Length; i++)
                levels[i]?.SanitizeThresholds();

            _sortedLevels = null;
        }

        public LevelEntity FindLevel(int number) {
            LevelEntity[] all = SortedLevels;
            for (int i = 0; i < all.Length; i++) {
                if (all[i] != null && all[i].number == number)
                    return all[i];
            }
            return null;
        }

        public WeaponEntity FindWeapon(string id) {
            if (weapons == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < weapons.Length; i++) {
                if (weapons[i] != null && weapons[i].id == id)
                    return weapons[i];
            }
            return null;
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

        /// <summary>Номер первого ещё не открытого уровня.</summary>
        public int FirstLockedLevelNumber() {
            LevelEntity[] all = SortedLevels;
            for (int i = 0; i < all.Length; i++) {
                if (all[i] != null && !ProgressManager.IsUnlocked(all[i]))
                    return all[i].number;
            }

            return all.Length > 0 ? all[all.Length - 1].number + 1 : 1;
        }
    }
}