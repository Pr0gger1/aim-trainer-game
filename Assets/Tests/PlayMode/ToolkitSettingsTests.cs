using System.Collections;
using System.IO;
using AimTrainer.Core;
using AimTrainer.Progress;
using AimTrainer.UI.Controllers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AimTrainer.Tests.PlayMode {
    /// <summary>
    ///     Экран настроек на UI Toolkit.
    ///     Проверяет то, что раньше проверяли UiLayoutProbe и GameFlowTests:
    ///     разметка собралась, строки локализованы, контролы пишут в тот же прогресс.
    /// </summary>
    public sealed class ToolkitSettingsTests {
        private static readonly string[] SliderRows = {
            "masterVolume", "sfxVolume", "musicVolume", "sensitivity", "crosshairScale"
        };

        private static readonly string[] ToggleRows = { "invertPitch", "showFps" };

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
        public IEnumerator SettingsScreen_BuildsEveryRow() {
            yield return LoadScreen();

            VisualElement root = Root();

            Assert.AreEqual(Localization.T(Localization.SettingsScreen.Title), root.Q<Label>("title").text,
                "Заголовок должен быть переведён, а не показывать ключ.");

            foreach (string row in SliderRows) {
                VisualElement instance = root.Q(row);

                Assert.IsNotNull(instance, $"Нет строки '{row}'.");
                Assert.IsNotNull(instance.Q<Slider>(), $"В строке '{row}' нет ползунка.");
                Assert.IsFalse(string.IsNullOrEmpty(instance.Q<Label>("caption").text), $"У строки '{row}' пустая подпись.");
            }

            foreach (string row in ToggleRows) {
                VisualElement instance = root.Q(row);

                Assert.IsNotNull(instance, $"Нет строки '{row}'.");
                Assert.IsNotNull(instance.Q<Toggle>(), $"В строке '{row}' нет переключателя.");
            }

            Assert.IsNotNull(root.Q("reset").Q<Button>("action"), "Нет кнопки сброса прогресса.");
        }

        [UnityTest]
        public IEnumerator Slider_WritesToProgress() {
            yield return LoadScreen();

            Slider slider = Root().Q("masterVolume").Q<Slider>("slider");

            Assert.AreEqual(ProgressManager.MasterVolume, slider.value, 0.001f,
                "Ползунок должен открываться на значении из прогресса.");

            slider.value = 0.42f;

            Assert.AreEqual(0.42f, ProgressManager.MasterVolume, 0.001f,
                "Изменение ползунка должно записываться в настройки.");
        }

        [UnityTest]
        public IEnumerator Toggle_WritesToProgress() {
            yield return LoadScreen();

            Toggle toggle = Root().Q("invertPitch").Q<Toggle>("toggle");
            bool expected = !ProgressManager.InvertPitch;

            toggle.value = expected;

            Assert.AreEqual(expected, ProgressManager.InvertPitch,
                "Изменение переключателя должно записываться в настройки.");
        }

        /// <summary>
        ///     Разметка проверяется числами, а не глазами: у строки должен быть
        ///     реальный размер, иначе элемент есть в дереве, но его не видно.
        /// </summary>
        [UnityTest]
        public IEnumerator Layout_GivesRowsRealSize() {
            yield return LoadScreen();

            VisualElement root = Root();
            VisualElement firstRow = root.Q(SliderRows[0]);

            Assert.Greater(firstRow.layout.width, 0f, "У строки нулевая ширина.");
            Assert.Greater(firstRow.layout.height, 0f, "У строки нулевая высота.");

            Slider slider = root.Q("masterVolume").Q<Slider>("slider");
            Assert.Greater(slider.layout.width, 0f, "У ползунка нулевая ширина.");
        }

        /// <summary>
        ///     USS и Theme.cs — два источника цвета, поэтому проверяем, что фон
        ///     экрана действительно пришёл из палитры, а не из темы по умолчанию.
        /// </summary>
        [UnityTest]
        public IEnumerator Theme_AppliesCodePalette() {
            yield return LoadScreen();

            VisualElement root = Root();
            Color actual = root.Q("screen").resolvedStyle.backgroundColor;

            Assert.AreEqual(Theme.Background.r, actual.r, 0.01f);
            Assert.AreEqual(Theme.Background.g, actual.g, 0.01f);
            Assert.AreEqual(Theme.Background.b, actual.b, 0.01f);
        }

        private static VisualElement Root() {
            SettingsController controller = Object.FindAnyObjectByType<SettingsController>();

            Assert.IsNotNull(controller, "Экран настроек не найден.");

            UIDocument document = controller.GetComponent<UIDocument>();

            Assert.IsNotNull(document, "У экрана настроек нет UIDocument.");

            VisualElement root = document.rootVisualElement;

            Assert.IsNotNull(root, "UIDocument не построил дерево: проверьте PanelSettings.");

            return root;
        }

        private static IEnumerator LoadScreen() {
            yield return Localization.WaitForReady();

            SceneManager.LoadScene(SceneNames.Settings);
            yield return null;
            yield return null;
        }

        private static byte[] ReadSaveOrNull() {
            return File.Exists(ProgressManager.SavePath)
                ? File.ReadAllBytes(ProgressManager.SavePath)
                : null;
        }
    }
}
