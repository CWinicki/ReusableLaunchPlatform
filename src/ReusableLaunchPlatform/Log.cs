using KSP.UI.Screens;
using UnityEngine;

namespace ReusableLaunchPlatform
{
    internal static class Log
    {
        private const string Prefix = "[ReusableLaunchPlatform] ";

        public static void Info(string message) => Debug.Log(Prefix + message);

        public static void Error(string message) => Debug.LogError(Prefix + message);

        /// <summary>Tell the player something, both on screen and in the message inbox.</summary>
        public static void Notify(string title, string message, bool good = true)
        {
            Info(title + ": " + message);
            ScreenMessages.PostScreenMessage(title + ": " + message, 8f, ScreenMessageStyle.UPPER_CENTER);
            if (MessageSystem.Instance != null)
            {
                MessageSystem.Instance.AddMessage(new MessageSystem.Message(title, message,
                    good ? MessageSystemButton.MessageButtonColor.GREEN : MessageSystemButton.MessageButtonColor.ORANGE,
                    good ? MessageSystemButton.ButtonIcons.COMPLETE : MessageSystemButton.ButtonIcons.ALERT));
            }
        }
    }
}
