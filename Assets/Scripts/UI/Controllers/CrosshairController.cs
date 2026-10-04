using AimTrainer.Core;
using AimTrainer.Progress;
using AimTrainer.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers
{
    /// <summary>
    /// Прицел в центре экрана (раздел 13 ТЗ).
    /// Реагирует на выстрел, показывает заряд патрона и автоматически
    /// скрывается, когда поверх игры открыт интерфейс.
    /// </summary>
    public sealed class CrosshairController : MonoBehaviour
    {
        [SerializeField] private LevelManager level;
        [SerializeField] private RectTransform crosshair;
        [SerializeField] private Image[] segments;

        [Header("Реакция на выстрел")]
        [SerializeField] private float kickAmount = 14f;
        [SerializeField] private float kickRecovery = 9f;

        private float _kick;
        private float _baseScale = 1f;

        private void Awake()
        {
            _baseScale = ProgressManager.CrosshairScale;

            if (crosshair != null)
                crosshair.localScale = Vector3.one * _baseScale;
        }

        private void OnEnable()
        {
            // Ссылка на оружие валидна сразу: это компонент той же сцены,
            // поэтому подписка не зависит от порядка запуска менеджеров.
            if (level?.Weapon != null)
                level.Weapon.ShotFired += OnShotFired;
        }

        private void OnDisable()
        {
            if (level?.Weapon != null)
                level.Weapon.ShotFired -= OnShotFired;
        }

        private void OnShotFired() => _kick = Mathf.Min(_kick + kickAmount, kickAmount * 4f);

        private void Update()
        {
            if (crosshair == null)
                return;

            _kick = Mathf.MoveTowards(_kick, 0f, kickRecovery * Time.deltaTime);

            float scale = _baseScale * (1f + _kick * 0.05f);
            crosshair.localScale = Vector3.one * scale;

            UpdateColor();
        }

        /// <summary>Прицел тускнеет, когда патроны закончились.</summary>
        private void UpdateColor()
        {
            if (segments == null || segments.Length == 0 || level?.Weapon == null)
                return;

            WeaponController weapon = level.Weapon;
            Color color = weapon.IsOutOfAmmo ? UiTheme.Negative : UiTheme.TextMain;

            foreach (Image segment in segments)
            {
                if (segment != null)
                    segment.color = color;
            }
        }

        public void SetVisible(bool visible)
        {
            if (crosshair != null)
                crosshair.gameObject.SetActive(visible);
        }
    }
}