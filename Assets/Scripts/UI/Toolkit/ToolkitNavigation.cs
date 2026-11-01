using AimTrainer.Core;

namespace AimTrainer.UI.Toolkit {
    /// <summary>Разделы приложения, в которые ведёт навигация.</summary>
    public enum MenuDestination {
        MainMenu, LevelMap, Arsenal,
        Upgrades, Settings, StartLevel,
        StartNextLevel, 
        ReloadLevel, Quit
    }

    /// <summary>
    ///     Переход между разделами по смыслу, а не по имени сцены.
    ///
    ///     Раньше маршрут хранил компонент NavigationButton на каждом объекте
    ///     сцены: ссылка молча разрывалась при переносе кнопки или переименовании
    ///     объекта. Здесь маршрут задаётся перечислением в одном месте, поэтому
    ///     новая кнопка не может повести в никуда.
    /// </summary>
    public static class ToolkitNavigation {
        public static void Go(MenuDestination destination) {
            GameManager game = GameManager.Ensure();

            switch (destination) {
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
                case MenuDestination.Quit:
                    game.QuitApplication();
                    break;
                case MenuDestination.StartNextLevel:
                    game.GoToNextLevel();
                    break;
            }
        }
    }
}
