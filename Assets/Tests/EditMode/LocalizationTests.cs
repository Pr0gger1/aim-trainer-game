using System.Linq;
using System.Reflection;
using AimTrainer.Core;
using AimTrainer.Foundation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace AimTrainer.Tests.EditMode {
    /// <summary>
    ///     Проверка строковой таблицы.
    ///
    ///     Именно таблица, а не обращение к базе: вне Play Mode пакет выбирает
    ///     локаль из EditorPrefs, и синхронный запрос отдаёт пустоту независимо
    ///     от состояния таблицы. Разрешение строк проверяет PlayMode-тест.
    /// </summary>
    public sealed class LocalizationTests {
        // Путь повторяет то, что создаёт LocalizationSetup: тесты не видят
        // редакторскую сборку, поэтому взять коллекцию через её API нельзя.
        private static readonly string TablePath = $"Assets/Localization/Tables/{Localization.TableName}_ru.asset";

        private static StringTable _table;

        [OneTimeSetUp]
        public void LoadTable() {
            Assert.IsTrue(LocalizationSettings.HasSettings,
                "Нет настроек локализации. Запустите Tools > Aim Trainer > Build Localization Table.");

            _table = AssetDatabase.LoadAssetAtPath<StringTable>(TablePath);
            Assert.IsNotNull(_table,
                $"Не найдена таблица {TablePath}. Запустите Tools > Aim Trainer > Build Localization Table.");
        }

        /// <summary>Все ключи, объявленные в Loc, в виде пары имя → значение.</summary>
        private static string[] DeclaredKeys() {
            return typeof(Localization).GetNestedTypes(BindingFlags.Public)
                .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Where(field => field.Name != nameof(Localization.TableName))
                .Select(field => (string)field.GetRawConstantValue())
                .ToArray();
        }

        private static string[] TableKeys() {
            return _table.SharedData.Entries.Select(entry => entry.Key).ToArray();
        }

        [Test]
        public void EveryKey_IsPresentInTable() {
            string[] declared = DeclaredKeys();
            string[] inTable = TableKeys();

            Assert.Greater(declared.Length, 100, "Ключей подозрительно мало: сборка ключей сломалась.");

            string[] missing = declared.Where(key => !inTable.Contains(key)).ToArray();

            Assert.IsEmpty(missing,
                "Ключей нет в таблице, на экране появится их имя:\n  " + string.Join("\n  ", missing));
        }

        [Test]
        public void TableHasNoOrphanKeys() {
            string[] declared = DeclaredKeys();
            string[] levelTitles = Localization.LevelTitle.Keys;

            string[] orphans = TableKeys()
                .Where(key => !declared.Contains(key) && !levelTitles.Contains(key))
                .ToArray();

            Assert.IsEmpty(orphans,
                "В таблице есть ключи, которых больше нет в коде — их удалят при перегенерации:\n  "
                + string.Join("\n  ", orphans));
        }

        [Test]
        public void EveryKey_HasTranslation() {
            string[] missingValues = DeclaredKeys()
                .Where(key => _table.SharedData.GetEntry(key) == null)
                .ToArray();

            Assert.IsEmpty(missingValues,
                "Ключ есть в списке, но без записи:\n  " + string.Join("\n  ", missingValues));
        }

        [Test]
        public void LevelTitles_ArePresentInTable() {
            string[] inTable = TableKeys();

            string[] missing = Localization.LevelTitle.Keys.Where(key => !inTable.Contains(key)).ToArray();

            Assert.IsEmpty(missing,
                "Названия уровней отсутствуют в таблице:\n  " + string.Join("\n  ", missing));
        }

        [Test]
        public void Placeholders_SurviveInTable() {
            // Число плейсхолдеров должно совпадать с числом аргументов Loc.F:
            // потерянный {0} даст FormatException в момент показа текста.
            AssertMatched("common.credits", 1);
            AssertMatched("common.stars", 2);
            AssertMatched("arsenal.selectedLevel", 2);
            AssertMatched("results.notCounted", 2);
        }

        private void AssertMatched(string key, int expectedCount) {
            StringTableEntry entry = _table.GetEntry(key)!;
            string value = entry.GetLocalizedString();
            int actual = value.Count(char.IsDigit) > 0
                ? System.Text.RegularExpressions.Regex.Matches(value, @"\{\d+\}").Count
                : 0;

            Assert.AreEqual(expectedCount, actual,
                $"В ключе '{key}' ожидалось {expectedCount} подстановок, в таблице «{value}».");
        }

        [Test]
        public void UnknownKey_ReturnsKeyItself() {
            // Так сломанная ссылка видна сразу, а не молча исчезает.
            Assert.AreEqual("no.such.key", Localization.T("no.such.key"));
        }
    }
}