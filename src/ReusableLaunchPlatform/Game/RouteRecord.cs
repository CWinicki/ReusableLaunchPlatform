using System;
using ReusableLaunchPlatform.Core;

namespace ReusableLaunchPlatform
{
    internal enum RouteStatus { Proving, Certified }

    /// <summary>A proving flight and, once it reaches orbit, the certificate it earned.</summary>
    internal class RouteRecord
    {
        [Persistent] public string id = Guid.NewGuid().ToString("N");
        [Persistent] public string name = "";
        [Persistent] public RouteStatus status = RouteStatus.Proving;
        [Persistent] public uint launchId;
        [Persistent] public double launchUT;
        [Persistent] public double duration;
        [Persistent] public double launchCost;
        [Persistent] public double recovered;

        [Persistent] public double payloadMass;
        [Persistent] public double diameter;
        [Persistent] public double height;

        /// <summary>Deliveries with no launch charge, earned by the proving flight that carried only a Mock Payload.</summary>
        [Persistent] public int prepaid;

        [Persistent] public string body = "";
        [Persistent] public double inclination;
        [Persistent] public double eccentricity;
        [Persistent] public double semiMajorAxis;
        [Persistent] public double apoapsis;
        [Persistent] public double periapsis;

        // Not saved: progress of the current flight.
        public double stableSince = -1;
        public string hint = "Launched. Reach orbit and release the Mock Payload.";

        public Envelope Envelope => new Envelope(payloadMass, diameter, height);

        public double LaunchPrice => Pricing.LaunchPrice(launchCost, recovered, Settings.RecoveryCreditFactor)
            * LaunchDifficulty.Current.PriceMultiplier;

        /// <summary>Deliveries that have arrived, which can improve the route's reliability.</summary>
        [Persistent] public int successes;
    }
}
