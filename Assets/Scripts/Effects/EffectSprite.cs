using System.Collections;
using UnityEngine;

namespace AimTrainer.Effects
{
    /// <summary>
    /// Короткая визуальная вспышка в точке попадания или промаха (раздел 15 ТЗ).
    /// Экземпляры берутся из пула, поэтому выделение памяти в бою не происходит.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class EffectSprite : MonoBehaviour
    {
        [SerializeField] private float duration = 0.22f;
        [SerializeField] private float startScale = 0.4f;
        [SerializeField] private float endScale = 1.6f;

        private SpriteRenderer _renderer;
        private Coroutine _routine;

        public void Play(Vector3 position, Color color, float scale, System.Action<EffectSprite> onFinished)
        {
            transform.position = position;
            transform.localScale = Vector3.one * scale;

            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();

            _renderer.color = color;
            _renderer.enabled = true;

            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(Animate(onFinished));
        }

        public void Recycle()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (_renderer != null)
                _renderer.enabled = false;

            gameObject.SetActive(false);
        }

        private IEnumerator Animate(System.Action<EffectSprite> onFinished)
        {
            float elapsed = 0f;
            Color startColor = _renderer.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                float scale = Mathf.Lerp(startScale, endScale, progress);
                transform.localScale = Vector3.one * scale;

                Color color = startColor;
                color.a = startColor.a * (1f - progress);
                _renderer.color = color;

                yield return null;
            }

            _routine = null;
            onFinished?.Invoke(this);
        }
    }
}