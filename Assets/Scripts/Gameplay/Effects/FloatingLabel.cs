using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace AimTrainer.Gameplay.Effects {
    /// <summary>
    ///     Всплывающее значение очков в точке попадания.
    ///     Текст поднимается вверх и растворяется, не перекрывая прицел.
    /// </summary>
    public sealed class FloatingLabel : MonoBehaviour {
        [SerializeField] private float riseDistance = 0.7f;
        [SerializeField] private float duration = 0.65f;

        private TextMeshPro _label;
        private Coroutine _routine;

        public void Play(Vector3 position, Vector3 offset, string text, Color color, Action<FloatingLabel> onFinished) {
            transform.position = position + offset;
            transform.localScale = Vector3.one;

            if (!_label)
                _label = GetComponent<TextMeshPro>();

            _label.text = text;
            _label.color = color;
            _label.enabled = true;
            _label.transform.rotation = Quaternion.Euler(180f, 0, 180f);

            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(Animate(onFinished));
        }

        public void Recycle() {
            if (_routine != null) {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (_label)
                _label.enabled = false;

            gameObject.SetActive(false);
        }

        private IEnumerator Animate(Action<FloatingLabel> onFinished) {
            Vector3 start = transform.position;
            Color startColor = _label.color;
            float elapsed = 0f;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                transform.position = start + Vector3.up * (riseDistance * EaseOut(progress));

                Color color = startColor;
                color.a = startColor.a * (1f - progress * progress);
                _label.color = color;

                // Начало появления: короткий масштабный «удар».
                float pop = 1f + Mathf.Sin(Mathf.Clamp01(progress / 0.25f) * Mathf.PI) * 0.35f;
                transform.localScale = Vector3.one * pop;

                yield return null;
            }

            _routine = null;
            onFinished?.Invoke(this);
        }

        private static float EaseOut(float t) {
            return 1f - (1f - t) * (1f - t);
        }
    }
}