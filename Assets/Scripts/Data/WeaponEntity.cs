using System.ComponentModel;
using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data {
    /// <summary>
    ///     Конфигурация типа оружия.
    ///     Хранится как отдельный ScriptableObject, чтобы балансировка не требовала правки кода.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Weapon Definition", fileName = "Weapon_New")]
    public abstract class WeaponEntity : ScriptableObject {
        [Header("Идентификация")] public string id = "weapon";

        public string displayName = Localization.Hud.GenericWeapon;
        [TextArea(2, 4)] public string description;
        [Min(0)] public int order;

        [Tooltip("Сумма очков, необходимая для открытия оружия.")] [Min(0)]
        public int unlockScore;

        public Color tint = Theme.White;

        [Header("Стрельба")] [Tooltip("Интервал между выстрелами в секундах.")] [Min(0.02f)]
        public float fireInterval = 0.3f;

        [Tooltip("Автоматический огонь при удержании кнопки мыши.")]
        public bool automatic;

        [Header("Боезапас")] [Min(1)] public int magazineSize = 12;

        [Min(0.05f)] public float reloadTime = 1.2f;

        [Header("Разброс")] [Range(0f, 15f)] public float spreadDegrees = 0.5f;
        
        [Min(1)] [Tooltip("Количество пуль при выстреле")] public int pellets = 1;
        [Range(0f, 6f)] public float recoilDegrees = 1f;

        [Header("Очки")] [Range(0.1f, 3f)] public float scoreMultiplier = 1f;

        [Header("Отдача")] [Range(0f, 0.4f)] public float crosshairSpread = 0.06f;

        [Header("Вид в руках")] [Tooltip("Модель оружия перед камерой. Если объект пустой — оружие не отображается.")]
        public GameObject viewPrefab;

        [Tooltip("Модель вспышки выстрела. Если объект пустой — вспышка не показывается.")]
        public GameObject muzzleFlashPrefab;

        [Tooltip("Положение модели относительно камеры.")]
        public Vector3 viewPosition = new Vector3(0.24f, -0.2f, 0.42f);

        [Tooltip("Поворот модели относительно камеры, градусы.")]
        public Vector3 viewRotation = new Vector3(0f, 180, 0f);

        [Tooltip("Масштаб модели. 1 — размер из файла, приведённый к общему виду.")] [Min(0.01f)]
        public float viewScale = 1f;

        [Tooltip("Насколько модель уезжает назад при выстреле, в долях её длины.")] [Range(0f, 0.3f)]
        public float viewKickback = 0.06f;

        [Header("Имеет прицел")][DefaultValue(false)] public bool hasScope = false;

        /// <summary>Человекочитаемое описание скорострельности для интерфейса.</summary>
        public string FireRateLabel => Localization.F(Localization.Weapon.FireRateValue, $"{1f / Mathf.Max(0.02f, fireInterval):0.0}");

        /// <summary>Человекочитаемое описание разброса для интерфейса.</summary>
        public string SpreadLabel => spreadDegrees <= 0.05f
            ? Localization.T(Localization.Weapon.SpreadMinimal)
            : $"{spreadDegrees:0.0}°";
    }
}