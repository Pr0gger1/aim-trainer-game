using UnityEngine;

namespace Editor.AimTrainer.Content {
  readonly struct TargetSpawnSettings {
        public TargetSpawnSettings(
            float height,
            float depthNear,
            float depthFar,
            float viewHalfAngle,
            float viewHalfAngleVertical,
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
            ViewHalfAngle = viewHalfAngle;
            ViewHalfAngleVertical = viewHalfAngleVertical;
            HeightExtent = heightExtent;
            DepthExtent = depthExtent;
            LifetimeNear = lifetimeNear;
            LifetimeFar = lifetimeFar;
            FloorTop = floorTop;
            FloorGap = floorGap;
        }

        /// <summary>
        ///     Высота центра области появления. Выше линии глаз: область симметрична
        ///     относительно центра, и при центре на уровне глаз всё полезное
        ///     пространство над головой пропадало, а вниз столько не влезает.
        /// </summary>
        public float Height { get; }
        public float DepthNear { get; }
        public float DepthFar { get; }
        
        /// <summary>
        ///     Половина угла обзора, в который должна помещаться стена целей по
        ///     ширине. Задаётся углом, а не метрами: на 5 м и на 10 м от игрока
        ///     одна и та же ширина в метрах занимает вдвое разный кусок экрана,
        ///     и на дальних уровнях мишени уезжали за край кадра.
        /// </summary>
        public float ViewHalfAngle { get; }

        /// <summary>
        ///     Половина угла обзора по высоте. Задан тем же углом, что и ширина, и по
        ///     той же причине: полоса целей должна занимать постоянный кусок кадра,
        ///     а на ближних уровнях метры превращаются в обзор почти до потолка —
        ///     приходится задирать камеру вверх.
        /// </summary>
        public float ViewHalfAngleVertical { get; }
        
        /// <summary>Предельный полуразмер области по высоте.</summary>
        public float HeightExtent { get; }
        public float DepthExtent { get; }

        /// <summary>Сколько активна исчезающая мишень на первом уровне, в секундах.</summary>
        public float LifetimeNear { get; }

        /// <summary>Сколько активна исчезающая мишень на последнем уровне, в секундах.</summary>
        public float LifetimeFar { get; }

        /// <summary>Верхняя грань пола арены. Из неё считается запас до мишени.</summary>
        public float FloorTop { get; }

        /// <summary>Зазор между низом мишени и полом: чтобы диск не резался о землю.</summary>
        public float FloorGap { get; }
        
        /// <summary>Насколько далеко от игрока стоит область появления на этом уровне.</summary>
        public float SpawnDepthFor(float difficulty) {
            return Mathf.Round(Mathf.Lerp(DepthNear, DepthFar, difficulty) * 10f) / 10f;
        }
        
        /// <summary>
        ///     Полуразмер области по ширине на заданной глубине: тангенс угла
        ///     обзора, умноженный на расстояние. Угловое положение края мишени
        ///     от взгляда не зависит от уровня, поэтому стена всегда занимает
        ///     одну и ту же долю кадра.
        /// </summary>
        public float SpawnWidthFor(float depth) {
            return depth * Mathf.Tan(ViewHalfAngle * Mathf.Deg2Rad);
        }

        /// <summary>
        ///     Полуразмер области по высоте: угол обзора по вертикали, посчитанный на
        ///     расстояние, и ограниченный полом арены. Обе границы важны: сверху нужно
        ///     удержать мишень в верхней четверти кадра, снизу — не дать ей уйти в пол,
        ///     где половина диска режется о землю.
        /// </summary>
        public float HalfHeightFor(float depth, float targetSize) {
            float byView = depth * Mathf.Tan(ViewHalfAngleVertical * Mathf.Deg2Rad);
            float byFloor = Height - (FloorTop + targetSize * 0.5f + FloorGap);

            return Mathf.Clamp(Mathf.Min(byView, byFloor), 0.2f, HeightExtent);
        }

    }
}