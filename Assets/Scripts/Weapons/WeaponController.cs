using System;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Targets;
using AimTrainer.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
using UnityEngine.InputSystem;


namespace AimTrainer.Weapons {
    /// <summary>
    ///     Стрельба, боезапас и попадания.
    ///     Не знает об очках и уровне: сообщает о событиях, на которые подписан
    ///     менеджер уровня. Ввод читается через новую систему Input System.
    /// </summary>
    public sealed class WeaponController : MonoBehaviour {
        private const float Range = 200f;
        private const float BloomRecoveryPerSecond = 9f;

        /// <summary>Служебное значение неограниченного боезапаса.</summary>
        private const int UnlimitedShots = int.MaxValue;

        [SerializeField] private Camera aimCamera;
        private float _bloom;

        private float _cooldown;
        private int _magazineSize = 12;
        private float _reloadTimer;
        private UpgradeModifiers _upgrades = UpgradeModifiers.None;

        private WeaponEntity Weapon { get; set; }

        public int AmmoInMagazine { get; private set; }
        public bool IsAiming { get; private set; }
        public bool HasScope => Weapon != null && Weapon.hasScope;

        public int MagazineSize => Mathf.Max(1, _magazineSize);
        public bool IsReloading { get; private set; }

        /// <summary>Остаток боезапаса уровня.</summary>
        public int ShotsRemaining { get; private set; }

        /// <summary>Уровень не ограничивает количество выстрелов.</summary>
        public bool HasUnlimitedShots => ShotsRemaining == UnlimitedShots;

        public bool IsOutOfAmmo => AmmoInMagazine <= 0 && ShotsRemaining <= 0;

        public float ReloadProgress => IsReloading
            ? Mathf.Clamp01(1f - _reloadTimer / Mathf.Max(0.01f, ReloadDuration))
            : 1f;

        private float ReloadDuration => _upgrades.ReloadFor(Weapon != null ? Weapon.reloadTime : 1f);

        private float MaxSpread => (Weapon != null ? Weapon.spreadDegrees : 0f) * _upgrades.SpreadMultiplier;

        private void Awake() {
            if (aimCamera == null)
                aimCamera = Camera.main;
        }

        private void Update() {
            Mouse mouse = Mouse.current;
            
            if (!Weapon)
                return;


            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            _bloom = Mathf.Max(0f, _bloom - BloomRecoveryPerSecond * Time.deltaTime);
            UpdateReload();

            HandleFiringInput();
            
            if (IsAiming && mouse.rightButton.wasPressedThisFrame) {
                IsAiming = false;
                return;
            }

            if (!IsAiming && mouse.rightButton.wasPressedThisFrame) {
                IsAiming = true;
            }
        }

        public event Action ShotFired;
        /// <summary>Попадание: мишень, точка и удаление от центра в долях радиуса.</summary>
        public event Action<Target, Vector3, float> TargetHit;
        public event Action<Vector3> Missed;
        public event Action AmmoChanged;
        public event Action ReloadStarted;
        public event Action ReloadFinished;
        public event Action<float> RecoilRequested;

        /// <summary>Настраивает оружие на новую попытку.</summary>
        public void Configure(WeaponEntity weapon, UpgradeModifiers upgrades, int shotLimit) {
            Weapon = weapon;
            _upgrades = upgrades;

            if (weapon == null) {
                AmmoChanged?.Invoke();
                return;
            }

            _magazineSize = upgrades.MagazineFor(weapon.magazineSize);
            AmmoInMagazine = MagazineSize;

            // Лимит выстрелов задаётся уровнем. Ноль означает неограниченный запас.
            ShotsRemaining = shotLimit > 0 ? shotLimit : UnlimitedShots;
            _cooldown = 0f;
            _bloom = 0f;
            IsReloading = false;
            _reloadTimer = 0f;

            AmmoChanged?.Invoke();
        }

        public void SetCamera(Camera camera) {
            aimCamera = camera;
        }

        private void HandleFiringInput() {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                TryReload();

            if (Mouse.current == null)
                return;

            bool trigger = Weapon.automatic
                ? Mouse.current.leftButton.isPressed
                : Mouse.current.leftButton.wasPressedThisFrame;

            if (trigger)
                TryFire();
        }

