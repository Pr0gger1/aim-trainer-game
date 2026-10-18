using System;
using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Upgrades;
using UnityEngine;

namespace AimTrainer.Bonuses {
    sealed class ActiveBonus {
        public BonusEntity entity;
        public float Remaining;
    }
    
    /// <summary>Состояние одного активного бонуса для отображения в интерфейсе.</summary>
    public readonly struct ActiveBonusInfo {
        public ActiveBonusInfo(string label, Color color, float remaining, float total) {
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
    ///     Временные бонусы уровня.
    ///     Бонус срабатывает один раз на отметке своей доли длительности уровня
    ///     и действует ограниченное время; Extra Time срабатывает мгновенно.
    /// </summary>
    public sealed class BonusManager : MonoBehaviour {
        private readonly Dictionary<string, int> _activations = new Dictionary<string, int>();

        private readonly List<ActiveBonus> _active = new List<ActiveBonus>();
        private readonly List<ActiveBonusInfo> _view = new List<ActiveBonusInfo>();

        private BonusEntity[] _entities = Array.Empty<BonusEntity>();
        private float _levelDuration;

        /// <summary>Множитель очков от активных бонусов.</summary>
        public float ScoreMultiplier { get; private set; } = 1f;

        /// <summary>Множитель скорости мишеней. Меньше единицы — медленнее.</summary>
        public float TargetSpeedMultiplier { get; private set; } = 1f;

        /// <summary>Добавка к множителю серии попаданий.</summary>
        public float ComboBonus { get; private set; }

        public bool HasActiveBonus => _active.Count > 0;

        public event Action<BonusEntity> BonusActivated;
        public event Action<BonusEntity> BonusEnded;
        public event Action<float> ExtraTimeRequested;

        public void Begin(LevelEntity level, GameDatabase database, UpgradeModifiers upgrades) {
            Clear();

            _entities = database != null ? database.AllBonuses() : Array.Empty<BonusEntity>();
            _activations.Clear();

            // Улучшение замедления действует постоянно, в отличие от бонуса Slow Motion.
            TargetSpeedMultiplier = upgrades.TargetSpeedMultiplier;

            _levelDuration = level != null
                ? Mathf.Max(1f, level.duration + upgrades.LevelTimeBonus)
                : 0f;
        }

        /// <summary>
        ///     Обновляет таймеры бонусов и включает те, чей момент наступил.
        /// </summary>
        public void Tick(float elapsedSeconds, float deltaTime) {
            for (int i = _active.Count - 1; i >= 0; i--) {
                ActiveBonus bonus = _active[i];
                bonus.Remaining -= deltaTime;

                if (bonus.Remaining > 0f)
                    continue;

                _active.RemoveAt(i);
                BonusEnded?.Invoke(bonus.entity);
            }

            RecalculateModifiers();

            if (_levelDuration > 0f)
                TriggerDueBonuses(elapsedSeconds / _levelDuration);
        }

        public void Clear() {
            _active.Clear();
            ScoreMultiplier = 1f;
            TargetSpeedMultiplier = 1f;
            ComboBonus = 0f;
        }

        /// <summary>Снимок активных бонусов для HUD.</summary>
        public IReadOnlyList<ActiveBonusInfo> GetActiveBonuses() {
            _view.Clear();

            foreach (ActiveBonus bonus in _active) {
                _view.Add(new ActiveBonusInfo(
                    bonus.entity.displayName,
                    bonus.entity.color,
                    bonus.Remaining,
                    bonus.entity.duration));
            }

            return _view;
        }

        // ─── Внутренняя логика ───────────────────────────────────

        private void TriggerDueBonuses(float progress) {
            // Порядок задаёт приоритет: сначала усиление очков, затем остальные.
            TryTrigger(BonusType.DoubleScore, progress);
            TryTrigger(BonusType.SlowMotion, progress);
            TryTrigger(BonusType.PrecisionBonus, progress);
            TryTrigger(BonusType.ExtraTime, progress);
        }

        private void TryTrigger(BonusType type, float progress) {
            foreach (BonusEntity definition in _entities) {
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

        private void Activate(BonusEntity entity) {
            _active.Add(new ActiveBonus {
                entity = entity,
                Remaining = Mathf.Max(0.1f, entity.duration)
            });

            RecalculateModifiers();
        }

        private void RecalculateModifiers() {
            float score = 1f;
            float speed = TargetSpeedMultiplier;
            float combo = 0f;

            foreach (ActiveBonus bonus in _active) {
                switch (bonus.entity.type) {
                    case BonusType.DoubleScore:
                        score *= bonus.entity.magnitude;
                        break;
                    case BonusType.SlowMotion:
                        speed /= Mathf.Max(0.01f, bonus.entity.magnitude);
                        break;
                    case BonusType.PrecisionBonus:
                        combo += bonus.entity.magnitude;
                        break;
                }
            }

            ScoreMultiplier = score;
            TargetSpeedMultiplier = Mathf.Clamp(speed, 0.1f, 1f);
            ComboBonus = combo;
        }
    }
}