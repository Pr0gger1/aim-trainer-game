using System.Collections.Generic;
using AimTrainer.Bonuses;
using AimTrainer.Data;

namespace AimTrainer.Core {
    /// <summary>
    ///     Снимок игрового состояния для интерфейса.
    ///     Формируется один раз за кадр менеджером уровня, чтобы HUD
    ///     не обращался к подсистемам напрямую.
    /// </summary>
    public readonly struct HudSnapshot {
        public HudSnapshot(
            LevelEntity level,
            int score,
            float timeRemaining,
            int hits,
            int misses,
            int shots,
            float accuracy,
            int combo,
            float comboMultiplier,
            WeaponEntity weapon,
            int magazineSize,
            int ammoInMagazine,
            int shotsRemaining,
            bool unlimitedShots,
            bool isReloading,
            float reloadProgress,
            IReadOnlyList<ActiveBonusInfo> bonuses) {
            Level = level;
            Score = score;
            TimeRemaining = timeRemaining;
            Hits = hits;
            Misses = misses;
            Shots = shots;
            Accuracy = accuracy;
            Combo = combo;
            ComboMultiplier = comboMultiplier;
            Weapon = weapon;
            MagazineSize = magazineSize;
            AmmoInMagazine = ammoInMagazine;
            ShotsRemaining = shotsRemaining;
            UnlimitedShots = unlimitedShots;
            IsReloading = isReloading;
            ReloadProgress = reloadProgress;
            Bonuses = bonuses;
        }

        public LevelEntity Level { get; }
        public int Score { get; }
        public float TimeRemaining { get; }
        public int Hits { get; }
        public int Misses { get; }
        public int Shots { get; }
        public float Accuracy { get; }
        public int Combo { get; }
        public float ComboMultiplier { get; }
        public WeaponEntity Weapon { get; }
        public int MagazineSize { get; }
        public int AmmoInMagazine { get; }
        public int ShotsRemaining { get; }
        public bool UnlimitedShots { get; }
        public bool IsReloading { get; }
        public float ReloadProgress { get; }
        public IReadOnlyList<ActiveBonusInfo> Bonuses { get; }

        /// <summary>
        ///     Заголовок уровня. Русского текста здесь нет: строка приходит
        ///     из таблицы переводов, иначе ключ нельзя было бы перевести,
        ///     а страж-тест не видел текст вне папки UI.
        /// </summary>
        public string LevelTitle => Level != null
            ? Localization.F(Localization.Hud.Level, Level.number)
            : string.Empty;
        public string LevelSubtitle => Level != null ? Level.TypeLabel.ToUpperInvariant() : string.Empty;
    }
}