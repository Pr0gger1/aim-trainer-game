using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data.Weapons {
    public sealed class Shotgun : WeaponEntity {
        public Shotgun() {
            id = "shotgun";
            displayName = Localization.Weapon.ShotgunName;
            description = Localization.Weapon.ShotgunDesc;
            order = 2;
            unlockScore = 4500;
            tint = new Color32(0xFF, 0x5A, 0x5A, 0xFF);

            fireInterval = 0.75f;
            automatic = false;
            magazineSize = 6;
            reloadTime = 2.2f;
            spreadDegrees = 7f;
            pellets = 8;
            recoilDegrees = 3.2f;
            scoreMultiplier = 0.7f;
        }
    }
}
