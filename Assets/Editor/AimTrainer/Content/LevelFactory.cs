using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Scoring;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    /// <summary>
    ///     Уровни строятся по общей формуле сложности: параметры плавно
    ///     ухудшаются от 1 к 25
    /// </summary>
    public class LevelFactory : ScriptableObjectCollectionFactory {
        private const int LevelCount = 25;

        /// <summary>
        ///     Комбо, по которому считаются пороги звёзд. Совпадает с той
        ///     величиной, ради которой эти пороги и рассчитываются.
        /// </summary>
        private const int ReferenceCombo = 10;

        private static readonly TargetSpawnSettings SpawnSettings = new TargetSpawnSettings(
            1.8f,
            5f,
            10f,
            26f,
            10f,
            2f,
            1.2f,
            5.5f,
            3.5f,
            0.05f,
            0.02f
        );

        public override void Generate() {
            Entities = SaveAll(MakeAll(), $"{ConfigRoot}/Levels");
        }

        /// <summary>
        ///     Округление до сантиметра. Ассеты уровней читаются глазами в инспекторе,
        ///     и длинный хвост после запятой там только мешает.
        /// </summary>
        private static float Round(float value) {
            return Mathf.Round(value * 100f) / 100f;
        }

        private static LevelEntity[] MakeAll() {
            LevelEntity[] levels = new LevelEntity[LevelCount];

            for (int i = 0; i < LevelCount; i++)
                levels[i] = MakeLevel(i);

            return levels;
        }

        /// <summary>Уровень по индексу: индекс задаёт и номер, и сложность.</summary>
        private static LevelEntity MakeLevel(int index) {
            int number = index + 1;
            float difficulty = index / (float)(LevelCount - 1);

            LevelEntity level = ScriptableObject.CreateInstance<LevelEntity>();
            level.name = $"Level_{number:00}";
            level.number = number;
            level.title = Localization.LevelTitle.Key(index);
            level.zone = ZoneFor(index);
            level.type = TypeFor(level.zone);

            level.targetCount = Mathf.RoundToInt(Mathf.Lerp(8f, 20f, difficulty));
            level.targetSize = Mathf.Round(Mathf.Lerp(0.95f, 0.38f, difficulty) * 100f) / 100f;
            level.duration = Mathf.Round(Mathf.Lerp(60f, 50f, difficulty));
            level.moveSpeed = Mathf.Round(Mathf.Lerp(1.4f, 6.6f, difficulty) * 10f) / 10f;
            level.moveAmplitude = Mathf.Round(Mathf.Lerp(1.5f, 3.5f, difficulty) * 10f) / 10f;
            level.orbitRadius = Mathf.Round(Mathf.Lerp(1.2f, 2.6f, difficulty) * 10f) / 10f;
            level.orbitSpeed = Mathf.Round(Mathf.Lerp(1.4f, 3.2f, difficulty) * 10f) / 10f;

            // Время жизни есть только там, где мишень обязана исчезать сама.
            level.targetLifetime = HasLifetime(level.type)
                ? Mathf.Round(Mathf.Lerp(
                    SpawnSettings.LifetimeNear,
                    SpawnSettings.LifetimeFar,
                    difficulty) * 10f) / 10f
                : 0f;

            level.spawnInterval = Mathf.Round(Mathf.Lerp(1.1f, 0.55f, difficulty) * 100f) / 100f;
            level.maxConcurrent = Mathf.Clamp(2 + Mathf.RoundToInt(difficulty * 4f), 2, 6);
            level.minAccuracy = Mathf.Round(Mathf.Lerp(25f, 55f, difficulty));
            level.shotLimit = ShotLimitFor(index);
            level.requireSequenceOrder = number >= 21;

            level.motion = MotionFor(level.zone, index);
            if (level.motion == TargetMotionKind.None)
                level.moveSpeed = 0f;

            ApplyStageColors(level);

            level.spawnCenter = new Vector3(0f, SpawnSettings.Height, SpawnSettings.SpawnDepthFor(difficulty));
            level.spawnExtents = new Vector3(
                Round(SpawnSettings.SpawnWidthFor(level.spawnCenter.z)),
                Round(SpawnSettings.HalfHeightFor(level.spawnCenter.z, level.targetSize)),
                SpawnSettings.DepthExtent);

            level.minTargetDistance = Mathf.Round(Mathf.Lerp(1.4f, 2.2f, difficulty) * 10f) / 10f;
            level.baseTargetScore = 100;

            ApplyStarThresholds(level);

            return level;
        }

        private static LevelZone ZoneFor(int index) {
            return (LevelZone)Mathf.Clamp(index / 5, 0, 4);
        }

        /// <summary>Самостоятельное исчезновение нужно только исчезающим и комбинированным мишеням.</summary>
        private static bool HasLifetime(LevelType type) {
            return type is LevelType.Vanishing or LevelType.Combined;
        }

        private static LevelType TypeFor(LevelZone zone) {
            switch (zone) {
                case LevelZone.Training: return LevelType.Static;
                case LevelZone.Motion: return LevelType.Moving;
                case LevelZone.Reaction: return LevelType.Vanishing;
                default: return LevelType.Combined;
            }
        }

        /// <summary>Траектории усложняются от уровня к уровню внутри зоны.</summary>
        private static TargetMotionKind MotionFor(LevelZone zone, int index) {
            switch (zone) {
                case LevelZone.Training:
                    return TargetMotionKind.None;

                case LevelZone.Motion: {
                    TargetMotionKind[] motions = {
                        TargetMotionKind.Linear, TargetMotionKind.Sine, TargetMotionKind.Orbit, TargetMotionKind.Bounce, TargetMotionKind.Chase
                    };
                    return motions[Mathf.Clamp(index - 5, 0, motions.Length - 1)];
                }

                case LevelZone.Reaction:
                    return index % 2 == 0 ? TargetMotionKind.None : TargetMotionKind.Linear;

                default:
                    return index % 2 == 0 ? TargetMotionKind.Linear : TargetMotionKind.Orbit;
            }
        }

        /// <summary>Первые уровни зоны дают неограниченный боезапас, дальше он ограничен.</summary>
        private static int ShotLimitFor(int index) {
            if (index % 5 < 2)
                return 0;

            int[] limits = {
                32, 30, 26, 24, 20, 18, 16
            };
            int step = Mathf.Min(limits.Length - 1, index / 5);
            return limits[step];
        }

        private static void ApplyStageColors(LevelEntity level) {
            switch (level.zone) {
                case LevelZone.Training:
                    level.targetColor = Theme.ZoneTrainingTarget;
                    level.accentColor = Theme.ZoneTrainingAccent;
                    break;
                case LevelZone.Motion:
                    level.targetColor = Theme.ZoneMotionTarget;
                    level.accentColor = Theme.ZoneMotionAccent;
                    break;
                case LevelZone.Reaction:
                    level.targetColor = Theme.ZoneReactionTarget;
                    level.accentColor = Theme.ZoneReactionAccent;
                    break;
                case LevelZone.Combined:
                    level.targetColor = Theme.ZoneCombinedTarget;
                    level.accentColor = Theme.ZoneCombinedAccent;
                    break;
                default:
                    level.targetColor = Theme.ZoneFinalTarget;
                    level.accentColor = Theme.ZoneFinalAccent;
                    break;
            }
        }

        /// <summary>
        ///     Пороги звёзд считаются по той же формуле, что и начисление очков,
        ///     поэтому звёзды достижимы честной игрой с любым оружием. Место попадания
        ///     не учитывается: множитель зон в среднем по площади мишени равен единице.
        /// </summary>
        private static void ApplyStarThresholds(LevelEntity level) {
            float hitValue = level.baseTargetScore
                             * ScoreManager.TypeFactorFor(level.type)
                             * ScoreManager.SizeFactorFor(level.targetSize)
                             * ComboRules.MultiplierFor(ReferenceCombo);

            level.scoreOneStar = Mathf.RoundToInt(level.targetCount * 0.40f * hitValue);
            level.scoreTwoStars = Mathf.RoundToInt(level.targetCount * 0.68f * hitValue);
            level.scoreThreeStars = Mathf.RoundToInt(level.targetCount * 0.95f * hitValue);
            level.SanitizeThresholds();
        }
    }
}