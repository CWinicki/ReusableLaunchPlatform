using System;
using System.Collections.Generic;
using System.Linq;

namespace ReusableLaunchPlatform
{
    /// <summary>Creates an ordered craft as a new vessel on its certified orbit.</summary>
    internal static class OrbitSpawner
    {
        private const double Clearance = 5000;
        private static readonly Random Random = new Random();

        public static ProtoVessel Spawn(DeliveryOrder order)
        {
            string missing = order.craft.GetNodes("PART")
                .Select(p => p.GetValue("name"))
                .FirstOrDefault(name => PartLoader.getPartInfoByName(name) == null);
            if (missing != null) throw new InvalidOperationException("part " + missing + " is no longer installed.");

            CelestialBody body = FlightGlobals.GetBodyByName(order.body);
            if (body == null) throw new InvalidOperationException("Unknown body " + order.body);
            Orbit orbit = order.targetId == "" ? null : Rendezvous.Plan(order, FlyNow.IsFor(order));
            if (orbit == null)
            {
                order.targetId = "";
                orbit = FreeOrbit(order, body);
            }

            var used = new HashSet<uint>();
            uint missionId = (uint)Guid.NewGuid().GetHashCode();
            uint launchId = HighLogic.CurrentGame.launchID++;

            ConfigNode[] parts = order.craft.GetNodes("PART").Select(p => p.CreateCopy()).ToArray();
            uint rootId = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                uint flightId;
                do flightId = ShipConstruction.GetUniqueFlightID(HighLogic.CurrentGame.flightState);
                while (!used.Add(flightId));
                if (i == 0) rootId = flightId;
                parts[i].SetValue("uid", flightId.ToString(), true);
                parts[i].SetValue("mid", missionId.ToString(), true);
                parts[i].SetValue("launchID", launchId.ToString(), true);
            }

            // A kerbal no longer on the roster is left out rather than loaded as an empty entry.
            foreach (ConfigNode part in parts)
            {
                string[] names = part.GetValues("crew");
                part.RemoveValues("crew");
                foreach (string name in names.Where(CrewTransit.Exists))
                    part.AddValue("crew", name);
            }
            CrewTransit.Board(order.craft);

            var type = (VesselType)Enum.Parse(typeof(VesselType), order.craft.GetValue("type"));
            ConfigNode vessel = ProtoVessel.CreateVesselNode(order.vesselName, type, orbit, 0, parts);
            vessel.SetValue("ref", rootId.ToString(), true);
            vessel.SetValue("stg", order.craft.GetValue("stage"), true);
            vessel.SetValue("met", "0", true);

            // Loads the vessel and announces it, so contracts see it like any new launch.
            return HighLogic.CurrentGame.AddVessel(vessel);
        }

        /// <summary>A random place on the orbit that is not on top of another vessel.</summary>
        private static Orbit FreeOrbit(DeliveryOrder order, CelestialBody body)
        {
            double now = Planetarium.GetUniversalTime();
            Orbit orbit = null;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                orbit = new Orbit(order.inclination, order.eccentricity, order.semiMajorAxis,
                    Random.NextDouble() * 360, Random.NextDouble() * 360,
                    Random.NextDouble() * 2 * Math.PI, now, body);
                Vector3d position = orbit.getPositionAtUT(now);
                if (FlightGlobals.Vessels.All(v => v.mainBody != body
                    || Vector3d.Distance(v.orbit.getPositionAtUT(now), position) > Clearance))
                    break;
            }
            return orbit;
        }
    }
}
