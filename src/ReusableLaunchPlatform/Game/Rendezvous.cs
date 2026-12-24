using System;
using System.Collections.Generic;
using System.Linq;
using ReusableLaunchPlatform.Core;

namespace ReusableLaunchPlatform
{
    /// <summary>A vessel in orbit that a delivery could be sent to.</summary>
    internal class RendezvousTarget
    {
        public string Id;
        public string Name;
        public Orbit Orbit;
    }

    /// <summary>Choosing a vessel to deliver to, and working out the orbit that brings the craft to it.</summary>
    internal static class Rendezvous
    {
        private const double ApproachSeconds = 120;
        private const double ApproachSpeed = 8;
        private const double MissDistance = 150;
        private const double ParkDistance = 500;
        // How close to some other vessel a new craft may appear.
        private const double Clearance = 100;

        /// <summary>Vessels in the save that are in a stable orbit.</summary>
        public static List<RendezvousTarget> All()
        {
            var targets = new List<RendezvousTarget>();
            FlightState state = HighLogic.CurrentGame?.flightState;
            if (state == null) return targets;

            // In flight the saved list is only as recent as the last save.
            if (HighLogic.LoadedSceneIsFlight)
            {
                foreach (Vessel vessel in FlightGlobals.Vessels)
                    if (vessel.situation == Vessel.Situations.ORBITING && IsCraft(vessel.vesselType))
                        Add(targets, vessel.id, vessel.vesselName, vessel.orbit);
            }
            else
            {
                foreach (ProtoVessel vessel in state.protoVessels)
                {
                    // A spent Mock Payload is not worth delivering to.
                    if (vessel.situation != Vessel.Situations.ORBITING || !IsCraft(vessel.vesselType)
                        || vessel.protoPartSnapshots.All(p => p.partName == ModuleMockPayload.PartName)) continue;
                    Add(targets, vessel.vesselID, vessel.vesselName, vessel.orbitSnapShot.Load());
                }
            }
            return targets;
        }

        private static bool IsCraft(VesselType type) =>
            type == VesselType.Ship || type == VesselType.Station || type == VesselType.Probe
            || type == VesselType.Relay || type == VesselType.Lander || type == VesselType.Rover
            || type == VesselType.Base || type == VesselType.Plane;

        private static void Add(List<RendezvousTarget> targets, Guid id, string name, Orbit orbit) =>
            targets.Add(new RendezvousTarget { Id = id.ToString("N"), Name = name, Orbit = orbit });

        /// <summary>Whether the target is close enough to the orbit the route has proven it can reach.</summary>
        public static bool InReach(RendezvousTarget target, string bodyName, double semiMajorAxis,
            double eccentricity, double inclination)
        {
            CelestialBody body = target.Orbit.referenceBody;
            return body.bodyName == bodyName
                && target.Orbit.PeA > body.atmosphereDepth + Settings.OrbitMargin
                && OrbitRules.WithinMargin(
                    semiMajorAxis * (1 + eccentricity) - body.Radius,
                    semiMajorAxis * (1 - eccentricity) - body.Radius,
                    inclination,
                    target.Orbit.ApA, target.Orbit.PeA, target.Orbit.inclination,
                    Settings.RendezvousAltitudeMargin, Settings.RendezvousInclinationMargin);
        }

        /// <summary>
        /// The orbit for an order with a target, or null (after telling the player) if the target can
        /// no longer be reached. A player who is there to brake gets a craft that passes the target in
        /// two minutes; otherwise it is left holding position nearby, so it cannot drift away.
        /// </summary>
        public static Orbit Plan(DeliveryOrder order, bool playerWillBeThere)
        {
            RendezvousTarget target = All().FirstOrDefault(t => t.Id == order.targetId);
            if (target == null || !InReach(target, order.body, order.semiMajorAxis, order.eccentricity,
                order.inclination))
            {
                Log.Notify("Rendezvous missed", $"{order.targetName} is gone or has moved too far. " +
                    $"{order.vesselName} is being delivered to the route's own orbit.", false);
                return null;
            }

            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            bool approach = playerWillBeThere || (active != null && active.mainBody == target.Orbit.referenceBody
                && Vector3d.Distance(active.orbit.getPositionAtUT(Planetarium.GetUniversalTime()),
                    target.Orbit.getPositionAtUT(Planetarium.GetUniversalTime())) < 2500);

            double now = Planetarium.GetUniversalTime();
            Orbit orbit = null;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                orbit = approach ? Approach(target.Orbit, now, attempt) : Park(target.Orbit, now, attempt);
                if (IsClear(orbit, now)) break;
            }
            return orbit;
        }

        /// <summary>Selects the target of a delivered craft the first time the player flies it.</summary>
        public static void SelectTarget(Dictionary<string, string> autoTargets)
        {
            Vessel active = FlightGlobals.ActiveVessel;
            if (active == null) return;
            string id = active.id.ToString("N");
            if (!autoTargets.TryGetValue(id, out string targetId)) return;

            // Once only, so that the player's own choice of target is left alone afterwards.
            autoTargets.Remove(id);
            Vessel target = FlightGlobals.Vessels.Find(v => v.id.ToString("N") == targetId);
            if (target != null) FlightGlobals.fetch.SetVesselTarget(target);
        }

        // At the meeting time the craft is beside the target (further from the body), moving along the
        // orbit slightly faster. That makes it the closest point of the pass.
        private static Orbit Approach(Orbit target, double now, int attempt)
        {
            double meet = now + ApproachSeconds;
            Vector3d position = target.getRelativePositionAtUT(meet);
            Vector3d velocity = target.getOrbitalVelocityAtUT(meet);
            Vector3d along = velocity.normalized;
            Vector3d up = (position - along * Vector3d.Dot(position, along)).normalized;

            var orbit = new Orbit();
            orbit.UpdateFromStateVectors(position + up * (MissDistance + 100 * attempt),
                velocity + along * ApproachSpeed, target.referenceBody, meet);
            return orbit;
        }

        // The target's own orbit, a fraction of a second behind it.
        private static Orbit Park(Orbit target, double now, int attempt)
        {
            double speed = target.getOrbitalVelocityAtUT(now).magnitude;
            double then = now - (ParkDistance + 200 * attempt) / speed;

            var orbit = new Orbit();
            orbit.UpdateFromStateVectors(target.getRelativePositionAtUT(then),
                target.getOrbitalVelocityAtUT(then), target.referenceBody, now);
            return orbit;
        }

        private static bool IsClear(Orbit orbit, double now)
        {
            Vector3d position = orbit.getPositionAtUT(now);
            return FlightGlobals.Vessels.All(v => v.mainBody != orbit.referenceBody
                || Vector3d.Distance(v.orbit.getPositionAtUT(now), position) > Clearance);
        }
    }
}
