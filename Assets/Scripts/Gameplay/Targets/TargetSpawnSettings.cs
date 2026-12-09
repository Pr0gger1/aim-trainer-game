using AimTrainer.Data;
using UnityEngine;

namespace AimTrainer.Gameplay.Targets {
    /// <summary>
    ///     Параметры одной создаваемой мишени.
    ///     Собираются менеджером из конфигурации уровня и передаются мишени без изменений.
    /// </summary>
    public readonly struct TargetSpawnSettings {
        public TargetSpawnSettings(
            TargetMotionKind motion,
            float motionSpeed,
            float motionAmplitude,
            float orbitRadius,
            float orbitSpeed,
            float size,
            float lifetime,
            int sequenceIndex,
            Color color,
            Color accentColor,
            Bounds spawnArea,
            Vector3 anchor) {
            Motion = motion;
            MotionSpeed = motionSpeed;
            MotionAmplitude = motionAmplitude;
            OrbitRadius = orbitRadius;
            OrbitSpeed = orbitSpeed;
            Size = size;
            Lifetime = lifetime;
            SequenceIndex = sequenceIndex;
            Color = color;
            AccentColor = accentColor;
            SpawnArea = spawnArea;
            Anchor = anchor;
        }

        public TargetMotionKind Motion { get; }
        public float MotionSpeed { get; }
        public float MotionAmplitude { get; }
        public float OrbitRadius { get; }
        public float OrbitSpeed { get; }
        public float Size { get; }
        public float Lifetime { get; }
        public int SequenceIndex { get; }
        public Color Color { get; }
        public Color AccentColor { get; }
        public Bounds SpawnArea { get; }

        /// <summary>Центр орбиты или исходная точка колебания.</summary>
        public Vector3 Anchor { get; }
    }
}