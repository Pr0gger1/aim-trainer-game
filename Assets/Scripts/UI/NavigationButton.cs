using AimTrainer.Core;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI
{
    /// <summary>Разделы приложения, в которые ведёт навигация.</summary>
    public enum MenuDestination
    {
        MainMenu,
        LevelMap,
        Arsenal,
        Upgrades,
        Settings,
        StartLevel,
        ReloadLevel,
        Quit
    }

    /// <summary>
    /// Кнопка навигации между разделами.
    /// Переход задаётся перечислением, поэтому ссылка не может разорваться
    /// при переносе сцены или переименовании объекта.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class NavigationButton : MonoBehaviour
    {
        [SerializeField] private MenuDestination destination = MenuDestination.MainMenu;

        public MenuDestination Destination => destination;

        public void SetDestination(MenuDestination value) => destination = value;

        private void Awake()
        {
            Button button = GetComponent<Button>();
            if (button != null)
                button.onClick.AddListener(Navigate);
        }

        private void Navigate()
        {
            GameManager game = GameManager.Ensure();

            switch (destination)
            {
                case MenuDestination.MainMenu:
                    game.GoToMainMenu();
                    break;
                case MenuDestination.LevelMap:
                    game.GoToLevelMap();
                    break;
                case MenuDestination.Arsenal:
                    game.GoToArsenal();
                    break;
                case MenuDestination.Upgrades:
                    game.GoToUpgrades();
                    break;
                case MenuDestination.Settings:
                    game.GoToSettings();
                    break;
                case MenuDestination.StartLevel:
                    game.StartSelectedLevel();
                    break;
                case MenuDestination.ReloadLevel:
                    game.ReloadLevel();
                    break;
                default:
                    game.QuitApplication();
                    break;
            }
        }
    }
}