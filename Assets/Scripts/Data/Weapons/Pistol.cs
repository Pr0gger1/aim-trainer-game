using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data.Weapons {
    /// <summary>
    ///     Стартовое оружие: открыто сразу, точное и без бонуса к очкам.
    /// </summary>
    /// <remarks>
    ///     Значения в конструкторе — исходный баланс для генератора. У сохранённого
    ///     ассета Unity перезаписывает их сериализованными, поэтому балансировка
    ///     по-прежнему делается в ассете, без правки кода.
    ///     Unity API здесь вызывать нельзя, так как конструктор может выполняться
    ///     в потоке загрузки, поэтому цвет — литерал Color32, а не Theme.Hex.
    /// </remarks>
    public sealed class Pistol : WeaponEntity {
        public Pistol() {
            id = "pistol";
            displayName = Localization.Weapon.PistolName;
            description = Localization.Weapon.PistolDesc;
            order = 0;
            unlockScore = 0;
            tint = new Color32(0xFF, 0x8A, 0x2A, 0xFF);

            fireInterval = 0.28f;
            automatic = false;
            magazineSize = 12;
            reloadTime = 1.1f;
            spreadDegrees = 0.6f;
            pellets = 1;
            recoilDegrees = 1.2f;
            scoreMultiplier = 1.0f;
        }
    }
}
