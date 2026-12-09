using System;
using System.Collections;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI {
    /// <summary>
    ///     Общее управление интерфейсом приложения:
    ///     затемнение при смене сцен и счётчик кадров.
    ///     Существует между сценами и создаёт себя сам: ядро больше не знает
    ///     о слое интерфейса, иначе его нельзя было бы собрать без UI.
    ///
    ///     Служебный слой собран на UI Toolkit, как и экраны: раньше затемнение
    ///     жило на Canvas, и порядок отрисовки двух технологий зависел от
    ///     настроек панели. Теперь это отдельный UIDocument со своим
    ///     PanelSettings (sortingOrder 100), поэтому он всегда поверх экранов.
    /// </summary>
    public sealed class UiManager : MonoBehaviour, ISceneTransition {
        private const float FadeDuration = 0.25f;
        private const string OverlayTreePath = "UI/Overlay";
        private const string OverlayPanelPath = "UI/PanelOverlay";

        private float _elapsed;
        private VisualElement _fade;
        private Label _fpsLabel;
        private float _frames;
        private bool _isTransitioning;
        private float _refreshedFps;

        public static UiManager Instance { get; private set; }

        public static bool Exists => Instance != null;

        /// <summary>
        ///     Идёт ли затемнение с переходом. Пока флаг поднят, новая загрузка сцены
        ///     не запускается — иначе двойной клик по кнопке открыл бы две сцены.
        /// </summary>
        public static bool IsTransitioning => Instance != null && Instance._isTransitioning;

        bool ISceneTransition.IsTransitioning => _isTransitioning;

        /// <summary>
        ///     Служебный слой нужен в любой сцене, а объекта в сценах нет:
        ///     раньше его создавал <c>GameManager</c>, из-за чего ядро зависело
        ///     от интерфейса. Теперь интерфейс поднимает себя сам.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() {
            if (Exists)
                return;

            GameObject host = new GameObject(nameof(UiManager));
            host.AddComponent<UiManager>();
        }

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            SceneFlow.Transition = this;
            ComposeOverlay();
        }

        private void Update() {
            UpdateFps();
        }

        private void OnDestroy() {
            if (Instance == this)
                Instance = null;

            if (ReferenceEquals(SceneFlow.Transition, this))
                SceneFlow.Transition = null;
        }

        /// <summary>
        ///     Собирает служебный слой в рантайме: менеджер создаётся из кода,
        ///     поэтому ссылок на ассеты в инспекторе у него нет — они лежат
        ///     в Resources.
        /// </summary>
        private void ComposeOverlay() {
            VisualTreeAsset tree = Resources.Load<VisualTreeAsset>(OverlayTreePath);
            PanelSettings panel = Resources.Load<PanelSettings>(OverlayPanelPath);

            if (tree == null || panel == null) {
                Debug.LogError("[UiManager] Нет Assets/Resources/UI/Overlay.uxml или " +
                               "PanelOverlay.asset: затемнение и счётчик кадров отключены.");
                return;
            }

            // Документ включается только после назначения настроек панели:
            // AddComponent на активном объекте сразу вызывает OnEnable,
            // и тот построил бы дерево с пустыми настройками.
            GameObject host = new GameObject("UiOverlay");
            host.SetActive(false);
            host.transform.SetParent(transform, false);

            UIDocument document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;

            host.SetActive(true);

            VisualElement root = document.rootVisualElement;

            if (root == null) {
                Debug.LogError("[UiManager] Служебный слой не построился: проверьте PanelOverlay.asset.");
                return;
            }

            _fade = root.Q("fade");
            _fpsLabel = root.Q<Label>("fps");

            // Служебный слой лежит поверх экранов (sortingOrder 100), поэтому
            // любой элемент с PickingMode.Position забрал бы клик у кнопок
            // нижней панели. Затемнение и счётчик — только картинка.
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
        }

        /// <summary>Проявляет новую сцену сразу после её загрузки.</summary>
        public void StartFadeIn(float duration = FadeDuration) {
            StartCoroutine(RampAlpha(0f, duration));
        }

        void ISceneTransition.TransitionTo(Action loadScene, float duration) {
            if (_isTransitioning)
                return;

            StartCoroutine(TransitionRoutine(loadScene, duration));
        }

        private IEnumerator RampAlpha(float target, float duration) {
            if (_fade == null)
                yield break;

            float start = _fade.resolvedStyle.opacity;
            float elapsed = 0f;

            while (elapsed < duration) {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

                _fade.style.opacity = Mathf.Lerp(start, target, progress);

                yield return null;
            }

            _fade.style.opacity = target;
        }

        private IEnumerator TransitionRoutine(Action loadScene, float duration) {
            _isTransitioning = true;

            yield return RampAlpha(1f, duration);

            Time.timeScale = 1f;
            CursorService.SetLocked(false);

            loadScene?.Invoke();

            _isTransitioning = false;
        }

        /// <summary>Счётчик кадров включается настройкой и не влияет на производительность.</summary>
        private void UpdateFps() {
            if (_fpsLabel == null)
                return;

            bool visible = ProgressManager.ShowFps;

            // display, а не visibility: скрытый счётчик не должен занимать место
            // и участвовать в раскладке.
            _fpsLabel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

            if (!visible)
                return;

            _frames++;
            _elapsed += Time.unscaledDeltaTime;

            if (_elapsed < 0.5f)
                return;

            _refreshedFps = _frames / _elapsed;
            _frames = 0f;
            _elapsed = 0f;

            _fpsLabel.text = $"{_refreshedFps:0} FPS";
        }
    }
}
