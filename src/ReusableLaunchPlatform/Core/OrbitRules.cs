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

        /// <summary>
        /// Whether a target orbit is close enough to a proven one. The planes' rotation about the axis
        /// is not compared, since that depends only on when the launch is made.
        /// </summary>
        public static bool WithinMargin(double apoapsis, double periapsis, double inclination,
            double targetApoapsis, double targetPeriapsis, double targetInclination,
            double altitudeMargin, double inclinationMargin)
        {
            return System.Math.Abs(targetApoapsis - apoapsis) <= altitudeMargin
                && System.Math.Abs(targetPeriapsis - periapsis) <= altitudeMargin
                && System.Math.Abs(targetInclination - inclination) <= inclinationMargin;
        }
    }
}
