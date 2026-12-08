using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Русский текст должен жить в таблице переводов, а не в коде.
    ///
    ///     Ключи в ассетах проверяются отдельно: здесь ловится текст, зашитый
    ///     строковым литералом. Такой текст не переводится, не правится
    ///     переводчиком и всплывает только в игре — глазами его почти никто
    ///     не ищет.
    /// </summary>
    public sealed class LocalizationUsageTests {
        private const string ScriptsFolder = "Assets/Scripts";
        private const string UiFolder = "Assets/Scripts/UI";

        /// <summary>Поля, которые ContentGenerator заполняет ключами.</summary>
        private static readonly string[] TextFields = { ".displayName", ".description", ".title" };

        private static readonly Regex Cyrillic = new Regex("[А-Яа-яЁё]", RegexOptions.Compiled);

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
        ///     Ни один игровой скрипт не содержит русского текста в литерале.
        ///     Исключения — диагностика для консоли и подписи инспектора:
        ///     их читает разработчик, а не игрок, и в таблицу они не попадают.
        /// </summary>
        [Test]
        public void Scripts_HaveNoHardcodedRussianText() {
            var offenders = new List<string>();

            foreach (string file in Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories)) {
                string source = StripComments(File.ReadAllText(file));

                foreach ((int start, string literal) in StringLiterals(source)) {
                    if (!Cyrillic.IsMatch(literal))
                        continue;

                    if (IsDiagnosticMessage(source, start) || IsInspectorAttribute(source, start))
                        continue;

                    offenders.Add($"{file}: \"{literal}\"");
                }
            }

            Assert.IsEmpty(offenders,
                "Русский текст зашит в коде — игрок увидит его без перевода. "
                + "Вынесите строку в Localization и таблицу:\n  "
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

        /// <summary>
        ///     Литерал — часть сообщения в консоль. Проверяется выражение
        ///     от последней точки с запятой: вызов может быть многострочным,
        ///     и «Debug.LogError» остаётся в его начале.
        /// </summary>
        private static bool IsDiagnosticMessage(string source, int literalStart) {
            int from = Math.Max(0, literalStart - 400);
            int boundary = -1;

            if (literalStart > 0)
                boundary = source.LastIndexOf(';', literalStart - 1, literalStart - from);

            string statement = source.Substring(boundary + 1, literalStart - boundary - 1);

            return statement.Contains("Debug.Log");
        }

        /// <summary>Подпись поля в инспекторе: её видит разработчик, а не игрок.</summary>
        private static bool IsInspectorAttribute(string source, int literalStart) {
            int lineStart = source.LastIndexOf('\n', Math.Max(0, literalStart - 1)) + 1;
            string before = source.Substring(lineStart, literalStart - lineStart);

            return before.Contains("[Header(") || before.Contains("[Tooltip(");
        }

        /// <summary>
        ///     Убирает комментарии, не трогая строковые литералы: иначе «//»
        ///     внутри строки обрезало бы остаток файла вместе с проверками.
        /// </summary>
        private static string StripComments(string source) {
            var result = new StringBuilder(source.Length);
            bool inString = false;
            bool verbatim = false;
            bool inChar = false;

            for (int i = 0; i < source.Length; i++) {
                char current = source[i];

                if (inString) {
                    result.Append(current);

                    if (verbatim) {
                        if (current != '"')
                            continue;

                        if (i + 1 < source.Length && source[i + 1] == '"') {
                            result.Append(source[++i]);
                            continue;
                        }

                        inString = false;
                        continue;
                    }

                    if (current == '\\' && i + 1 < source.Length) {
                        result.Append(source[++i]);
                        continue;
                    }

                    if (current == '"')
                        inString = false;

                    continue;
                }

                if (inChar) {
                    result.Append(current);

                    if (current == '\\' && i + 1 < source.Length) {
                        result.Append(source[++i]);
                        continue;
                    }

                    if (current == '\'')
                        inChar = false;

                    continue;
                }

                if (current == '/' && i + 1 < source.Length) {
                    if (source[i + 1] == '/') {
                        while (i < source.Length && source[i] != '\n')
                            i++;

                        if (i < source.Length)
                            result.Append('\n');

                        continue;
                    }

                    if (source[i + 1] == '*') {
                        i += 2;

                        while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/')) {
                            if (source[i] == '\n')
                                result.Append('\n');

                            i++;
                        }

                        i++;
                        continue;
                    }
                }

                if (current == '"') {
                    inString = true;
                    verbatim = i > 0 && source[i - 1] == '@';
                }
                else if (current == '\'') {
                    inChar = true;
                }

                result.Append(current);
            }

            return result.ToString();
        }

        /// <summary>Строковые литералы файла: позиция открывающей кавычки и содержимое.</summary>
        private static IEnumerable<(int Start, string Value)> StringLiterals(string source) {
            for (int i = 0; i < source.Length; i++) {
                if (source[i] == '\'') {
                    i = SkipCharLiteral(source, i);
                    continue;
                }

                if (source[i] != '"')
                    continue;

                int start = i;
                var value = new StringBuilder();

                while (++i < source.Length) {
                    char current = source[i];

                    if (current == '\\' && i + 1 < source.Length) {
                        i++;
                        value.Append(source[i]);
                        continue;
                    }

                    if (current == '"')
                        break;

                    value.Append(current);
                }

                yield return (start, value.ToString());
            }
        }

        private static int SkipCharLiteral(string source, int start) {
            for (int i = start + 1; i < source.Length; i++) {
                if (source[i] == '\\') {
                    i++;
                    continue;
                }

                if (source[i] == '\'')
                    return i;
            }

            return start;
        }
    }
}
