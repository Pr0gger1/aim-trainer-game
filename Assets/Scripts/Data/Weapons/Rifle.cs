using AimTrainer.Foundation;
using UnityEngine;

namespace AimTrainer.Data.Weapons {
    public sealed class Rifle : WeaponEntity {
        public Rifle() {
            id = "rifle";
            displayName = Localization.Weapon.RifleName;
            description = Localization.Weapon.RifleDesc;
            order = 1;
            unlockScore = 1500;
            tint = new Color32(0x4F, 0xD0, 0x8A, 0xFF);

            fireInterval = 0.085f;
            automatic = true;
            magazineSize = 30;
            reloadTime = 1.8f;
            spreadDegrees = 2.6f;
            pellets = 1;
            recoilDegrees = 0.9f;
            scoreMultiplier = 0.85f;
        }
    }
}
