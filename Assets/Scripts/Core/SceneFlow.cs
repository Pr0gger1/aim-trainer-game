using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AimTrainer.Core {
    /// <summary>Затемнение и загрузка сцены, которые умеет выполнять интерфейс.</summary>
    public interface ISceneTransition {
        bool IsTransitioning { get; }
        void TransitionTo(Action loadScene, float duration);
        void StartFadeIn(float duration);
    }

    /// <summary>
    ///     Переход между сценами без ссылки ядра на интерфейс.
    ///
    ///     Загрузка раньше жила в <c>GameManager</c> и вызывала <c>UiManager</c>
    ///     напрямую: ядро зависело от слоя UI, и игровую логику нельзя было
    ///     проверить без экранов. Теперь интерфейс регистрирует себя здесь,
    ///     а при его отсутствии сцена грузится без затемнения.
    /// </summary>
    public static class SceneFlow {
        /// <summary>Длительность затемнения по умолчанию, пока интерфейс не задал свою.</summary>
        private const float DefaultTransitionDuration = 0.25f;

        public static ISceneTransition Transition { get; set; }

        public static bool IsTransitioning => Transition != null && Transition.IsTransitioning;

        public static void Load(string sceneName) {
            if (string.IsNullOrEmpty(sceneName))
                return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName)) {
                Debug.LogError($"[SceneFlow] Сцена '{sceneName}' отсутствует в настройках сборки.");
                return;
            }

            if (Transition == null) {
                SceneManager.LoadScene(sceneName);
                return;
            }

            Transition.TransitionTo(() => SceneManager.LoadScene(sceneName), DefaultTransitionDuration);
        }

        /// <summary>Проявляет загруженную сцену: затемнение снимается после загрузки.</summary>
        public static void NotifySceneLoaded() {
            Transition?.StartFadeIn(DefaultTransitionDuration);
        }
    }
}
