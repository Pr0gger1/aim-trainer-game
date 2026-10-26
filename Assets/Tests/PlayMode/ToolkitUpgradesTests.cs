using System.Collections;
using System.Collections.Generic;
using System.IO;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.UI.Controllers;
using AimTrainer.Upgrades;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AimTrainer.Tests.PlayMode {
    /// <summary>
    ///     Экран улучшений на UI Toolkit.
    ///     Проверяет то, ради чего ListView и брали: строки строятся из данных,
    ///     покупка меняет прогресс, а состояние строки обновляется после неё.
    /// </summary>
    public sealed class ToolkitUpgradesTests {
        private readonly byte[] _saveBackup = ReadSaveOrNull();

        [TearDown]
        public void TearDown() {
            if (_saveBackup == null)
                ProgressStore.Delete();
            else
                File.WriteAllBytes(ProgressManager.SavePath, _saveBackup);

            // Файл вернули, но ProgressManager держит данные в памяти:
            // без перечитывания следующий тест увидит правки предыдущего.
            ProgressManager.Reload();
        }

        [UnityTest]
        public IEnumerator Screen_ListsEveryUpgradeFromDatabase() {
            UpgradesController controller = null;
            yield return LoadScreen(result => controller = result);

            ListView list = Root().Q<ListView>("list");
            Assert.IsNotNull(list, "В разметке нет ListView.");

            int expected = 0;

            foreach (UpgradeEntity upgrade in Database().upgrades) {
                if (upgrade != null)
                    expected++;
            }

            Assert.AreEqual(expected, list.itemsSource.Count,
                "ListView должен получить все улучшения из базы.");

            Assert.AreEqual(Localization.T(Localization.UpgradesScreen.Title), Root().Q<Label>("title").text);
            Assert.IsNotNull(controller);
        }

        /// <summary>Строка показывает данные из описания улучшения, а не заглушку.</summary>
        [UnityTest]
        public IEnumerator Row_ShowsLocalizedUpgradeData() {
            yield return LoadScreen(null);

            UpgradeEntity first = FirstUpgrade();
            VisualElement row = FirstVisibleRow();

            Assert.AreEqual(Localization.T(first.displayName).ToUpperInvariant(), row.Q<Label>("title").text,
                "Заголовок строки должен быть переведён.");
            Assert.AreEqual(Localization.T(first.description), row.Q<Label>("description").text,
                "Описание строки должно быть переведено.");

            // Формулировка эффекта — единственная, что видит игрок.
            Assert.AreEqual(UpgradesController.DescribeEffect(first, UpgradeManager.LevelOf(first)),
                row.Q<Label>("effect").text);

            int maxLevel = first.EffectiveMaxLevel;
            Assert.AreEqual(maxLevel, row.Q("pips").childCount,
                "Полосок уровня должно быть столько же, сколько уровней у улучшения.");
        }

        [UnityTest]
        public IEnumerator Purchase_SpendsCreditsAndRaisesLevel() {
            UpgradesController controller = null;
            yield return LoadScreen(result => controller = result);

            UpgradeEntity upgrade = FirstUpgrade();
            ProgressManager.AddCredits(100000);

            int levelBefore = UpgradeManager.LevelOf(upgrade);
            int cost = UpgradeManager.NextCost(upgrade);
            int creditsBefore = ProgressManager.Credits;

            controller.Purchase(upgrade);

            Assert.AreEqual(levelBefore + 1, UpgradeManager.LevelOf(upgrade), "Уровень не вырос.");
            Assert.AreEqual(creditsBefore - cost, ProgressManager.Credits, "Кредиты списаны неверно.");
        }

        [UnityTest]
        public IEnumerator MaxedUpgrade_DisablesBuyButton() {
            yield return LoadScreen(null);

            UpgradeEntity upgrade = FirstUpgrade();
            ProgressManager.SetUpgradeLevel(upgrade.id, upgrade.EffectiveMaxLevel);

            // SetUpgradeLevel поднимает ProgressManager.Changed, экран обновляется сам.
            yield return null;

            Button buy = FirstVisibleRow().Q<Button>("buy");

            Assert.AreEqual(Localization.T(Localization.Common.Maximized), buy.text);
            Assert.IsFalse(buy.enabledSelf, "Купить уровень сверх максимума нельзя.");
        }

        [UnityTest]
        public IEnumerator UnaffordableUpgrade_DisablesBuyButton() {
            yield return LoadScreen(null);

            // Сбрасываем кредиты в ноль: первое улучшение заведомо дороже.
            ProgressManager.AddCredits(-ProgressManager.Credits);
            yield return null;

            Button buy = FirstVisibleRow().Q<Button>("buy");

            Assert.IsFalse(buy.enabledSelf, "Без кредитов кнопка покупки должна быть недоступна.");
        }

        private static UpgradeEntity FirstUpgrade() {
            return Database().upgrades[0];
        }

        private static GameDatabase Database() {
            GameDatabase database = GameManager.Ensure().Database;

            Assert.IsNotNull(database, "База данных не загрузилась.");

            return database;
        }

        private static VisualElement FirstVisibleRow() {
            List<VisualElement> rows = Root().Query("row").ToList();

            Assert.IsNotEmpty(rows, "ListView не создал ни одной строки.");

            return rows[0];
        }

        private static VisualElement Root() {
            UpgradesController controller = Object.FindAnyObjectByType<UpgradesController>();

            Assert.IsNotNull(controller, "Экран улучшений не найден.");

            UIDocument document = controller.GetComponent<UIDocument>();

            Assert.IsNotNull(document, "У экрана улучшений нет UIDocument.");

            VisualElement root = document.rootVisualElement;

            Assert.IsNotNull(root, "UIDocument не построил дерево: проверьте PanelSettings.");

            return root;
        }

        private static IEnumerator LoadScreen(System.Action<UpgradesController> onLoaded) {
            yield return Localization.WaitForReady();

            SceneManager.LoadScene(SceneNames.Upgrades);
            yield return null;
            yield return null;

            onLoaded?.Invoke(Object.FindAnyObjectByType<UpgradesController>());
        }

        private static byte[] ReadSaveOrNull() {
            return File.Exists(ProgressManager.SavePath)
                ? File.ReadAllBytes(ProgressManager.SavePath)
                : null;
        }
    }
}
