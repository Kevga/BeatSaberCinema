using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.MenuButtons;

namespace BeatSaberCinema
{
    internal static class SettingsUI
    {
        private static readonly MenuButton MenuButton = new MenuButton("Cinema", "Cinema Settings", ShowFlow);

        private static SettingsFlowCoordinator? _flowCoordinator;
        private static MenuButtons? _registeredMenuButtons;

        public static void CreateMenu()
        {
            var menuButtons = MenuButtons.Instance;
            menuButtons.RegisterButton(MenuButton);
            _registeredMenuButtons = menuButtons;
        }

        public static void RemoveMenu()
        {
            // The game may quit before the menu container has been created.
            _registeredMenuButtons?.UnregisterButton(MenuButton);
            _registeredMenuButtons = null;
        }

        private static void ShowFlow()
        {
            if (_flowCoordinator == null)
            {
                _flowCoordinator = BeatSaberUI.CreateFlowCoordinator<SettingsFlowCoordinator>();
            }

            BeatSaberUI.MainFlowCoordinator.PresentFlowCoordinator(_flowCoordinator);
        }
    }
}