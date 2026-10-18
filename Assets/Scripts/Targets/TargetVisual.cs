using AimTrainer.Core;
using System;
using System.Collections;
using AimTrainer.Data;
using UnityEngine;

namespace AimTrainer.Targets {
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

        private static Sprite _sharedSprite;
        private static Sprite _fallbackSprite;
        private static bool _sharedApplied;

        private Coroutine _animation;
        private Color _baseColor = Theme.White;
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
        ///     если вместо сгенерированной мишени подставилась запасная,
        ///     кольца пропадают и мишень выглядит однотонным кругом.
        /// </summary>
        public static string ActiveSpriteName {
            get {
                TryResolveSprite();
                return _sharedSprite != null ? _sharedSprite.name : "(не загружен)";
            }
        }

        /// <summary>
        ///     Половина ширины нарисованной мишени в единицах, пока масштаб равен единице.
        ///     Нужна, чтобы размер из уровня задавал и картинку, и хитбокс: у разных
        ///     спрайтов он разный, и зашивать константу в логику спавна нельзя.
        /// </summary>
        public float BaseRadius {
            get {
                Sprite sprite = Renderer != null ? Renderer.sprite : null;
                return sprite != null ? sprite.bounds.extents.x : FallbackRadius;
            }
        }

        /// <summary>Радиус запасной мишени: 128 пикселей при 100 PPU.</summary>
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
        ///     запасными — ровным кругом без колец.
        /// </summary>
        private static void TryResolveSprite() {
            if (_sharedSprite)
                return;

            // Приоритет у внешнего ассета из Asset Store, затем сгенерированный.
            _sharedSprite = GameAssetsAccess.Current != null ? GameAssetsAccess.Current.targetSprite : null;

            if (!_sharedSprite)
                _sharedSprite = Resources.Load<Sprite>(SpriteResourcePath);

            if (_sharedSprite)
                _sharedApplied = false;
        }

        /// <summary>Назначает мишени текущий спрайт, при неудаче — запасной.</summary>
        private void ApplySprite() {
            TryResolveSprite();

            SpriteRenderer renderer = RequireRenderer();
            renderer.sprite = _sharedSprite ? _sharedSprite : FallbackSprite();
            renderer.color = _baseColor;
        }

        /// <summary>
        ///     Запасная мишень рисуется с теми же кольцами, что и основной спрайт,
        ///     и создаётся один раз: иначе на каждый спавн выделялась бы новая текстура.
        /// </summary>
        private static Sprite FallbackSprite() {
            return _fallbackSprite ??= CreateFallbackSprite();
        }

        private static Sprite CreateFallbackSprite() {
            const int size = 128;

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    if (distance > 1f) {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float shade = RingShade(distance);
                    float alpha = Mathf.Clamp01((1f - distance) * size * 0.12f);
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Чередование светлых и тёмных колец от центра к краю.</summary>
        private static float RingShade(float distance) {
            float[] edges = {
                0.16f, 0.30f, 0.44f, 0.58f, 0.72f, 0.86f, 1f
            };

            for (int i = 0; i < edges.Length; i++) {
                if (distance < edges[i])
                    return i % 2 == 0 ? 1f : 0.15f;
            }

            return 1f;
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
            SpriteRenderer renderer = Renderer;
            if (renderer == null)
                return;

            Color color = _baseColor;
            color.a = _baseColor.a * Mathf.Clamp01(fade);
            renderer.color = color;
        }

        /// <summary>Приглушённый вид мишени, которую пока поражать рано.</summary>
        public void SetLocked(bool locked) {
            Color color = _baseColor;
            color.a = _baseColor.a * (locked ? 0.45f : 1f);

            SpriteRenderer renderer = Renderer;
            if (renderer != null)
                renderer.color = color;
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