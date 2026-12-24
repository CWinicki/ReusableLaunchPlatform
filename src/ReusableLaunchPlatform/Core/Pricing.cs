using System;

namespace ReusableLaunchPlatform.Core
{
    public static class Pricing
    {
        /// <summary>Funds charged for the launch vehicle on one delivery, before the payload itself.</summary>
        public static double LaunchPrice(double launchCost, double recovered, double recoveryCreditFactor)
        {
            double factor = Math.Max(0, Math.Min(1, recoveryCreditFactor));
            double credit = Math.Max(0, Math.Min(launchCost, recovered)) * factor;
            return Math.Max(0, launchCost - credit);
        }

        /// <summary>
        /// The part of a lump-sum recovery that belongs to a route, in proportion to the value of
        /// the recovered parts that were launched on it.
        /// </summary>
        public static double Share(double refund, double matchingValue, double totalValue)
        {
            if (totalValue <= 0 || refund <= 0) return 0;
            return refund * Math.Max(0, Math.Min(1, matchingValue / totalValue));
        }
    }
}
