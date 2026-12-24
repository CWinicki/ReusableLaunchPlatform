using System;
using System.Collections.Generic;
using System.Linq;
using ReusableLaunchPlatform.Core;

namespace ReusableLaunchPlatform
{
    /// <summary>Watches proving flights: starts them at launch and certifies them in orbit.</summary>
    internal class ProvingRunTracker : IDisposable
    {
        private const double StableSeconds = 10;

        private class Candidate
        {
            public string name;
            public uint launchId;
            public double cost;
            public double mass, diameter, height;
        }

        private readonly RouteScenario scenario;
        private readonly Dictionary<Guid, Candidate> onPad = new Dictionary<Guid, Candidate>();

        public ProvingRunTracker(RouteScenario scenario)
        {
            this.scenario = scenario;
            GameEvents.onVesselSituationChange.Add(OnSituationChange);
            GameEvents.onVesselRecovered.Add(OnVesselRecovered);
            GameEvents.onPartDie.Add(OnPartDie);
        }

        public void Dispose()
        {
            GameEvents.onVesselSituationChange.Remove(OnSituationChange);
            GameEvents.onVesselRecovered.Remove(OnVesselRecovered);
            GameEvents.onPartDie.Remove(OnPartDie);
        }

        public void Tick()
        {
            Vessel active = FlightGlobals.ActiveVessel;
            if (active != null && active.situation == Vessel.Situations.PRELAUNCH) Observe(active);

            foreach (RouteRecord route in scenario.Routes.Where(r => r.status == RouteStatus.Proving).ToList())
            {
                if (CheatsActive())
                {
                    Log.Notify("Proving flight void", route.name + ": cheats were switched on.", false);
                    scenario.Routes.Remove(route);
                    continue;
                }
                Check(route);
            }
        }

        private static bool CheatsActive() =>
            CheatOptions.InfinitePropellant || CheatOptions.InfiniteElectricity || CheatOptions.NoCrashDamage
            || CheatOptions.UnbreakableJoints || CheatOptions.IgnoreMaxTemperature;

        /// <summary>Remember what is standing on the pad, so it can be recorded when it leaves.</summary>
        private void Observe(Vessel vessel)
        {
            List<Part> mocks = vessel.parts
                .Where(p => p.partInfo.name == ModuleMockPayload.PartName).ToList();
            if (mocks.Count != 1)
            {
                onPad.Remove(vessel.id);
                return;
            }

            Part part = mocks[0];
            var module = part.FindModuleImplementing<ModuleMockPayload>();
            double cost = VesselCost(vessel);
            // Keep the highest value seen, so burning fuel on the clamps cannot make the route cheaper.
            if (onPad.TryGetValue(vessel.id, out Candidate earlier)) cost = Math.Max(cost, earlier.cost);

            onPad[vessel.id] = new Candidate
            {
                name = vessel.GetDisplayName(),
                launchId = part.launchID,
                cost = cost,
                mass = module.payloadMass,
                diameter = module.diameter,
                height = module.height,
            };
        }

        private static double VesselCost(Vessel vessel)
        {
            double total = 0;
            foreach (Part part in vessel.parts)
            {
                float baseCost = part.partInfo.cost;
                total += baseCost + part.GetModuleCosts(baseCost, ModifierStagingSituation.CURRENT);
                foreach (PartResource resource in part.Resources)
                    total -= (resource.maxAmount - resource.amount) * resource.info.unitCost;
            }
            return total;
        }

        private void OnSituationChange(GameEvents.HostedFromToAction<Vessel, Vessel.Situations> change)
        {
            if (change.from != Vessel.Situations.PRELAUNCH) return;
            Vessel vessel = change.host;
            if (vessel.parts.Count(p => p.partInfo.name == ModuleMockPayload.PartName) > 1)
                Log.Notify("Not a proving flight", "Carry only one Mock Payload to certify a route.", false);
            if (!onPad.ContainsKey(vessel.id)) Observe(vessel);
            if (!onPad.TryGetValue(vessel.id, out Candidate candidate)) return;
            onPad.Remove(vessel.id);

            if (CheatsActive() || scenario.Routes.Any(r => r.launchId == candidate.launchId)) return;

            scenario.Routes.Add(new RouteRecord
            {
                name = candidate.name,
                launchId = candidate.launchId,
                launchUT = Planetarium.GetUniversalTime(),
                launchCost = candidate.cost,
                payloadMass = candidate.mass,
                diameter = candidate.diameter,
                height = candidate.height,
            });
            Log.Notify("Proving flight started", candidate.name);
        }

