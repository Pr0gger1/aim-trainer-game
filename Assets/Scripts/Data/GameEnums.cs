namespace AimTrainer.Data
{
    /// <summary>Четыре типа тренировочных испытаний (раздел 5.3 ТЗ).</summary>
    public enum LevelType
    {
        Static = 1,
        Moving = 2,
        Vanishing = 3,
        Combined = 4
    }

    /// <summary>Способ перемещения мишени (раздел 5.3, тип 2).</summary>
    public enum TargetMotionKind
    {
        None = 0,
        Linear = 1,
        Bounce = 2,
        Orbit = 3,
        Sine = 4,
        Chase = 5
    }

    /// <summary>Тип временного бонуса (раздел 10 ТЗ).</summary>
    public enum BonusType
    {
        SlowMotion = 0,
        DoubleScore = 1,
        ExtraTime = 2,
        PrecisionBonus = 3
    }

    /// <summary>Какое улучшение изменяет (раздел 9 ТЗ).</summary>
    public enum UpgradeEffectType
    {
        WeaponSpread = 0,
        MagazineSize = 1,
        ReloadSpeed = 2,
        ComboMultiplier = 3,
        ScoreGain = 4,
        TargetSpeed = 5,
        LevelTime = 6
    }

    /// <summary>Зоны карты уровней (раздел 5.2 ТЗ).</summary>
    public enum LevelZone
    {
        Training = 0,
        Motion = 1,
        Reaction = 2,
        Combined = 3,
        Master = 4
    }
}