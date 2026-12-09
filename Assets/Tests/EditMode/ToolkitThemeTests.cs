using System;
using System.IO;
using System.Text.RegularExpressions;
using AimTrainer.Core;
using AimTrainer.Foundation;
using NUnit.Framework;
using UnityEngine;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Палитра UI Toolkit продублирована в Assets/UI/Theme.uss, потому что USS
    ///     не умеет читать Theme.cs. Дубль обязан совпадать с кодом: иначе экран
    ///     на Canvas и экран на UI Toolkit разойдутся по цветам, и заметить это
    ///     можно только глазами, переключая сцены.
    /// </summary>
    public sealed class ToolkitThemeTests {
        private static readonly string UssPath = System.IO.Path.Combine(Application.dataPath, "UI/Theme.uss");

        [Test]
        public void UssPalette_MatchesCodePalette() {
            Assert.IsTrue(File.Exists(UssPath), $"Не найден файл палитры: {UssPath}");

            string uss = File.ReadAllText(UssPath);

            AssertVariable(uss, "--bg", Theme.Background);
            AssertVariable(uss, "--surface", Theme.Surface);
            AssertVariable(uss, "--surface-raised", Theme.SurfaceRaised);
            AssertVariable(uss, "--surface-danger", Theme.SurfaceDanger);
            AssertVariable(uss, "--accent", Theme.Accent);
            AssertVariable(uss, "--text-main", Theme.TextMain);
            AssertVariable(uss, "--text-dim", Theme.TextDim);
            AssertVariable(uss, "--star-empty", Theme.StarEmpty);
            AssertVariable(uss, "--button-normal", Theme.ButtonNormal);
            AssertVariable(uss, "--button-highlighted", Theme.ButtonHighlighted);
            AssertVariable(uss, "--button-disabled", Theme.ButtonDisabled);
        }

        /// <summary>
        ///     Шрифт в USS указывается путём к TTF, а Theme.cs — путём к TMP-ассету.
        ///     Если файл переедет, Unity молча оставит дефолтный шрифт, поэтому
        ///     проверяем, что путь ведёт на существующий ассет.
        /// </summary>
        [Test]
        public void UssFont_PointsToExistingAsset() {
            string uss = File.ReadAllText(UssPath);
            Match match = Regex.Match(uss, @"unity-font-definition:\s*url\(""([^""]+)""\)");

            Assert.IsTrue(match.Success, "В Theme.uss не задан шрифт через url().");

            string relative = Uri.UnescapeDataString(match.Groups[1].Value)
                .Replace("project://database/", string.Empty);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string path = System.IO.Path.Combine(projectRoot, relative);

            Assert.IsTrue(File.Exists(path), $"Шрифт из Theme.uss не найден: {relative}");
        }

        private static void AssertVariable(string uss, string name, Color color) {
            Match match = Regex.Match(uss, Regex.Escape(name) + @"\s*:\s*#([0-9A-Fa-f]{6})");

            Assert.IsTrue(match.Success, $"В Theme.uss нет переменной {name}.");

            Assert.AreEqual(
                ToHex(color),
                match.Groups[1].Value.ToUpperInvariant(),
                $"Значение {name} в Theme.uss не совпадает с Theme.cs.");
        }

        private static string ToHex(Color color) {
            return ColorUtility.ToHtmlStringRGB(color).ToUpperInvariant();
        }
    }
}
