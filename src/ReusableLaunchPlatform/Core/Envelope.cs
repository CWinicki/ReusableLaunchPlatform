using System;

namespace ReusableLaunchPlatform.Core
{
    /// <summary>The largest payload a route is certified for: mass in tonnes, size in metres.</summary>
    public struct Envelope
    {
        public const double MassTolerance = 0.001;
        public const double SizeTolerance = 0.05;

        public double Mass;
        public double Diameter;
        public double Height;

        public Envelope(double mass, double diameter, double height)
        {
            Mass = mass;
            Diameter = diameter;
            Height = height;
        }

        public bool FitsMass(double mass) => mass <= Mass + MassTolerance;

        /// <summary>
        /// Whether a box of the given extents fits the cylinder. The craft may be turned so that
        /// any one of its axes points up; the other two must each be within the diameter.
        /// </summary>
        public bool FitsSize(double x, double y, double z) =>
            FitsUpright(y, x, z) || FitsUpright(x, y, z) || FitsUpright(z, x, y);

        private bool FitsUpright(double height, double a, double b) =>
            height <= Height + SizeTolerance && Math.Max(a, b) <= Diameter + SizeTolerance;
    }
}
