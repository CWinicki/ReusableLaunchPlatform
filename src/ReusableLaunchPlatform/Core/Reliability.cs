using System;

namespace ReusableLaunchPlatform.Core
{
    public enum LaunchOutcome
    {
        Success,
        /// <summary>The craft and the money are lost, the crew survive.</summary>
        Abort,
        /// <summary>Everything aboard is lost.</summary>
        Catastrophe,
    }

    public static class Reliability
    {
        /// <summary>Experience never takes the odds below this share of the starting odds.</summary>
        public const double Floor = 0.25;

        /// <summary>
        /// Odds of a failure after a number of successful deliveries, each of which takes off the
        /// same fraction of what remains. All values are fractions from 0 to 1.
        /// </summary>
        public static double Odds(double startingOdds, int successes, double gain) =>
            startingOdds * Math.Max(Floor, Math.Pow(1 - gain, successes));

        /// <summary>What a random number from 0 up to 1 means at the given odds.</summary>
        public static LaunchOutcome Outcome(double roll, double catastrophe, double abort)
        {
            if (roll < catastrophe) return LaunchOutcome.Catastrophe;
            return roll < catastrophe + abort ? LaunchOutcome.Abort : LaunchOutcome.Success;
        }
    }
}
