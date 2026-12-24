namespace ReusableLaunchPlatform.Core
{
    public static class OrbitRules
    {
        /// <summary>A closed orbit that stays clear of the atmosphere and inside the sphere of influence.</summary>
        public static bool IsStable(double periapsisAltitude, double apoapsisRadius, double eccentricity,
            double atmosphereDepth, double margin, double sphereOfInfluence)
        {
            return eccentricity >= 0 && eccentricity < 1
                && periapsisAltitude > atmosphereDepth + margin
                && apoapsisRadius < sphereOfInfluence;
        }
    }
}
