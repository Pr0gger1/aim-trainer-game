using System.Collections;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.Progress;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Главное меню.
    ///     Кнопки и их звук наведения описаны разметкой; контроллер подписывает
    ///     их на разделы по перечислению и обновляет сводку прогресса.
    /// </summary>
    public sealed class MainMenuController : ToolkitScreen {
        private GameManager _game;

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            _game = GameManager.Ensure();

            if (!HasRoot) {
                Debug.LogError("[MainMenu] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            if (AudioManager.Exists)
                AudioManager.Instance.PlayMusic("MenuTheme");

            BindHeader(Localization.MainMenu.Title, Localization.MainMenu.Subtitle);
            SetText("version", Localization.T(Localization.MainMenu.Version));

            BindButton("start", Localization.MainMenu.Start, MenuDestination.StartLevel);
            BindButton("levelMap", Localization.MainMenu.LevelMap, MenuDestination.LevelMap);
            BindButton("arsenal", Localization.MainMenu.Arsenal, MenuDestination.Arsenal);
            BindButton("upgrades", Localization.MainMenu.Upgrades, MenuDestination.Upgrades);
            BindButton("settings", Localization.MainMenu.Settings, MenuDestination.Settings);
            BindButton("quit", Localization.MainMenu.Quit, MenuDestination.Quit);

            RefreshSummary(_game);
        }

        private void BindButton(string elementName, string key, MenuDestination destination) {
            Button button = GetButton(elementName);

            if (button == null) {
                LogMissing(elementName);
                return;
            }

            button.text = Localization.T(key);
            button.clicked += () => ToolkitNavigation.Go(destination);
        }

        private void RefreshSummary(GameManager game) {
            if (game?.Database == null)
                return;

            SetText("credits", Localization.F(Localization.Common.Credits, $"{game.Credits:N0}"));
            SetText("stars", Localization.F(Localization.Common.Stars,
                ProgressQuery.EarnedStars(game.Database), game.Database.TotalStars));

            string weapon = game.SelectedWeapon != null
                ? Localization.T(game.SelectedWeapon.displayName).ToUpperInvariant()
                : "—";

            SetText("weapon", Localization.F(Localization.MainMenu.Weapon, weapon));
        }
    }
}