        private static bool IsMockPayload(ProtoPartSnapshot part, uint launchId) =>
            part.partName == ModuleMockPayload.PartName && part.launchID == launchId;

        private static Vessel FindMockPayloadVessel(uint launchId)
        {
            foreach (Vessel vessel in FlightGlobals.Vessels)
            {
                bool found = vessel.loaded
                    ? vessel.parts.Any(p => p.partInfo.name == ModuleMockPayload.PartName && p.launchID == launchId)
                    : vessel.protoVessel.protoPartSnapshots.Any(p => IsMockPayload(p, launchId));
                if (found) return vessel;
            }
            return null;
        }

        private static bool HasEngines(Vessel vessel) => vessel.loaded
            ? vessel.parts.Any(p => p.FindModuleImplementing<ModuleEngines>() != null)
            : vessel.protoVessel.protoPartSnapshots.Any(
                p => p.modules.Any(m => m.moduleName.StartsWith("ModuleEngines")));

        private void Check(RouteRecord route)
        {
            Vessel vessel = FindMockPayloadVessel(route.launchId);
            if (vessel == null)
            {
                route.hint = "The mock payload is not in this save any more. Discard this flight.";
                route.stableSince = -1;
                return;
            }

            Orbit orbit = vessel.orbit;
            CelestialBody body = orbit.referenceBody;
            double now = Planetarium.GetUniversalTime();
            string waiting = null;

            if (!body.isHomeWorld)
                waiting = "The mock payload must be in orbit of the home planet.";
            else if (HasEngines(vessel))
                waiting = "Separate the mock payload from every engine.";
            else if (vessel.situation != Vessel.Situations.ORBITING
                || !OrbitRules.IsStable(orbit.PeA, orbit.ApR, orbit.eccentricity,
                    body.atmosphereDepth, Settings.OrbitMargin, body.sphereOfInfluence))
                waiting = $"Raise periapsis above {(body.atmosphereDepth + Settings.OrbitMargin) / 1000:F0} km.";

            if (waiting != null)
            {
                route.hint = waiting;
                route.stableSince = -1;
                return;
            }

            if (route.stableSince < 0) route.stableSince = now;
            route.hint = "In orbit. Confirming...";
            if (now - route.stableSince < StableSeconds) return;

            route.status = RouteStatus.Certified;
            route.prepaid = 1;
            route.duration = route.stableSince - route.launchUT;
            route.body = body.bodyName;
            route.inclination = orbit.inclination;
            route.eccentricity = orbit.eccentricity;
            route.semiMajorAxis = orbit.semiMajorAxis;
            route.apoapsis = orbit.ApA;
            route.periapsis = orbit.PeA;
            Log.Notify("Route certified",
                $"{route.name}: up to {route.payloadMass:F1} t, {route.diameter:F2} m x {route.height:F2} m, " +
                $"to {route.periapsis / 1000:F0} x {route.apoapsis / 1000:F0} km.");
        }

        private void Forget(Func<RouteRecord, bool> lost, string reason)
        {
            foreach (RouteRecord route in scenario.Routes
                .Where(r => r.status == RouteStatus.Proving && lost(r)).ToList())
            {
                scenario.Routes.Remove(route);
                Log.Notify("Proving flight ended", route.name + ": " + reason, false);
            }
        }

        private void OnVesselRecovered(ProtoVessel vessel, bool quick) =>
            Forget(r => vessel.protoPartSnapshots.Any(p => IsMockPayload(p, r.launchId)), "the mock payload was recovered.");

        private void OnPartDie(Part part)
        {
            if (part.partInfo == null || part.partInfo.name != ModuleMockPayload.PartName) return;
            // Parts are also torn down on scene changes; only a real destruction counts.
            if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ready)
                Forget(r => r.launchId == part.launchID, "the mock payload was destroyed.");
        }
    }
}
