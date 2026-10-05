namespace AimTrainer.Data {
    /// <summary>Четыре типа тренировочных испытаний.</summary>
    public enum LevelType {
        Static = 1, Moving = 2, Vanishing = 3,
        Combined = 4
    }

    /// <summary>Способ перемещения мишени.</summary>
    public enum TargetMotionKind {
        None = 0, Linear = 1, Bounce = 2,
        Orbit = 3, Sine = 4, Chase = 5
    }

    /// <summary>Тип временного бонуса.</summary>
    public enum BonusType {
        SlowMotion = 0, DoubleScore = 1, ExtraTime = 2,
        PrecisionBonus = 3
    }

    /// <summary>Какое улучшение изменяет.</summary>
    public enum UpgradeEffectType {
        WeaponSpread = 0, MagazineSize = 1, ReloadSpeed = 2,
        ComboMultiplier = 3, ScoreGain = 4, TargetSpeed = 5,
        LevelTime = 6
    }

    /// <summary>Зоны карты уровней.</summary>
    public enum LevelZone {
        Training = 0, Motion = 1, Reaction = 2,
        Combined = 3, Master = 4
    }
}