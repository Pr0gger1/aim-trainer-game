using System;
using System.Collections;
using AimTrainer.Progress;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI
{
    /// <summary>
    /// Общее управление интерфейсом приложения (раздел 16 ТЗ):
    /// состояние курсора, затемнение при смене сцен и счётчик кадров.
    /// Существует между сценами вместе с игровым менеджером.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        private const float FadeDuration = 0.25f;
        private const int SortingOrder = 100;

        public static UIManager Instance { get; private set; }

        public static bool Exists => Instance != null;

        /// <summary>
        /// Идёт ли затемнение с переходом. Пока флаг поднят, новая загрузка сцены
        /// не запускается — иначе двойной клик по кнопке открыл бы две сцены.
        /// </summary>
        public static bool IsTransitioning => Instance != null && Instance._isTransitioning;

        private Image _fade;
        private TextMeshProUGUI _fpsLabel;
        private bool _isTransitioning;
        private float _frames;
        private float _elapsed;
        private float _refreshedFps;

        /// <summary>
        /// Показывает или прячет системный курсор.
        /// Работает и без экземпляра менеджера, чтобы им можно было
        /// пользоваться до появления интерфейса.
        /// </summary>
        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            ComposeOverlay();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void ComposeOverlay()
        {
            var canvasHost = new GameObject("UiOverlay",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasHost.transform.SetParent(transform, false);
            canvasHost.layer = LayerMask.NameToLayer("UI");

            var canvas = canvasHost.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            var scaler = canvasHost.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            // Затемнение не должно перехватывать клики по интерфейсу.
            UiPanel fade = UiKit.Panel(canvasHost.transform, "Fade", new Color(0f, 0f, 0f, 0f));
            fade.At(UiEdge.StretchAll);
            fade.Image.raycastTarget = false;
            _fade = fade.Image;

            _fpsLabel = UiKit.Label(canvasHost.transform, "Fps", string.Empty)
                .Font(UiTheme.FontCaption, UiTheme.TextDim).Align(TextAlignmentOptions.TopRight)
                .At(UiEdge.TopRight, -24, -16).Size(300, 26)
                .Label;
        }

        /// <summary>Проявляет новую сцену сразу после её загрузки.</summary>
        public void StartFadeIn(float duration = FadeDuration)
        {
            StartCoroutine(RampAlpha(0f, duration));
        }


        private IEnumerator RampAlpha(float target, float duration)
        {
            Color color = _fade.color;
            float start = color.a;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

                color.a = Mathf.Lerp(start, target, progress);
                _fade.color = color;

                yield return null;
            }

            color.a = target;
            _fade.color = color;
        }

        /// <summary>
        /// Затемняет экран и выполняет переход. Повторные нажатия игнорируются,
        /// чтобы двойной клик не запустил две загрузки подряд.
        /// </summary>
        public void TransitionTo(Action loadScene, float duration = FadeDuration)
        {
            if (_isTransitioning)
                return;

            StartCoroutine(TransitionRoutine(loadScene, duration));
        }

        private IEnumerator TransitionRoutine(Action loadScene, float duration)
        {
            _isTransitioning = true;

            yield return RampAlpha(1f, duration);

            Time.timeScale = 1f;
            SetCursorLocked(false);

            loadScene?.Invoke();

            _isTransitioning = false;
        }

        private void Update()
        {
            UpdateFps();
        }

        /// <summary>Счётчик кадров включается настройкой и не влияет на производительность.</summary>
        private void UpdateFps()
        {
            bool visible = ProgressManager.ShowFps;

            if (_fpsLabel.enabled != visible)
                _fpsLabel.enabled = visible;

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