using System;
using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Upgrades;
using UnityEngine;

namespace AimTrainer.Bonuses
{
    /// <summary>Состояние одного активного бонуса для отображения в интерфейсе.</summary>
    public readonly struct ActiveBonusInfo
    {
        public ActiveBonusInfo(string label, Color color, float remaining, float total)
        {
            Label = label;
            Color = color;
            Remaining = remaining;
            Total = total;
        }

        public string Label { get; }
        public Color Color { get; }
        public float Remaining { get; }
        public float Total { get; }

        /// <summary>Доля оставшегося времени действия, от 1 до 0.</summary>
        public float RemainingFraction => Total > 0f ? Mathf.Clamp01(Remaining / Total) : 0f;
    }

    /// <summary>
    /// Временные бонусы уровня (раздел 10 ТЗ).
    /// Бонус срабатывает один раз на отметке своей доли длительности уровня
    /// и действует ограниченное время; Extra Time срабатывает мгновенно.
    /// </summary>
    public sealed class BonusManager : MonoBehaviour
    {
        private sealed class ActiveBonus
        {
            public BonusDefinition Definition;
            public float Remaining;
        }

        private readonly List<ActiveBonus> _active = new();
        private readonly Dictionary<string, int> _activations = new();
        private readonly List<ActiveBonusInfo> _view = new();

        private BonusDefinition[] _definitions = Array.Empty<BonusDefinition>();
        private float _levelDuration;

        public event Action<BonusDefinition> BonusActivated;
        public event Action<BonusDefinition> BonusEnded;
        public event Action<float> ExtraTimeRequested;

        /// <summary>Множитель очков от активных бонусов.</summary>
        public float ScoreMultiplier { get; private set; } = 1f;

        /// <summary>Множитель скорости мишеней. Меньше единицы — медленнее.</summary>
        public float TargetSpeedMultiplier { get; private set; } = 1f;

        /// <summary>Добавка к множителю серии попаданий.</summary>
        public float ComboBonus { get; private set; }

        public bool HasActiveBonus => _active.Count > 0;

        public void Begin(LevelDefinition level, GameDatabase database, UpgradeModifiers upgrades)
        {
            Clear();

            _definitions = database != null ? database.AllBonuses() : Array.Empty<BonusDefinition>();
            _activations.Clear();

            // Улучшение замедления действует постоянно, в отличие от бонуса Slow Motion.
            TargetSpeedMultiplier = upgrades.TargetSpeedMultiplier;

            _levelDuration = level != null
                ? Mathf.Max(1f, level.duration + upgrades.LevelTimeBonus)
                : 0f;
        }

        /// <summary>
        /// Обновляет таймеры бонусов и включает те, чей момент наступил.
        /// </summary>
        public void Tick(float elapsedSeconds, float deltaTime)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveBonus bonus = _active[i];
                bonus.Remaining -= deltaTime;

                if (bonus.Remaining > 0f)
                    continue;

                _active.RemoveAt(i);
                BonusEnded?.Invoke(bonus.Definition);
            }

            RecalculateModifiers();

            if (_levelDuration > 0f)
                TriggerDueBonuses(elapsedSeconds / _levelDuration);
        }

        public void Clear()
        {
            _active.Clear();
            ScoreMultiplier = 1f;
            TargetSpeedMultiplier = 1f;
            ComboBonus = 0f;
        }

        /// <summary>Снимок активных бонусов для HUD.</summary>
        public IReadOnlyList<ActiveBonusInfo> GetActiveBonuses()
        {
            _view.Clear();

            foreach (ActiveBonus bonus in _active)
            {
                _view.Add(new ActiveBonusInfo(
                    bonus.Definition.displayName,
                    bonus.Definition.color,
                    bonus.Remaining,
                    bonus.Definition.duration));
            }

            return _view;
        }

        // ─── Внутренняя логика ───────────────────────────────────

        private void TriggerDueBonuses(float progress)
        {
            // Порядок задаёт приоритет: сначала усиление очков, затем остальные.
            TryTrigger(BonusType.DoubleScore, progress);
            TryTrigger(BonusType.SlowMotion, progress);
            TryTrigger(BonusType.PrecisionBonus, progress);
            TryTrigger(BonusType.ExtraTime, progress);
        }

        private void TryTrigger(BonusType type, float progress)
        {
            foreach (BonusDefinition definition in _definitions)
            {
                if (definition.type != type || progress < definition.unlockAfterFraction)
                    continue;

                _activations.TryGetValue(definition.id, out int used);
                if (used >= definition.maxActivationsPerLevel)
                    continue;

                _activations[definition.id] = used + 1;

                if (type == BonusType.ExtraTime)
                    ExtraTimeRequested?.Invoke(definition.magnitude);
                else
                    Activate(definition);

                BonusActivated?.Invoke(definition);
                return;
            }
        }

        private void Activate(BonusDefinition definition)
        {
            _active.Add(new ActiveBonus
            {
                Definition = definition,
                Remaining = Mathf.Max(0.1f, definition.duration)
            });

            RecalculateModifiers();
        }

        private void RecalculateModifiers()
        {
            float score = 1f;
            float speed = TargetSpeedMultiplier;
            float combo = 0f;

            foreach (ActiveBonus bonus in _active)
            {
                switch (bonus.Definition.type)
                {
                    case BonusType.DoubleScore:
                        score *= bonus.Definition.magnitude;
                        break;
                    case BonusType.SlowMotion:
                        speed /= Mathf.Max(0.01f, bonus.Definition.magnitude);
                        break;
                    case BonusType.PrecisionBonus:
                        combo += bonus.Definition.magnitude;
                        break;
                }
            }

            ScoreMultiplier = score;
            TargetSpeedMultiplier = Mathf.Clamp(speed, 0.1f, 1f);
            ComboBonus = combo;
        }
    }
}