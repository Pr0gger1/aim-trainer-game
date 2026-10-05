using AimTrainer.Audio;
using AimTrainer.Core;
using TMPro;
using UnityEngine;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Главное меню.
    ///     Навигация между разделами задана в сцене постоянными слушателями,
    ///     поэтому в коде остаются запуск музыки и сводка по прогрессу.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour {
        [SerializeField] private TextMeshProUGUI creditsLabel;
        [SerializeField] private TextMeshProUGUI starsLabel;
        [SerializeField] private TextMeshProUGUI weaponLabel;

        private void Start() {
            GameManager game = GameManager.Ensure();

            if (AudioManager.Exists)
                AudioManager.Instance.PlayMusic("MenuTheme");

            RefreshSummary(game);
        }

        private void RefreshSummary(GameManager game) {
            if (game?.Database == null)
                return;

            if (creditsLabel != null)
                creditsLabel.text = Localization.F(Localization.Common.Credits, $"{game.Credits:N0}");

            if (starsLabel != null)
                starsLabel.text = Localization.F(Localization.Common.Stars, game.Database.EarnedStars, game.Database.TotalStars);

            if (weaponLabel != null) {
                string name = game.SelectedWeapon != null
                    ? Localization.T(game.SelectedWeapon.displayName).ToUpperInvariant()
                    : "—";
                
                weaponLabel.text = Localization.F(Localization.MainMenu.Weapon, name);
            }
        }
    }
}