using UnityEngine;

namespace Editor.AimTrainer.Content {
  readonly struct TargetSpawnSettings {
        public TargetSpawnSettings(
            float height,
            float depthNear,
            float depthFar,
            float widthMax,
            float heightExtent, 
            float depthExtent,
            float lifetimeNear,
            float lifetimeFar,
            float floorTop,
            float floorGap
        ) {
            Height = height;
            DepthNear = depthNear;
            DepthFar = depthFar;
            WidthMax = widthMax;
            HeightExtent = heightExtent;
            DepthExtent = depthExtent;
            LifetimeNear = lifetimeNear;
            LifetimeFar = lifetimeFar;
            FloorTop = floorTop;
            FloorGap = floorGap;
        }

        /// <summary>Высота центра области появления: примерно уровень глаз игрока.</summary>
        public float Height { get; }
        public float DepthNear { get; }
        public float DepthFar { get; }
        
        /// <summary>Предельная ширина области. Дальше она упирается в кадр камеры.</summary>
        public float WidthMax { get; }
        
        public float HeightExtent { get; }
        public float DepthExtent { get; }

        /// <summary>Сколько живёт исчезающая мишень на первом уровне, в секундах.</summary>
        public float LifetimeNear { get; }

        /// <summary>Сколько живёт исчезающая мишень на последнем уровне, в секундах.</summary>
        public float LifetimeFar { get; }

        /// <summary>Верхняя грань пола арены. Из неё считается запас до мишени.</summary>
        public float FloorTop { get; }

        /// <summary>Зазор между низом мишени и полом: чтобы диск не резался о землю.</summary>
        public float FloorGap { get; }
        
        /// <summary>Насколько далеко от игрока стоит область появления на этом уровне.</summary>
        public float SpawnDepthFor(float difficulty) {
            return Mathf.Round(Mathf.Lerp(DepthNear, DepthFar, difficulty) * 10f) / 10f;
        }
        
        public float SpawnWidthFor(float depth) {
            return Mathf.Min(WidthMax, depth);
        }

        /// <summary>
        ///     Полуразмер области по высоте для целевой мишени заданного размера.
        ///     Нижняя граница области — это высота пола плюс радиус мишени и зазор:
        ///     иначе центр мишени опускался к полу, и половина диска оказывалась под ним.
        /// </summary>
        public float HalfHeightFor(float targetSize) {
            float floorLimit = FloorTop + targetSize * 0.5f + FloorGap;
            return Mathf.Min(HeightExtent, Height - floorLimit);
        }

    }
}