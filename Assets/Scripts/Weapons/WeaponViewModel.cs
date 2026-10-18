using System.Collections.Generic;
using AimTrainer.Data;
using UnityEngine;

namespace AimTrainer.Weapons {
    /// <summary>
    ///     Модель оружия перед камерой. Показывает переданный префаб, держит его
    ///     в кадре, отдаёт назад при выстреле и воспроизводит вспышку у дула.
    ///     Модели разных исходных файлов приводятся к общему видимому размеру,
    ///     поэтому пистолет и снайперская винтовка выглядят соразмерно.
    /// </summary>
    public sealed class WeaponViewModel : MonoBehaviour {
        /// <summary>Наибольший габарит модели в метрах.</summary>
        private const float TargetSize = 0.42f;

        private const int FlashPoolSize = 4;
        private const float FlashDuration = 0.045f;
        private const float ReloadDrop = 0.12f;

        [SerializeField] private Camera viewCamera;

        private readonly List<Transform> _flashes = new List<Transform>();
        private GameObject _flashPrefab;
        private float _flashTimer;

        private Transform _holder;
        private bool _isReloading;
        private float _kick;
        private float _kickback;
        private Transform _model;
        private float _modelLength;
        private Transform _muzzle;
        private float _reloadAmount;

        private Vector3 _restPosition;

        private void Awake() {
            viewCamera ??= GetComponent<Camera>() ?? Camera.main;

            GameObject holder = new GameObject("WeaponHolder");
            _holder = holder.transform;
            _holder.SetParent(viewCamera != null ? viewCamera.transform : transform, false);
        }

        private void Update() {
            if (_model == null)
                return;

            _kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime * 4f);
            _reloadAmount = Mathf.MoveTowards(_reloadAmount, _isReloading ? 1f : 0f, Time.deltaTime * 5f);

            _model.localPosition = _restPosition
                                   - _model.forward * (_kick * _modelLength)
                                   + Vector3.down * (_reloadAmount * ReloadDrop);

            UpdateFlash();
        }

        //Показ модели
        /// <summary>Показывает модель оружия. Смена мгновенная: между попытками это незаметно.</summary>
        public void Show(WeaponDefinition weapon) {
            ClearModel();

            _flashPrefab = weapon != null ? weapon.muzzleFlashPrefab : null;

            if (weapon == null || weapon.viewPrefab == null)
                return;

            GameObject instance = Instantiate(weapon.viewPrefab, _holder);
            instance.name = $"{weapon.id}_view";
            _model = instance.transform;

            // У модели в руках не должно быть физики: коллайдер перед камерой
            // перехватил бы луч и превращал каждый выстрел в промах.
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                Destroy(collider.gameObject);

            _modelLength = FitModel(weapon);
            _restPosition = _model.localPosition;

            _kick = 0f;
            _reloadAmount = 0f;
            _isReloading = false;
            _kickback = weapon.viewKickback;

            CreateMuzzlePoint();
        }

        /// <summary>Скрывает модель, не уничтожая её.</summary>
        public void Hide() {
            _holder.gameObject.SetActive(false);
        }

        public void Unhide() {
            _holder.gameObject.SetActive(true);
        }

        private void ClearModel() {
            if (_holder == null)
                return;

            for (int i = _holder.childCount - 1; i >= 0; i--)
                Destroy(_holder.GetChild(i).gameObject);

            _model = null;
            _muzzle = null;
        }

        /// <summary>
        ///     Приводит модель к общему размеру и ставит её в заданную позицию.
        ///     Возвращает длину модели для расчёта отдачи.
        /// </summary>
        private float FitModel(WeaponDefinition weapon) {
            _model.localPosition = Vector3.zero;
            _model.localRotation = Quaternion.identity;
            _model.localScale = Vector3.one;

            float longest = LongestSide(MeasureBounds(_model));
            if (longest > 0.0001f)
                _model.localScale = Vector3.one * (TargetSize / longest * weapon.viewScale);

            Bounds bounds = MeasureBounds(_model);

            // Смещение задаётся относительно центра модели, а не её края,
            // иначе при смене оружия оно «прыгало» бы в кадре. viewPosition
            // задан относительно камеры, и bounds теперь тоже в её системе.
            _model.localPosition = weapon.viewPosition - bounds.center;
            _model.localRotation = Quaternion.Euler(weapon.viewRotation);

            return LongestSide(bounds);
        }

        private void CreateMuzzlePoint() {
            GameObject point = new GameObject("MuzzlePoint");
            _muzzle = point.transform;
            _muzzle.SetParent(_model, false);

            // Направление переводится в систему родителя: forward модели задан в мире,
            // а localPosition живёт в её локальных координатах, иначе вспышка встаёт
            // позади ствола, стоит только игроку развернуться.
            Vector3 forward = _model.InverseTransformDirection(_model.forward);
            _muzzle.localPosition = forward * (_modelLength * 0.5f);
        }

        /// <summary>
        ///     Габариты модели в системе координат камеры.
        ///     Renderer.bounds отдаёт мировые границы, а модель позиционируется
        ///     относительно камеры, поэтому в мир нельзя подставлять: иначе оружие
        ///     уезжает на позицию игрока — и на метр вниз, и на двадцать метров назад.
        ///     Точки переводятся по одной, а не готовым AABB: у повёрнутой модели
        ///     мировой AABB заметно больше собственных габаритов и масштаб поехал бы.
        /// </summary>
        private Bounds MeasureBounds(Transform model) {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0)
                return new Bounds(Vector3.zero, Vector3.one);

            Bounds bounds = default;

            for (int i = 0; i < renderers.Length; i++) {
                Bounds world = renderers[i].bounds;
                bounds.Encapsulate(_holder.InverseTransformPoint(world.min));
                bounds.Encapsulate(_holder.InverseTransformPoint(world.max));
            }

            return bounds;
        }

        private static float LongestSide(Bounds bounds) {
            return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        }

        // ─── Реакции на стрельбу и перезарядку ────────────────────

        /// <summary>Отдача назад и короткая вспышка у дула.</summary>
        public void PlayShot() {
            _kick = _kickback;
            PlayFlash();
        }

        public void PlayReload() {
            _isReloading = true;
        }

        public void StopReload() {
            _isReloading = false;
        }

        // ─── Вспышка ──────────────────────────────────────────────

        private void PlayFlash() {
            if (_muzzle == null || _flashPrefab == null)
                return;

            Transform flash = RentFlash();
            if (flash == null)
                return;

            flash.gameObject.SetActive(true);
            flash.localPosition = Vector3.zero;
            flash.localRotation = Random.rotation;
            flash.localScale = Vector3.one * Random.Range(0.08f, 0.12f);

            _flashTimer = FlashDuration;
        }

        private Transform RentFlash() {
            foreach (Transform flash in _flashes) {
                if (!flash.gameObject.activeSelf)
                    return flash;
            }

            if (_flashes.Count >= FlashPoolSize)
                return _flashes[0];

            GameObject instance = Instantiate(_flashPrefab, _muzzle);
            instance.name = "MuzzleFlash";
            _flashes.Add(instance.transform);
            return instance.transform;
        }

        private void UpdateFlash() {
            if (_flashTimer <= 0f)
                return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer > 0f)
                return;

            foreach (Transform flash in _flashes)
                flash.gameObject.SetActive(false);
        }
    }
}