using System;
using System.Linq;
using AimTrainer.Data;
using AimTrainer.Data.Weapons;
using UnityEngine;

namespace Editor.AimTrainer.Content {
    /// <summary>
    ///     Создаёт ассеты оружия. Баланс каждого вида задан в его классе,
    ///     здесь только то, что выводится из баланса.
    /// </summary>
    public class WeaponFactory : ScriptableObjectCollectionFactory {
        private static readonly Type[] WeaponTypes = {
            typeof(Pistol),
            typeof(Rifle),
            typeof(Shotgun),
            typeof(SniperRifle)
        };

        public override void Generate() {
            Entities = SaveAll(MakeAll(), $"{ConfigRoot}/Weapons");
        }

        private static WeaponEntity[] MakeAll() {
            return WeaponTypes.Select(Create).ToArray();
        }

        private static WeaponEntity Create(Type type) {
            // typeof не проверяет базовый класс при компиляции, поэтому ошибку
            // в списке лучше назвать сразу, а не получить безымянный InvalidCastException.
            if (!typeof(WeaponEntity).IsAssignableFrom(type)) {
                throw new ArgumentException($"{type.Name} не наследует {nameof(WeaponEntity)}.", nameof(type));
            }

            WeaponEntity weapon = (WeaponEntity)ScriptableObject.CreateInstance(type);
            weapon.name = $"Weapon_{weapon.id}";

            // Размер прицела следует за разбросом, чтобы игрок видел, куда уйдёт пуля.
            weapon.crosshairSpread = Mathf.Clamp(weapon.spreadDegrees / 20f, 0.02f, 0.35f);

            return weapon;
        }
    }
}
