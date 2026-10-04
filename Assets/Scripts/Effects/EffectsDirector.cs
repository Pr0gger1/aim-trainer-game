using System.Collections.Generic;
using AimTrainer.Data;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AimTrainer.Effects {
    /// <summary>
    ///     Единая точка показа визуальных эффектов (раздел 15 ТЗ).
    ///     Владеет пулами вспышек и всплывающих надписей, поэтому вызывающий
    ///     код работает с ними синхронно и без выделений.
    /// </summary>
    public sealed class EffectsDirector : MonoBehaviour {
        private const string SparkSpritePath = "Sprites/Spark";
        private const string SparkTexturePath = "Sprites/SparkTexture";
        private const string FontResourcePath = "Fonts & Materials/LiberationSans SDF";

        private static readonly Color HitColor = new Color(1f, 0.55f, 0.18f, 0.95f);
        private static readonly Color CriticalColor = new Color(1f, 0.85f, 0.35f, 1f);
        private static readonly Color MissColor = new Color(0.55f, 0.6f, 0.7f, 0.7f);
        private static readonly Color ScoreColor = new Color(0.96f, 0.97f, 1f, 1f);

        [SerializeField] [Min(1)] private int spritePoolSize = 24;
        [SerializeField] [Min(1)] private int labelPoolSize = 16;
        private readonly Stack<FloatingLabel> _freeLabels = new Stack<FloatingLabel>();

        private readonly Stack<EffectSprite> _freeSprites = new Stack<EffectSprite>();
        private TMP_FontAsset _font;
        private bool _initialized;
        private Sprite _particleSprite;

        private Transform _root;
        private Sprite _sparkSprite;

        private void Awake() {
            EnsureInitialized();
        }

        private void EnsureInitialized() {
            if (_initialized)
                return;

            _initialized = true;

            _sparkSprite = Resources.Load<Sprite>(SparkSpritePath);

            // Внешняя текстура частицы из Asset Store заменяет сгенерированную.
            // Для неё нужен спрайт: у SpriteRenderer нет отдельного поля для текстуры.
            Texture2D particle = GameAssetsAccess.ParticleOrFallback(Resources.Load<Texture2D>(SparkTexturePath));

            if (particle != null)
                _particleSprite = Sprite.Create(particle, new Rect(0f, 0f, particle.width, particle.height),
                    new Vector2(0.5f, 0.5f), 100f);
            _font = Resources.Load<TMP_FontAsset>(FontResourcePath);
            _root = new GameObject("Effects").transform;
            _root.SetParent(transform, false);

            for (int i = 0; i < spritePoolSize; i++)
                _freeSprites.Push(CreateSprite());

            for (int i = 0; i < labelPoolSize; i++)
                _freeLabels.Push(CreateLabel());
        }

        /// <summary>Вспышка в точке попадания.</summary>
        public void ShowHit(Vector3 position, bool critical) {
            EnsureInitialized();

            if (_freeSprites.Count == 0)
                return;

            EffectSprite sprite = _freeSprites.Pop();
            sprite.gameObject.SetActive(true);
            sprite.Play(position, critical ? CriticalColor : HitColor, critical ? 1.5f : 1f, ReleaseSprite);
        }

        /// <summary>Всплывающие очки над поражённой мишенью.</summary>
        public void ShowScore(Vector3 position, int points, bool critical) {
            EnsureInitialized();

            if (_freeLabels.Count == 0 || points <= 0)
                return;

            FloatingLabel label = _freeLabels.Pop();
            label.gameObject.SetActive(true);

            Vector3 offset = new Vector3(Random.Range(-0.15f, 0.15f), 0.25f, 0f);
            label.Play(position, offset, $"+{points}", critical ? CriticalColor : ScoreColor, ReleaseLabel);
        }

        /// <summary>Серый маркер промаха.</summary>
        public void ShowMiss(Vector3 position) {
            EnsureInitialized();

            if (_freeSprites.Count == 0)
                return;

            EffectSprite sprite = _freeSprites.Pop();
            sprite.gameObject.SetActive(true);
            sprite.Play(position, MissColor, 0.7f, ReleaseSprite);
        }

        private void ReleaseSprite(EffectSprite sprite) {
            sprite.Recycle();
            _freeSprites.Push(sprite);
        }

        private void ReleaseLabel(FloatingLabel label) {
            label.Recycle();
            _freeLabels.Push(label);
        }

        private EffectSprite CreateSprite() {
            GameObject host = new GameObject("HitFlash");
            host.transform.SetParent(_root, false);
            host.SetActive(false);

            // EffectSprite требует SpriteRenderer через RequireComponent,
            // поэтому компонент уже есть и AddComponent вернул бы null.
            EffectSprite sprite = host.AddComponent<EffectSprite>();
            SpriteRenderer renderer = host.GetComponent<SpriteRenderer>();

            renderer.sprite = _particleSprite != null ? _particleSprite : _sparkSprite;
            renderer.sortingOrder = 5;

            return sprite;
        }

        private FloatingLabel CreateLabel() {
            GameObject host = new GameObject("ScorePopup");
            host.transform.SetParent(_root, false);
            host.SetActive(false);

            TextMeshPro label = host.AddComponent<TextMeshPro>();
            label.font = _font;
            label.fontSize = 3.2f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.sortingOrder = 6;

            return host.AddComponent<FloatingLabel>();
        }
    }
}