using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     В ассетах хранятся ключи локализации, а не готовые строки. Любое
    ///     обращение к displayName, description или title обязано проходить
    ///     через Localization.T, иначе игрок увидит на экране
    ///     «weapon.pistol.name» вместо «Пистолет».
    ///
    ///     Ошибку трудно заметить: она выглядит как невнимательность в одном
    ///     выражении, а всплывает только в игре.
    /// </summary>
    public sealed class LocalizationUsageTests {
        private const string UiFolder = "Assets/Scripts/UI";

        /// <summary>Поля, которые ContentGenerator заполняет ключами.</summary>
        private static readonly string[] TextFields = { ".displayName", ".description", ".title" };

        [Test]
        public void UiCode_WrapsEveryLocalizedField() {
            var offenders = new List<string>();

            foreach (string file in Directory.GetFiles(UiFolder, "*.cs", SearchOption.AllDirectories)) {
                string source = File.ReadAllText(file);

                foreach (string line in source.Split('\n')) {
                    string trimmed = line.Trim();

                    if (trimmed.StartsWith("//") || trimmed.StartsWith("///"))
                        continue;

                    foreach (string field in TextFields) {
                        // Совпадение в одной строке с Localization.T — правильное
                        // использование; без него — утечка ключа на экран.
                        if (!ContainsField(trimmed, field))
                            continue;

                        if (trimmed.Contains("Localization.T"))
                            continue;

                        offenders.Add($"{Path.GetFileName(file)}: {trimmed.Trim()}");
                    }
                }
            }

            Assert.IsEmpty(offenders,
                "Текст из ассета выводится без Localization.T — игрок увидит ключ:\n  "
                + string.Join("\n  ", offenders));
        }

        /// <summary>
        ///     Поле считается использованным, если после него идёт обращение
        ///     (индекс, вызов, запятая). Объявление поля пропускаем.
        /// </summary>
        private static bool ContainsField(string line, string field) {
            Match match = Regex.Match(line, Regex.Escape(field) + @"(?![A-Za-z0-9_])");

            if (!match.Success)
                return false;

            int after = match.Index + match.Length;

            // public string description; — это объявление, а не чтение.
            string rest = line.Substring(after).TrimStart();

            return !(rest.StartsWith("=") || rest.StartsWith(";") || rest.StartsWith("{"))
                   || line.Contains("=>") || line.Contains("Localization.T");
        }
    }
}