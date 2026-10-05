using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using AimTrainer.Core;

namespace AimTrainer.Tests.PlayMode {
    /// <summary>
    ///     Локализация в игре. В Play Mode пакет выбирает локаль сам,
    ///     через StartupSelector, поэтому проверка идёт без ручной настройки:
    ///     так видно, работает ли проект у настоящего игрока.
    /// </summary>
    public sealed class LocalizationPlayModeTests {
        [UnityTest]
        public IEnumerator Strings_ResolveWithoutManualLocaleSetup() {
            yield return LocalizationSettings.InitializationOperation;

            Assert.IsTrue(LocalizationSettings.HasSettings,
                "Нет настроек локализации. Запустите Tools > Aim Trainer > Build Localization Table.");

            Assert.IsNotNull(LocalizationSettings.SelectedLocale,
                "Локаль не выбрана: без неё строки возвращаются пустыми.");

            Assert.AreEqual("В МЕНЮ", Localization.T(Localization.Common.Back));
            Assert.AreEqual("КРЕДИТЫ  120", Localization.F(Localization.Common.Credits, "120"));
        }
    }
}