        /// <summary>
        ///     Выстрел, если оружие готово. Возвращает false, когда стрелять нельзя:
        ///     магазин пуст, идёт перезарядка или закончились патроны уровня.
        /// </summary>
        public bool TryFire() {
            if (!CanFire())
                return false;

            Fire();
            return true;
        }

        public bool CanFire() {
            // Time.timeScale равен нулю на паузе: стрелять на паузе нельзя.
            return Weapon
                   && Time.timeScale > 0.01f
                   && !IsReloading
                   && _cooldown <= 0f
                   && AmmoInMagazine > 0
                   && ShotsRemaining > 0;
        }

        private void Fire() {
            if (AmmoInMagazine <= 0 || ShotsRemaining <= 0) {
                TryReload();
                return;
            }

            AmmoInMagazine--;
            ShotsRemaining--;

            _cooldown = Weapon.fireInterval;
            AddBloom();

            ShotFired?.Invoke();
            RecoilRequested?.Invoke(Weapon.recoilDegrees);
            AmmoChanged?.Invoke();

            SpreadRays();

            if (AmmoInMagazine <= 0 && !IsOutOfAmmo)
                TryReload();
        }

        /// <summary>Пускает по одному лучу на каждый поражающий элемент.</summary>
        private void SpreadRays() {
            int pellets = Mathf.Max(1, Weapon.pellets);

            for (int i = 0; i < pellets; i++) {
                Vector3 origin = aimCamera ? aimCamera.transform.position : transform.position;
                Vector3 direction = ComputeDirection(ref origin);

                Vector3 point = origin + direction * Range;

                if (Physics.Raycast(origin, direction, out RaycastHit hit, Range)) {
                    point = hit.point;
                    Target target = hit.collider.GetComponentInParent<Target>();

                    if (target && target.TryHit()) {
                        TargetHit?.Invoke(target, hit.point, target.CenterOffset(new Ray(origin, direction)));
                        continue;
                    }
                }

                Missed?.Invoke(point);
            }
        }

        private Vector3 ComputeDirection(ref Vector3 origin) {
            // При захваченном курсоре луч идёт по центру экрана, иначе — по
            // реальному положению указателя мыши. Проверяется и видимость:
            // в headless-прогоне захват курсора невозможен, lockState остаётся
            // None, и без этой проверки выстрел уходил в точку (0,0) мимо цели.
            if (aimCamera != null && Cursor.visible &&
                Cursor.lockState != CursorLockMode.Locked && Mouse.current != null) {
                Ray pointerRay = aimCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                origin = pointerRay.origin;
                return pointerRay.direction;
            }

            Vector3 forward = aimCamera != null ? aimCamera.transform.forward : transform.forward;
            float halfAngle = (MaxSpread + _bloom) * 0.5f;

            return halfAngle <= 0.001f ? forward : ApplySpread(forward, halfAngle);
        }

        /// <summary>Отклоняет направление на случайный угол внутри конуса разброса.</summary>
        private static Vector3 ApplySpread(Vector3 direction, float halfAngleDegrees) {
            Vector2 disk = Random.insideUnitCircle * Mathf.Tan(halfAngleDegrees * Mathf.Deg2Rad);
            return Quaternion.LookRotation(new Vector3(disk.x, disk.y, 1f).normalized) * direction;
        }

        /// <summary>Серия выстрелов в короткий срок временно увеличивает разброс.</summary>
        private void AddBloom() {
            float step = Weapon.spreadDegrees * Weapon.crosshairSpread * 20f;
            _bloom = Mathf.Min(_bloom + step, MaxSpread * 1.5f);
        }

        public bool TryReload() {
            if (IsReloading || !Weapon)
                return false;

            if (AmmoInMagazine >= MagazineSize || ShotsRemaining <= 0)
                return false;

            IsReloading = true;
            _reloadTimer = ReloadDuration;
            ReloadStarted?.Invoke();
            return true;
        }

        private void UpdateReload() {
            if (!IsReloading)
                return;

            _reloadTimer -= Time.deltaTime;
            if (_reloadTimer > 0f)
                return;

            IsReloading = false;
            CompleteReload();
            ReloadFinished?.Invoke();
        }

        private void CompleteReload() {
            int capacity = MagazineSize - AmmoInMagazine;
            int loaded = Mathf.Max(0, Mathf.Min(capacity, ShotsRemaining));

            AmmoInMagazine += loaded;
            ShotsRemaining -= loaded;

            AmmoChanged?.Invoke();
        }
    }
}