using System;
using System.Collections;
using AimTrainer.Data;
using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Gameplay.Targets {
    /// <summary>
    ///     Визуальная часть мишени: спрайт, короткие
    ///     анимации появления, поражения и исчезновения.
    /// </summary>
    [RequireComponent(typeof(Target))]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TargetVisual : MonoBehaviour {
        /// <summary>Путь спрайта мишени в Resources. Проверяется тестами.</summary>
        public const string SpriteResourcePath = "Sprites/TargetDisc";

        private const float HitAnimationDuration = 0.12f;

        /// <summary>
        ///     Яркость мишени, которая станет следующей в режиме «по порядку».
        ///     Её выделяют среди ожидающих, чтобы следующий доворот был виден заранее
        ///     и порядок не приходилось запоминать.
        /// </summary>
        private const float UpNextAlpha = 0.6f;

        /// <summary>Яркость остальных ожидающих мишеней: видны, но не спорят с текущей.</summary>
        private const float QueuedAlpha = 0.3f;

        private static Sprite _sharedSprite;
        private static bool _sharedApplied;

        /// <summary>
        ///     Сколько кадров пробуем загрузить спрайт. Бесконечный повтор
        ///     <c>Resources.Load</c> каждый кадр маскировал ошибку импорта:
        ///     мишени оставались невидимыми, а игра работала без сообщения.
        /// </summary>
        private const int SpriteResolveAttempts = 120;

        private static int _resolveAttempts;
        private static bool _resolveFailureLogged;

        private Coroutine _animation;
        private Color _baseColor = Theme.White;

        /// <summary>
        ///     Прозрачность от исчезновения и от места в очереди хранится раздельно.
        ///     Раньше обе писали альфу напрямую, и затухание исчезающей мишени каждый
        ///     кадр стирало приглушение: в режиме «по порядку» все мишени выглядели
        ///     одинаково, и очередь приходилось запоминать по порядку появления.
        /// </summary>
        private float _fade = 1f;

        private float _queueAlpha = 1f;

        private MaterialPropertyBlock _propertyBlock;

        private SpriteRenderer _renderer;

        /// <summary>
        ///     Ссылка на рендерер запрашивается лениво: компонент может быть
        ///     настроен до Awake, в том числе в редакторе.
        /// </summary>
        private SpriteRenderer Renderer {
            get {
                if (!_renderer)
                    _renderer = GetComponent<SpriteRenderer>();

                return _renderer;
            }
        }

        /// <summary>
        ///     Имя спрайта, который реально используется. Нужно для диагностики:
        ///     если готовый спрайт не загрузился, кольца пропадают и мишень
        ///     остаётся невидимой.
        /// </summary>
        public static string ActiveSpriteName {
            get {
                TryResolveSprite();
                return _sharedSprite != null ? _sharedSprite.name : "(not loaded)";
            }
        }

        /// <summary>
        ///     Половина ширины спрайта мишени в единицах, пока масштаб равен единице.
        ///     Нужна, чтобы размер из уровня задавал и картинку, и хитбокс: у разных
        ///     спрайтов он разный, и зашивать константу в логику спавна нельзя.
        /// </summary>
        public float BaseRadius {
            get {
                Sprite sprite = Renderer != null ? Renderer.sprite : null;
                return sprite != null ? sprite.bounds.extents.x : FallbackRadius;
            }
        }

        /// <summary>Полуразмер мишени по умолчанию: 128 пикселей при 100 PPU.</summary>
        private const float FallbackRadius = 0.64f;

        private void Awake() {
            RequireRenderer();
            ApplySprite();
        }

        private void LateUpdate() {
            if (!_sharedSprite) {
                TryResolveSprite();

                if (_sharedSprite) {
                    ApplySprite();
                    _sharedApplied = true;
                }
            }
            else if (!_sharedApplied) {
                ApplySprite();
                _sharedApplied = true;
            }
        }

        /// <summary>
        ///     Гарантирует наличие рендерера. Обычно его добавляет RequireComponent,
        ///     но при создании мишени из кода компонент может быть ещё не добавлен.
        /// </summary>
        private SpriteRenderer RequireRenderer() {
            if (!_renderer)
                _renderer = GetComponent<SpriteRenderer>() ?? gameObject.AddComponent<SpriteRenderer>();

            return _renderer;
        }

        /// <summary>
        ///     Пытается найти спрайт мишени. Попытка повторяется, пока он не найдётся:
        ///     сразу после входа в Play Mode с отключённым Reload Domain ресурсы
        ///     ещё недоступны, и одна неудачная попытка оставила бы все мишени
        ///     невидимыми.
        /// </summary>
        private static void TryResolveSprite() {
            if (_sharedSprite)
                return;

            if (_resolveAttempts >= SpriteResolveAttempts) {
                if (!_resolveFailureLogged) {
                    _resolveFailureLogged = true;
                    Debug.LogError($"[TargetVisual] Спрайт мишени не найден по пути '{SpriteResourcePath}' " +
                                   "и в подключённых ассетах. Мишени останутся невидимыми.");
                }

                return;
            }

            _resolveAttempts++;

            // Приоритет у внешнего ассета из Asset Store, затем готовый из Resources.
            _sharedSprite = GameAssetsAccess.Current != null ? GameAssetsAccess.Current.targetSprite : null;

            if (!_sharedSprite)
                _sharedSprite = Resources.Load<Sprite>(SpriteResourcePath);

            if (_sharedSprite) {
                _sharedApplied = false;
                return;
            }

            if (_resolveAttempts >= SpriteResolveAttempts) {
                _resolveFailureLogged = true;
                Debug.LogError($"[TargetVisual] Спрайт мишени не найден по пути '{SpriteResourcePath}' " +
                               "и в подключённых ассетах. Мишени останутся невидимыми.");
            }
        }

        /// <summary>
        ///     Назначает мишени текущий спрайт. Запасной картинки нет: если файл
        ///     не загрузился, мишень остаётся без изображения, а LateUpdate
        ///     повторяет попытку.
        /// </summary>
        private void ApplySprite() {
            TryResolveSprite();

            SpriteRenderer renderer = RequireRenderer();
            renderer.sprite = _sharedSprite;
            renderer.color = ComposedColor;
        }

        /// <summary>
        ///     Итоговый цвет. Спрайт может догрузиться позже приглушения,
        ///     поэтому и он собирает цвет отсюда, а не берёт исходный.
        /// </summary>
        private Color ComposedColor => Theme.WithAlpha(_baseColor, _baseColor.a * _fade * _queueAlpha);

        private void ApplyColor() {
            SpriteRenderer renderer = Renderer;
            if (renderer)
                renderer.color = ComposedColor;
        }

        /// <summary>
        ///     Задаёт цвет мишени. Контраст колец задаётся самим спрайтом, а не эмиссией:
        ///     у шейдера спрайтов свойства эмиссии нет, а на материалах, где оно есть,
        ///     свечение заливало бы кольца одним цветом.
        /// </summary>
        public void Apply(Color targetColor) {
            _baseColor = targetColor;
            ApplySprite();
        }

        public void SetFade(float fade) {
            _fade = Mathf.Clamp01(fade);
            ApplyColor();
        }

        /// <summary>
        ///     Яркость по месту в очереди «по порядку»: 0 — мишень можно поражать,
        ///     дальше — сколько мишеней стоит перед ней.
        /// </summary>
        public void SetQueuePosition(int position) {
            _queueAlpha = position <= 0 ? 1f : position == 1 ? UpNextAlpha : QueuedAlpha;
            ApplyColor();
        }

        public void PlayHit() {
            PlayAnimation(HitAnimation);
        }

        public void PlayExpire() {
            PlayAnimation(ExpireAnimation);
        }

        public void PlayAppear() {
            SetFade(1f);
        }

        private void PlayAnimation(Func<IEnumerator> animation) {
            if (!gameObject.activeInHierarchy)
                return;

            if (_animation != null)
                StopCoroutine(_animation);

            _animation = StartCoroutine(animation());
        }

        private IEnumerator HitAnimation() {
            float elapsed = 0f;
            Color start = Renderer.color;

            // Анимация — множитель к текущему масштабу, а не новый масштаб:
            // иначе мишень на время удара раздувается до размера спрайта
            // и попадание выглядит рывком размера на мелких уровнях.
            Vector3 baseScale = transform.localScale;

            while (elapsed < HitAnimationDuration) {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / HitAnimationDuration);

                transform.localScale = baseScale * (1f + Mathf.Sin(progress * Mathf.PI) * 0.35f);

                Color color = Color.Lerp(start, Theme.WithAlpha(Theme.White, start.a), 1f - progress);
                Renderer.color = color;

                yield return null;
            }

            _animation = null;
            Destroy(gameObject);
        }

        private IEnumerator ExpireAnimation() {
            float elapsed = 0f;
            const float duration = 0.1f;
            Color start = Renderer.color;
            Vector3 baseScale = transform.localScale;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                transform.localScale = baseScale * (1f - progress);

                Color color = start;
                color.a = start.a * (1f - progress);
                Renderer.color = color;

                yield return null;
            }

            _animation = null;
            Destroy(gameObject);
        }
    }
}