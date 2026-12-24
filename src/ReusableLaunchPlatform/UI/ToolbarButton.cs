using KSP.UI.Screens;
using UnityEngine;

namespace ReusableLaunchPlatform
{
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class ToolbarButton : MonoBehaviour
    {
        private ApplicationLauncherButton button;

        public void Awake()
        {
            DontDestroyOnLoad(this);
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
        }

        private void AddButton()
        {
            if (button != null) return;
            button = ApplicationLauncher.Instance.AddModApplication(
                () => RouteWindow.Visible = true, () => RouteWindow.Visible = false,
                null, null, null, null,
                ApplicationLauncher.AppScenes.SPACECENTER | ApplicationLauncher.AppScenes.VAB
                | ApplicationLauncher.AppScenes.SPH | ApplicationLauncher.AppScenes.FLIGHT
                | ApplicationLauncher.AppScenes.MAPVIEW | ApplicationLauncher.AppScenes.TRACKSTATION,
                GameDatabase.Instance.GetTexture("ReusableLaunchPlatform/Textures/toolbar", false));
        }
    }
}
