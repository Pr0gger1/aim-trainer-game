using System;
using System.Collections.Generic;
using AimTrainer.Progress;
using UnityEngine;

namespace AimTrainer.Data
{
    /// <summary>
    /// Корневой конфигурационный объект игры: ссылки на все данные (раздел 16 ТЗ).
    /// Позволяет расширять игру, добавляя ассеты и не трогая код.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        [Header("Контент")]
        public WeaponDefinition[] weapons = Array.Empty<WeaponDefinition>();
        public LevelDefinition[] levels = Array.Empty<LevelDefinition>();
        public UpgradeDefinition[] upgrades = Array.Empty<UpgradeDefinition>();
        public BonusDefinition[] bonuses = Array.Empty<BonusDefinition>();

        [Header("Правила прогрессии")]
        [Tooltip("Сколько звёзд получает игрок за каждый пройденный уровень.")]
        [Range(1, 3)] public int starsPerLevel = 3;
        [Tooltip("Награда за уровень в кредитах за каждую звезду.")]
        [Min(1)] public int creditsPerStar = 60;
        [Tooltip("Награда за достижение нового рекорда уровня.")]
        [Min(0)] public int creditsForRecord = 40;

        private LevelDefinition[] _sortedLevels;

        /// <summary>Уровни, отсортированные по номеру. Кэшируется.</summary>
        public LevelDefinition[] SortedLevels
        {
            get
            {
                if (_sortedLevels == null || _sortedLevels.Length != levels.Length)
                {
                    _sortedLevels = (LevelDefinition[])levels.Clone();
                    Array.Sort(_sortedLevels, (a, b) => a.number.CompareTo(b.number));
                }
                return _sortedLevels;
            }
        }

        public int LevelCount => levels?.Length ?? 0;

        public int TotalStars => LevelCount * starsPerLevel;

        public int EarnedStars
        {
            get
            {
                int total = 0;
                for (int i = 0; i < LevelCount; i++)
                    total += ProgressManager.StarsFor(SortedLevels[i].number);
                return total;
            }
        }

        public int TotalScore
        {
            get
            {
                int total = 0;
                for (int i = 0; i < LevelCount; i++)
                    total += ProgressManager.BestScoreFor(SortedLevels[i].number);
                return total;
            }
        }

        public LevelDefinition FindLevel(int number)
        {
            LevelDefinition[] all = SortedLevels;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].number == number)
                    return all[i];
            }
            return null;
        }

        public WeaponDefinition FindWeapon(string id)
        {
            if (weapons == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null && weapons[i].id == id)
                    return weapons[i];
            }
            return null;
        }

        /// <summary>Все бонусы, доступные игроку.</summary>
        public BonusDefinition[] AllBonuses()
        {
            if (bonuses == null)
                return Array.Empty<BonusDefinition>();

            var result = new List<BonusDefinition>(bonuses.Length);
            foreach (BonusDefinition bonus in bonuses)
            {
                if (bonus != null)
                    result.Add(bonus);
            }
            return result.ToArray();
        }

        /// <summary>Номер первого ещё не открытого уровня.</summary>
        public int FirstLockedLevelNumber()
        {
            LevelDefinition[] all = SortedLevels;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !ProgressManager.IsUnlocked(all[i]))
                    return all[i].number;
            }

            return all.Length > 0 ? all[all.Length - 1].number + 1 : 1;
        }

        private void OnValidate()
        {
            if (levels == null) return;

            for (int i = 0; i < levels.Length; i++)
                levels[i]?.SanitizeThresholds();

            _sortedLevels = null;
        }
    }
}