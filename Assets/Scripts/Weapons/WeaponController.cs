using System;
using Random = UnityEngine.Random;
using AimTrainer.Data;
using AimTrainer.Targets;
using AimTrainer.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AimTrainer.Weapons
{
    /// <summary>
    /// Стрельба, боезапас и попадания (разделы 6 и 7 ТЗ).
    /// Не знает об очках и уровне: сообщает о событиях, на которые подписан
    /// менеджер уровня. Ввод читается через новую систему Input System.
    /// </summary>
    public sealed class WeaponController : MonoBehaviour
    {
        private const float Range = 200f;
        private const float BloomRecoveryPerSecond = 9f;

        /// <summary>Служебное значение неограниченного боезапаса.</summary>
        private const int UnlimitedShots = int.MaxValue;

        [SerializeField] private Camera aimCamera;

        private WeaponDefinition _weapon;
        private UpgradeModifiers _upgrades = UpgradeModifiers.None;

        private float _cooldown;
        private int _magazineSize = 12;
        private int _ammoInMagazine;
        private int _shotsRemaining;
        private float _reloadTimer;
        private bool _isReloading;
        private float _bloom;

        public event Action ShotFired;
        public event Action<Target, Vector3> TargetHit;
        public event Action<Vector3> Missed;
        public event Action AmmoChanged;
        public event Action ReloadStarted;
        public event Action ReloadFinished;
        public event Action<float> RecoilRequested;

        public WeaponDefinition Weapon => _weapon;
        public int AmmoInMagazine => _ammoInMagazine;
        public int MagazineSize => Mathf.Max(1, _magazineSize);
        public bool IsReloading => _isReloading;

        /// <summary>Остаток боезапаса уровня.</summary>
        public int ShotsRemaining => _shotsRemaining;

        /// <summary>Уровень не ограничивает количество выстрелов.</summary>
        public bool HasUnlimitedShots => _shotsRemaining == UnlimitedShots;

        public bool IsOutOfAmmo => _ammoInMagazine <= 0 && _shotsRemaining <= 0;

        public float ReloadProgress => _isReloading
            ? Mathf.Clamp01(1f - _reloadTimer / Mathf.Max(0.01f, ReloadDuration))
            : 1f;

        private float ReloadDuration => _upgrades.ReloadFor(_weapon != null ? _weapon.reloadTime : 1f);

        private float MaxSpread => (_weapon != null ? _weapon.spreadDegrees : 0f) * _upgrades.SpreadMultiplier;

        /// <summary>Настраивает оружие на новую попытку.</summary>
        public void Configure(WeaponDefinition weapon, UpgradeModifiers upgrades, int shotLimit)
        {
            _weapon = weapon;
            _upgrades = upgrades;

            if (weapon == null)
            {
                AmmoChanged?.Invoke();
                return;
            }

            _magazineSize = upgrades.MagazineFor(weapon.magazineSize);
            _ammoInMagazine = MagazineSize;

            // Лимит выстрелов задаётся уровнем: ноль означает неограниченный запас.
            _shotsRemaining = shotLimit > 0 ? shotLimit : UnlimitedShots;
            _cooldown = 0f;
            _bloom = 0f;
            _isReloading = false;
            _reloadTimer = 0f;

            AmmoChanged?.Invoke();
        }

        public void SetCamera(Camera camera) => aimCamera = camera;

        private void Awake()
        {
            if (aimCamera == null)
                aimCamera = Camera.main;
        }

        private void Update()
        {
            if (_weapon == null)
                return;

            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            _bloom = Mathf.Max(0f, _bloom - BloomRecoveryPerSecond * Time.deltaTime);
            UpdateReload();

            HandleFiringInput();
        }

        private void HandleFiringInput()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                TryReload();

            if (Mouse.current == null)
                return;

            bool trigger = _weapon.automatic
                ? Mouse.current.leftButton.isPressed
                : Mouse.current.leftButton.wasPressedThisFrame;

            if (trigger)
                TryFire();
        }

        /// <summary>
        /// Выстрел, если оружие готово. Возвращает false, когда стрелять нельзя:
        /// магазин пуст, идёт перезарядка или закончились патроны уровня.
        /// </summary>
        public bool TryFire()
        {
            if (!CanFire())
                return false;

            Fire();
            return true;
        }

        public bool CanFire()
        {
            // Time.timeScale равен нулю на паузе: стрелять на паузе нельзя.
            return _weapon != null
                   && Time.timeScale > 0.01f
                   && !_isReloading
                   && _cooldown <= 0f
                   && _ammoInMagazine > 0
                   && _shotsRemaining > 0;
        }

        private void Fire()
        {
            if (_ammoInMagazine <= 0 || _shotsRemaining <= 0)
            {
                TryReload();
                return;
            }

            _ammoInMagazine--;
            _shotsRemaining--;

            _cooldown = _weapon.fireInterval;
            AddBloom();

            ShotFired?.Invoke();
            RecoilRequested?.Invoke(_weapon.recoilDegrees);
            AmmoChanged?.Invoke();

            SpreadRays();

            if (_ammoInMagazine <= 0 && !IsOutOfAmmo)
                TryReload();
        }

        /// <summary>Пускает по одному лучу на каждый поражающий элемент.</summary>
        private void SpreadRays()
        {
            int pellets = Mathf.Max(1, _weapon.pellets);

            for (int i = 0; i < pellets; i++)
            {
                Vector3 origin = aimCamera != null ? aimCamera.transform.position : transform.position;
                Vector3 direction = ComputeDirection(ref origin);

                Vector3 point = origin + direction * Range;

                if (Physics.Raycast(origin, direction, out RaycastHit hit, Range))
                {
                    point = hit.point;
                    var target = hit.collider.GetComponentInParent<Target>();

                    if (target != null && target.TryHit())
                    {
                        TargetHit?.Invoke(target, hit.point);
                        continue;
                    }
                }

                Missed?.Invoke(point);
            }
        }

        private Vector3 ComputeDirection(ref Vector3 origin)
        {
            // При захваченном курсоре луч идёт по центру экрана,
            // иначе — по реальному положению указателя мыши.
            if (aimCamera != null && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null)
            {
                Ray pointerRay = aimCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                origin = pointerRay.origin;
                return pointerRay.direction;
            }

            Vector3 forward = aimCamera != null ? aimCamera.transform.forward : transform.forward;
            float halfAngle = (MaxSpread + _bloom) * 0.5f;

            return halfAngle <= 0.001f ? forward : ApplySpread(forward, halfAngle);
        }

        /// <summary>Отклоняет направление на случайный угол внутри конуса разброса.</summary>
        private static Vector3 ApplySpread(Vector3 direction, float halfAngleDegrees)
        {
            Vector2 disk = Random.insideUnitCircle * Mathf.Tan(halfAngleDegrees * Mathf.Deg2Rad);
            return Quaternion.LookRotation(new Vector3(disk.x, disk.y, 1f).normalized) * direction;
        }

        /// <summary>Серия выстрелов в короткий срок временно увеличивает разброс.</summary>
        private void AddBloom()
        {
            float step = _weapon.spreadDegrees * _weapon.crosshairSpread * 20f;
            _bloom = Mathf.Min(_bloom + step, MaxSpread * 1.5f);
        }

        public bool TryReload()
        {
            if (_isReloading || _weapon == null)
                return false;

            if (_ammoInMagazine >= MagazineSize || _shotsRemaining <= 0)
                return false;

            _isReloading = true;
            _reloadTimer = ReloadDuration;
            ReloadStarted?.Invoke();
            return true;
        }

        private void UpdateReload()
        {
            if (!_isReloading)
                return;

            _reloadTimer -= Time.deltaTime;
            if (_reloadTimer > 0f)
                return;

            _isReloading = false;
            CompleteReload();
            ReloadFinished?.Invoke();
        }

        private void CompleteReload()
        {
            int capacity = MagazineSize - _ammoInMagazine;
            int loaded = Mathf.Max(0, Mathf.Min(capacity, _shotsRemaining));

            _ammoInMagazine += loaded;
            _shotsRemaining -= loaded;

            AmmoChanged?.Invoke();
        }
    }
}