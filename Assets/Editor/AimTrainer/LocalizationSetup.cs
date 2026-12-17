using System.Collections.Generic;
using System.IO;
using AimTrainer.Core;
using AimTrainer.Foundation;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Editor.AimTrainer {
    /// <summary>
    ///     Разовое создание структуры локализации: локаль, настройки и строковая
    ///     таблица
    /// </summary>
    public static class LocalizationSetup {
        private const string TableName = Localization.TableName;
        private const string TablesFolder = "Assets/Localization/Tables";
        private const string LocalesFolder = "Assets/Localization/Locales";
        private const string SettingsPath = "Assets/Localization/Localization Settings.asset";
        private static readonly string TablePath = $"Assets/Localization/Tables/{TableName}_ru.asset";

        [MenuItem("Tools/Aim Trainer/Create Localization Structure", priority = 60)]
        public static void CreateStructure() {            Directory.CreateDirectory(TablesFolder);

            EnsureSettings();
            Locale russian = EnsureLocale();

            EnsureTable(russian);
            SelectLocale(russian);

            Debug.Log($"[LocalizationSetup] Структура готова: локаль '{russian.Identifier.Code}', " +
                      $"таблица '{TableName}'. Переводы правятся в {TablePath}.");
        }

        /// <summary>Ключи, объявленные в коде, но отсутствующие в таблице.</summary>
        public static List<string> FindMissingKeys() {
            StringTable table = AssetDatabase.LoadAssetAtPath<StringTable>(TablePath);

            if (table == null)
                return new List<string>();

            HashSet<string> present = new HashSet<string>();

            foreach (SharedTableData.SharedTableEntry entry in table.SharedData.Entries)
                present.Add(entry.Key);

            var missing = new List<string>();

            foreach (string key in Localization.AllKeys)
                if (!present.Contains(key))
                    missing.Add(key);

            return missing;
        }

        /// <summary>
        ///     Русский текст для ключей, появившихся после создания таблицы.
        ///     Таблица — ассет переводчика, поэтому затирать её целиком нельзя:
        ///     добавляются только отсутствующие ключи.
        /// </summary>
        private static readonly (string Key, string Value)[] NewRuEntries = {
            (Localization.Pause.Title, "ПАУЗА"),
            (Localization.Pause.Subtitle, "ТРЕНИРОВКА ПРИОСТАНОВЛЕНА"),
            (Localization.Pause.Resume, "ПРОДОЛЖИТЬ"),
            (Localization.Pause.Restart, "НАЧАТЬ ЗАНОВО"),
            (Localization.Pause.Exit, "ВЫЙТИ В МЕНЮ"),

            // Подписи, которые раньше были русским текстом прямо в коде
            // и поэтому не попадали в таблицу переводов.
            (Localization.Hud.Level, "УРОВЕНЬ {0}"),
            (Localization.Results.VerdictPerfect, "ИДЕАЛЬНО"),
            (Localization.Results.VerdictGreat, "ОТЛИЧНО"),
            (Localization.Results.VerdictPassed, "ПРОЙДЕНО"),
            (Localization.Results.VerdictFailed, "НЕ ЗАЧТЕНО")
        };

        [MenuItem("Tools/Aim Trainer/Seed New Translations", priority = 61)]
        public static void SeedNewTranslations() {
            StringTable table = AssetDatabase.LoadAssetAtPath<StringTable>(TablePath);

            if (table == null) {
                Debug.LogError($"[LocalizationSetup] Нет таблицы {TablePath}.");
                return;
            }

            var present = new HashSet<string>();

            foreach (SharedTableData.SharedTableEntry entry in table.SharedData.Entries)
                present.Add(entry.Key);

            int added = 0;

            foreach ((string key, string value) in NewRuEntries) {
                if (present.Contains(key))
                    continue;

                table.AddEntry(key, value);
                added++;
            }

            EditorUtility.SetDirty(table);

            // Ключи располагаются в отдельном ассете общей таблицы (Game Shared Data):
            // без его пометки AddEntry меняет только строковую таблицу, а ключи
            // на диске не появляются — при следующем запуске их снова «нет».
            EditorUtility.SetDirty(table.SharedData);
            AssetDatabase.SaveAssets();

            Debug.Log($"[LocalizationSetup] Добавлено переводов: {added} из {NewRuEntries.Length}.");
        }

        /// <summary>
        ///     Ассет локали обязан лежать на диске до AddLocale: пакет навешивает
        ///     метку на ассет, а на несозданный объект метку повесить нельзя.
        /// </summary>
        private static Locale EnsureLocale() {
            Locale existing = LocalizationEditorSettings.GetLocale("ru");

            if (existing != null)
                return existing;

            Directory.CreateDirectory(LocalesFolder);

            string path = $"{LocalesFolder}/ru.asset";
            Locale locale = AssetDatabase.LoadAssetAtPath<Locale>(path);

            if (locale == null) {
                locale = Locale.CreateLocale(SystemLanguage.Russian);
                AssetDatabase.CreateAsset(locale, path);
            }

            LocalizationEditorSettings.AddLocale(locale);

            return locale;
        }

        /// <summary>
        ///     Пакет требует ассет настроек: без него свойства редактора
        ///     возвращают null, и локаль не зарегистрируется.
        /// </summary>
        private static void EnsureSettings() {
            // Instance у пакета создаётся временно, если настроек ещё нет,
            // поэтому проверять надо ассет на диске, а не свойство.
            LocalizationSettings settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);

            if (settings == null) {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                settings.name = "Default Localization Settings";

                AssetDatabase.CreateAsset(settings, SettingsPath);
                EditorUtility.SetDirty(settings);
            }

            // В редакторе пакет находит настройки через EditorBuildSettings,
            // а не через Instance: без этого HasSettings вернёт false даже
            // при существующем ассете, и все строки покажутся ключами.
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }

        private static void EnsureTable(Locale russian) {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);

            if (collection == null)
                collection = LocalizationEditorSettings.CreateStringTableCollection(
                    TableName, TablesFolder, new List<Locale> { russian });

            StringTable table = collection.GetTable(russian.Identifier.Code) as StringTable;

            if (table == null)
                Debug.LogError($"[LocalizationSetup] В коллекции '{TableName}' нет таблицы для локали '{russian.Identifier.Code}'.");

            EditorUtility.SetDirty(collection.SharedData);
        }

        /// <summary>
        ///     Без выбранной локали запрос строки падает и возвращает пустоту:
        ///     таблицы лежат в Addressables и ищутся только для активной локали.
        /// </summary>
        private static void SelectLocale(Locale locale) {
            LocalizationSettings.SelectedLocale = locale;

            if (LocalizationSettings.SelectedLocale != locale)
                Debug.LogWarning($"[LocalizationSetup] Не удалось выбрать локаль '{locale.Identifier.Code}'.");
        }
    }
}