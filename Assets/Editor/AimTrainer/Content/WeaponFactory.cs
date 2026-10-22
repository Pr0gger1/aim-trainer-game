using AimTrainer.Core;
using AimTrainer.Data;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    public class WeaponFactory : ScriptableObjectCollectionFactory {
        public override void Generate() {
            Entities = SaveAll(MakeAll(), $"{ConfigRoot}/Weapons");
        }

        private static WeaponEntity[] MakeAll() {
            return new[] {
                CreateWeapon("pistol", Localization.Weapon.PistolName,
                    Localization.Weapon.PistolDesc,
                    0, 0, 0.28f, false, 12, 1.1f, 0.6f, 1, 1.2f, 1.0f, "#FF8A2A"),
                CreateWeapon("rifle", Localization.Weapon.RifleName,
                    Localization.Weapon.RifleDesc,
                    1, 1500, 0.085f, true, 30, 1.8f, 2.6f, 1, 0.9f, 0.85f, "#4FD08A"),
                CreateWeapon("shotgun", Localization.Weapon.ShotgunName,
                    Localization.Weapon.ShotgunDesc,
                    2, 4500, 0.75f, false, 6, 2.2f, 7f, 8, 3.2f, 0.7f, "#FF5A5A"),
                CreateWeapon("sniper", Localization.Weapon.SniperName,
                    Localization.Weapon.SniperDesc,
                    3, 9000, 1.05f, false, 5, 2.6f, 0.05f, 1, 4.5f, 1.7f, "#7AA2FF")
            };
        }

        private static WeaponEntity CreateWeapon(
            string id, 
            string name,
            string description, 
            int order,
            int unlockScore, 
            float fireInterval,
            bool automatic, 
            int magazine,
            float reload,
            float spread,
            int pellets,
            float recoil, 
            float scoreMultiplier,
            string tint
        ) {
            
            WeaponEntity weapon = ScriptableObject.CreateInstance<WeaponEntity>();
            
            weapon.name = $"Weapon_{id}";
            weapon.id = id;
            weapon.displayName = name;
            weapon.description = description;
            weapon.order = order;
            weapon.unlockScore = unlockScore;
            weapon.fireInterval = fireInterval;
            weapon.automatic = automatic;
            weapon.magazineSize = magazine;
            weapon.reloadTime = reload;
            weapon.spreadDegrees = spread;
            weapon.pellets = pellets;
            weapon.recoilDegrees = recoil;
            weapon.scoreMultiplier = scoreMultiplier;
            weapon.crosshairSpread = Mathf.Clamp(spread / 20f, 0.02f, 0.35f);
            weapon.tint = Theme.Hex(tint);

            return weapon;
        }
    }
}