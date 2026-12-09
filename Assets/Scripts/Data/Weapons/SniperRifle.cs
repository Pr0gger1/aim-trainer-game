using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data.Weapons {
    /// <summary>
    ///     Снайперская винтовка: почти нулевой разброс и наибольший множитель
    ///     очков, но медленный темп, маленький магазин и долгая перезарядка.
    /// </summary>
    /// <remarks>Почему значения задаются в конструкторе — см. <see cref="Pistol" />.</remarks>
    public sealed class SniperRifle : WeaponEntity {
        public SniperRifle() {
            id = "sniper";
            displayName = Localization.Weapon.SniperName;
            description = Localization.Weapon.SniperDesc;
            order = 3;
            unlockScore = 9000;
            tint = new Color32(0x7A, 0xA2, 0xFF, 0xFF);

            fireInterval = 1.05f;
            automatic = false;
            magazineSize = 5;
            reloadTime = 2.6f;
            spreadDegrees = 0.05f;
            pellets = 1;
            recoilDegrees = 4.5f;
            scoreMultiplier = 1.7f;
            hasScope = true;
        }
    }
}
