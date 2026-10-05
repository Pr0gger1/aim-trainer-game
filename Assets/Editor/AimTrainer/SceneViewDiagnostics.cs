using System.Text;
using UnityEditor;
using UnityEngine;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Геометрия, исчезающая при приближении, — это ближняя плоскость камеры
    ///     Scene view, а не отсечение граней материала: пропадает объект целиком.
    ///
    ///     Ручная установка camera.nearClipPlane не помогает, пока включён
    ///     Dynamic Clipping: редактор пересчитывает плоскости каждый кадр по
    ///     размеру окна и затирает заданное значение. Поэтому сначала нужно
    ///     выключить dynamicClip, и только потом задавать nearClip.
    ///
    ///     Обе настройки живут в редакторе и в проекте не сохраняются — это
    ///     личное удобство, а не часть сцены.
    /// </summary>
    public static class SceneViewDiagnostics {
        [MenuItem("Tools/Aim Trainer/Report Scene View Camera", priority = 72)]
        public static void Report() {
            var log = new StringBuilder();

            foreach (SceneView view in SceneView.sceneViews) {
                SceneView.CameraSettings settings = view.cameraSettings;
                Camera camera = view.camera;

                if (settings == null && camera == null)
                    continue;

                log.AppendLine($"Окно: {view.name}");
                log.AppendLine($"  ближняя плоскость: {(settings != null ? settings.nearClip.ToString("0.###") : "нет настроек")}");
                log.AppendLine($"  дальняя плоскость: {(settings != null ? settings.farClip.ToString("0.###") : "нет настроек")}");
                log.AppendLine($"  динамическое отсечение: {(settings != null ? settings.dynamicClip.ToString() : "нет настроек")}");
                log.AppendLine($"  отсечение окклюзии: {(settings != null ? settings.occlusionCulling.ToString() : "нет настроек")}");
                log.AppendLine($"  угол обзора: {(settings != null ? settings.fieldOfView.ToString("0.#") : "нет настроек")}");
            }

            if (log.Length == 0)
                log.AppendLine("Окно Scene view не найдено: откройте сцену и повторите.");

            Debug.Log($"[SceneViewDiagnostics]\n{log}");
        }

        /// <summary>
        ///     Выключает пересчёт плоскостей и опускает ближнюю к минимуму:
        ///     с 0.01 до объекта можно подлететь вплотную.
        /// </summary>
        [MenuItem("Tools/Aim Trainer/Fix Scene View Clipping", priority = 73)]
        public static void FixClipping() {
            const float nearClip = 0.01f;
            int count = 0;

            foreach (SceneView view in SceneView.sceneViews) {
                SceneView.CameraSettings settings = view.cameraSettings;

                if (settings == null)
                    continue;

                // dynamicClip обязан быть выключен: включённый пересчитывает
                // плоскости по размеру окна и возвращает своё значение.
                settings.dynamicClip = false;
                settings.nearClip = nearClip;
                view.cameraSettings = settings;

                count++;
            }

            Debug.Log(count > 0
                ? $"[SceneViewDiagnostics] Ближняя плоскость {nearClip}, динамическое отсечение выключено (окон: {count})."
                : "[SceneViewDiagnostics] Окно Scene view не найдено: откройте сцену и повторите.");
        }

        /// <summary>Отключает отсечение окклюзии в Scene view.</summary>
        [MenuItem("Tools/Aim Trainer/Disable Scene View Occlusion Culling", priority = 74)]
        public static void DisableOcclusionCulling() {
            int count = 0;

            foreach (SceneView view in SceneView.sceneViews) {
                SceneView.CameraSettings settings = view.cameraSettings;

                if (settings == null)
                    continue;

                settings.occlusionCulling = false;
                view.cameraSettings = settings;

                count++;
            }

            Debug.Log($"[SceneViewDiagnostics] Отсечение окклюзии выключено (окон: {count}).");
        }
    }
}