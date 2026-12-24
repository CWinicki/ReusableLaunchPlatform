namespace ReusableLaunchPlatform
{
    /// <summary>Values from the REUSABLELAUNCHPLATFORM node in Settings.cfg.</summary>
    internal static class Settings
    {
        public static bool InstantDelivery { get; private set; }
        public static bool DebugTools { get; private set; }
        public static double OrbitMargin { get; private set; } = 1000;
        public static double RecoveryCreditFactor { get; private set; } = 1;
        public static double RendezvousAltitudeMargin { get; private set; } = 20000;
        public static double RendezvousInclinationMargin { get; private set; } = 2;

        public static void Load()
        {
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("REUSABLELAUNCHPLATFORM"))
            {
                bool flag = false;
                double number = 0;
                if (node.TryGetValue("instantDelivery", ref flag)) InstantDelivery = flag;
                if (node.TryGetValue("debugTools", ref flag)) DebugTools = flag;
                if (node.TryGetValue("orbitMargin", ref number)) OrbitMargin = number;
                if (node.TryGetValue("recoveryCreditFactor", ref number)) RecoveryCreditFactor = number;
                if (node.TryGetValue("rendezvousAltitudeMargin", ref number)) RendezvousAltitudeMargin = number;
                if (node.TryGetValue("rendezvousInclinationMargin", ref number)) RendezvousInclinationMargin = number;
            }
        }
    }
}
