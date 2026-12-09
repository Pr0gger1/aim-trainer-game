using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AimTrainer.Foundation {
    /// <summary>
    ///     Ключи текстов интерфейса.
    ///
    ///     Сами переводы лежат в строковой таблице пакета Unity Localization
    ///     (Tools > Aim Trainer > Build Localization Table), а не здесь: их
    ///     должен править переводчик, не пересобирая проект. Этот класс даёт
    ///     типизированные имена ключей, чтобы опечатка в строке не превратилась
    ///     в надпись на экране.
    ///
    ///     Ключ, которого нет в таблице, показывается как есть — так сломанная
    ///     ссылка видна сразу, а не молча исчезает.
    ///
    ///     Таблицы лежат в Addressables. На WebGL синхронная загрузка запрещена
    ///     (WaitForCompletion бросает исключение), поэтому таблица один раз
    ///     читается асинхронно в словарь, а T/F дальше работают без обращений
    ///     к Addressables. Экраны ждут готовности через WaitForReady.
    /// </summary>
    public static class Localization {
        /// <summary>Имя коллекции таблиц в настройках локализации.</summary>
        public const string TableName = "Game";

        private static readonly Dictionary<string, string> Strings = new Dictionary<string, string>();

        private static AsyncOperationHandle<StringTable> _tableHandle;
        private static bool _ready;
        private static bool _loadFailed;

        /// <summary>Готова ли таблица. До готовности T/F возвращают сам ключ.</summary>
        public static bool IsReady => _ready;

        /// <summary>
        ///     Ждёт загрузки таблицы. Вызывать из корутины экрана до первой
        ///     подписи: на WebGL таблица приходит только асинхронно, и до этого
        ///     момента переводить нечем.
        /// </summary>
        public static IEnumerator WaitForReady() {
            if (_ready)
                yield break;

            if (!LocalizationSettings.HasSettings) {
                _ready = true;
                yield break;
            }

            AsyncOperationHandle init = LocalizationSettings.InitializationOperation;

            if (init.IsValid() && !init.IsDone)
                yield return init;

            // экраны в сцене стартуют одновременно, и без этого каждый обращался бы таблицу заново.
            if (!_tableHandle.IsValid())
                _tableHandle = LocalizationSettings.StringDatabase.GetTableAsync(TableName);

            if (_tableHandle.IsValid() && !_tableHandle.IsDone)
                yield return _tableHandle;

            if (_ready)
                yield break;

            if (_tableHandle.IsValid() && _tableHandle.Status == AsyncOperationStatus.Succeeded) {
                Cache(_tableHandle.Result);
            } else if (!_loadFailed) {
                _loadFailed = true;
                Debug.LogError("[Localization] Не удалось загрузить таблицу '" + TableName +
                               "' из Addressables: интерфейс покажет ключи вместо переводов. " +
                               "Проверьте, что контент Addressables собран для платформы сборки.");
            }

            _ready = true;
        }

        private static void Cache(StringTable table) {
            Strings.Clear();

            if (table == null)
                return;

            foreach (StringTableEntry entry in table.Values) {
                if (entry == null || string.IsNullOrEmpty(entry.Key) || string.IsNullOrEmpty(entry.Value))
                    continue;

                Strings[entry.Key] = entry.Value;
            }
        }

        /// <summary>
        ///     Все объявленные ключи, включая названия уровней. Нужен, чтобы
        ///     проверить таблицу на полноту: ключ есть в коде, но забыт в
        ///     переводах, иначе на экране окажется его имя.
        /// </summary>
        public static IReadOnlyList<string> AllKeys {
            get {
                var keys = new List<string>(LevelTitle.Keys.Length + 128);

                foreach (Type group in NestedGroups) {
                    foreach (FieldInfo field in group.GetFields(BindingFlags.Public | BindingFlags.Static)) {
                        if (field.IsLiteral && field.FieldType == typeof(string))
                            keys.Add((string)field.GetRawConstantValue());
                    }
                }

                keys.AddRange(LevelTitle.Keys);

                return keys;
            }
        }

        /// <summary>Вложенные группы ключей, кроме служебных полей самого Loc.</summary>
        private static IEnumerable<Type> NestedGroups {
            get {
                foreach (Type type in typeof(Localization).GetNestedTypes(BindingFlags.Public)) {
                    if (type == typeof(LevelTitle))
                        continue;

                    yield return type;
                }
            }
        }

        /// <summary>Текст по ключу. Неизвестный ключ возвращается без изменений.</summary>
        public static string T(string key) {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            return TryResolve(key, out string value) ? value : key;
        }

        /// <summary>Текст по ключу с подстановкой аргументов вместо {0}, {1} и так далее.</summary>
        public static string F(string key, params object[] args) {
            if (args == null || args.Length == 0)
                return T(key);

            if (!TryResolve(key, out string value))
                return key;

            // Форматирование то же, что у StringDatabase: запятые, склонения
            // и прочие расширения SmartFormat должны работать одинаково.
            return LocalizationSettings.StringDatabase.SmartFormatter.Format(value, args);
        }

        private static bool TryResolve(string key, out string value) {
            if (_ready && Strings.TryGetValue(key, out value) && !string.IsNullOrEmpty(value))
                return true;

            value = null;
            return false;
        }


        public static class Common {
            public const string Back = "common.back";
            public const string Next = "common.next";
            public const string Repeat = "common.repeat";
            public const string Locked = "common.locked";
            public const string LevelsLocked = "common.levelsLocked";
            public const string Maximized = "common.maximized";
            public const string BuyLevel = "common.buyLevel";
            public const string Credits = "common.credits";
            public const string CreditsCost = "common.creditsCost";
            public const string Stars = "common.stars";
            public const string NoResult = "common.noResult";
            public const string Record = "common.record";
            public const string ComboEmpty = "common.comboEmpty";
            public const string Combo = "common.combo";
            public const string NotBought = "common.notBought";
            public const string Zone1 = "common.zone1";
            public const string Zone2 = "common.zone2";
            public const string Zone3 = "common.zone3";
            public const string Zone4 = "common.zone4";
            public const string Zone5 = "common.zone5";
        }

        public static class MainMenu {
            public const string Title = "menu.title";
            public const string Subtitle = "menu.subtitle";
            public const string Version = "menu.version";
            public const string Start = "menu.start";
            public const string LevelMap = "menu.levelMap";
            public const string Arsenal = "menu.arsenal";
            public const string Upgrades = "menu.upgrades";
            public const string Settings = "menu.settings";
            public const string Quit = "menu.quit";
            public const string Weapon = "menu.weapon";
        }

        public static class LevelMapScreen {
            public const string Title = "levelMap.title";
            public const string Subtitle = "levelMap.subtitle";
        }

        public static class ArsenalScreen {
            public const string Title = "arsenal.title";
            public const string Subtitle = "arsenal.subtitle";
            public const string LockedTitle = "arsenal.lockedTitle";
            public const string UnlockHint = "arsenal.unlockHint";
            public const string FireRate = "arsenal.fireRate";
            public const string Magazine = "arsenal.magazine";
            public const string Reload = "arsenal.reload";
            public const string Spread = "arsenal.spread";
            public const string Pellets = "arsenal.pellets";
            public const string ScoreMultiplier = "arsenal.scoreMultiplier";
            public const string SelectedLevel = "arsenal.selectedLevel";
            public const string TotalScore = "arsenal.totalScore";
        }

        public static class UpgradesScreen {
            public const string Title = "upgrades.title";
            public const string Subtitle = "upgrades.subtitle";
            public const string Buy = "upgrades.buy";
        }

        public static class SettingsScreen {
            public const string Title = "settings.title";
            public const string Subtitle = "settings.subtitle";
            public const string MasterVolume = "settings.masterVolume";
            public const string SfxVolume = "settings.sfxVolume";
            public const string MusicVolume = "settings.musicVolume";
            public const string Sensitivity = "settings.sensitivity";
            public const string CrosshairScale = "settings.crosshairScale";
            public const string InvertPitch = "settings.invertPitch";
            public const string ShowFps = "settings.showFps";
            public const string ResetProgress = "settings.resetProgress";
            public const string Reset = "settings.reset";
            public const string SavePath = "settings.savePath";
        }

        public static class Hud {
            public const string Hits = "hud.hits";
            public const string Misses = "hud.misses";
            public const string Accuracy = "hud.accuracy";
            public const string Reserve = "hud.reserve";
            public const string BonusTimer = "hud.bonusTimer";

            /// <summary>Заголовок уровня: «УРОВЕНЬ {0}».</summary>
            public const string Level = "hud.level";

            /// <summary>Подписи для ассетов, созданных вручную, без генератора.</summary>
            public const string GenericWeapon = "hud.genericWeapon";
            public const string GenericLevel = "hud.genericLevel";
            public const string GenericUpgrade = "hud.genericUpgrade";
            public const string GenericBonus = "hud.genericBonus";
        }

        public static class Results {
            public const string Title = "results.title";
            public const string Passed = "results.passed";
            public const string Failed = "results.failed";
            public const string Score = "results.score";
            public const string Time = "results.time";
            public const string BestCombo = "results.bestCombo";
            public const string StatAccuracy = "results.statAccuracy";
            public const string StatHits = "results.statHits";
            public const string StatMisses = "results.statMisses";
            public const string LevelLine = "results.levelLine";
            public const string Reward = "results.reward";
            public const string ReasonAccuracy = "results.reasonAccuracy";
            public const string ReasonScore = "results.reasonScore";
            public const string NotCounted = "results.notCounted";
            public const string NewRecord = "results.newRecord";
            public const string BestScore = "results.bestScore";
            public const string BestTime = "results.bestTime";

            /// <summary>Подписи оценки: три звезды, две, одна и незачёт.</summary>
            public const string VerdictPerfect = "results.verdict.perfect";
            public const string VerdictGreat = "results.verdict.great";
            public const string VerdictPassed = "results.verdict.passed";
            public const string VerdictFailed = "results.verdict.failed";
        }

        /// <summary>Меню паузы во время тренировки.</summary>
        public static class Pause {
            public const string Title = "pause.title";
            public const string Subtitle = "pause.subtitle";
            public const string Resume = "pause.resume";
            public const string Restart = "pause.restart";
            public const string Exit = "pause.exit";
        }

        /// <summary>Названия типов испытаний — их показывает и HUD, и архив.</summary>
        public static class LevelType {
            public const string Static = "levelType.static";
            public const string Moving = "levelType.moving";
            public const string Vanishing = "levelType.vanishing";
            public const string Combined = "levelType.combined";
        }

        /// <summary>Названия и описания предметов. Ключи пишутся в ассеты при генерации.</summary>
        public static class Weapon {
            public const string FireRateValue = "weapon.fireRateValue";
            public const string SpreadMinimal = "weapon.spreadMinimal";

            public const string PistolName = "weapon.pistol.name";
            public const string PistolDesc = "weapon.pistol.desc";
            public const string RifleName = "weapon.rifle.name";
            public const string RifleDesc = "weapon.rifle.desc";
            public const string ShotgunName = "weapon.shotgun.name";
            public const string ShotgunDesc = "weapon.shotgun.desc";
            public const string SniperName = "weapon.sniper.name";
            public const string SniperDesc = "weapon.sniper.desc";
        }

        public static class Upgrade {
            public const string SpreadName = "upgrade.spread.name";
            public const string SpreadDesc = "upgrade.spread.desc";
            public const string MagazineName = "upgrade.magazine.name";
            public const string MagazineDesc = "upgrade.magazine.desc";
            public const string ReloadName = "upgrade.reload.name";
            public const string ReloadDesc = "upgrade.reload.desc";
            public const string ComboName = "upgrade.combo.name";
            public const string ComboDesc = "upgrade.combo.desc";
            public const string ScoreName = "upgrade.score.name";
            public const string ScoreDesc = "upgrade.score.desc";
            public const string SlowmoName = "upgrade.slowmo.name";
            public const string SlowmoDesc = "upgrade.slowmo.desc";
            public const string ExtraTimeName = "upgrade.extraTime.name";
            public const string ExtraTimeDesc = "upgrade.extraTime.desc";
        }

        public static class Bonus {
            public const string DoubleScore = "bonus.doubleScore";
            public const string SlowMotion = "bonus.slowMotion";
            public const string Precision = "bonus.precision";
            public const string ExtraTime = "bonus.extraTime";
        }

        /// <summary>Описание эффекта покупки в списке улучшений.</summary>
        public static class UpgradeEffect {
            public const string SpreadDown = "upgradeEffect.spreadDown";
            public const string MagazineUp = "upgradeEffect.magazineUp";
            public const string ReloadDown = "upgradeEffect.reloadDown";
            public const string ComboUp = "upgradeEffect.comboUp";
            public const string ScoreUp = "upgradeEffect.scoreUp";
            public const string TargetSpeedDown = "upgradeEffect.targetSpeedDown";
            public const string ExtraTime = "upgradeEffect.extraTime";
        }

        /// <summary>Названия уровней. Ключ пишется в ассет уровня при генерации.</summary>
        public static class LevelTitle {
            public static readonly string[] Keys = {
                "level.title.01", "level.title.02", "level.title.03", "level.title.04", "level.title.05",
                "level.title.06", "level.title.07", "level.title.08", "level.title.09", "level.title.10",
                "level.title.11", "level.title.12", "level.title.13", "level.title.14", "level.title.15",
                "level.title.16", "level.title.17", "level.title.18", "level.title.19", "level.title.20",
                "level.title.21", "level.title.22", "level.title.23", "level.title.24", "level.title.25"
            };

            public static string Key(int index) => Keys[Mathf.Clamp(index, 0, Keys.Length - 1)];
        }

    }
}