using System;
using System.Collections.Generic;
using System.Linq;

namespace ReusableLaunchPlatform
{
    /// <summary>Decides whether the craft in the editor can fly a route, and takes the order.</summary>
    internal static class OrderDesk
    {
        public static double Price(RouteRecord route, PayloadInspector payload) =>
            (route.prepaid > 0 ? 0 : route.LaunchPrice) + payload.Cost;

        public static List<string> Problems(RouteRecord route, PayloadInspector payload)
        {
            var problems = new List<string>(payload.Problems);
            if (!route.Envelope.FitsMass(payload.Mass))
                problems.Add($"Too heavy: {payload.Mass:F2} t of {route.payloadMass:F1} t.");
            if (!route.Envelope.FitsSize(payload.Size.x, payload.Size.y, payload.Size.z))
                problems.Add($"Too large: {payload.Size.x:F2} x {payload.Size.y:F2} x {payload.Size.z:F2} m.");
            problems.AddRange(CrewTransit.Problems(payload.Crew));
            if (Funding.Instance != null && Funding.Instance.Funds < Price(route, payload))
                problems.Add("Not enough funds.");
            return problems;
        }

        public static void Place(RouteScenario scenario, RouteRecord route, bool fly,
            RendezvousTarget target = null)
        {
            PayloadInspector payload = PayloadInspector.Inspect();
            if (payload == null || Problems(route, payload).Count > 0) return;

            try
            {
                DeliveryOrder order = Create(route, payload);
                order.dueUT = Planetarium.GetUniversalTime() + (Settings.InstantDelivery ? 0 : route.duration);
                if (target != null)
                {
                    order.targetId = target.Id;
                    order.targetName = target.Name;
                }
                order.roll = new Random().NextDouble();
                // Charged only once the craft has been captured successfully.
                Funding.Instance?.AddFunds(-order.price, TransactionReasons.VesselRollout);
                scenario.Orders.Add(order);
                if (order.usedPrepaid) route.prepaid--;
                CrewTransit.Hold(payload.Crew);
                Log.Notify("Delivery ordered", $"{order.vesselName} for {order.price:N0} funds.");
                if (fly) FlyNow.LeaveEditorFor(order);
            }
            catch (Exception e)
            {
                Log.Error(e.ToString());
                Log.Notify("Order failed", "Check the pending deliveries and your funds. See KSP.log.", false);
            }
        }

        private static DeliveryOrder Create(RouteRecord route, PayloadInspector payload) => new DeliveryOrder
        {
            vesselName = payload.Name,
            routeName = route.name,
            routeId = route.id,
            usedPrepaid = route.prepaid > 0,
            price = Price(route, payload),
            body = route.body,
            inclination = route.inclination,
            eccentricity = route.eccentricity,
            semiMajorAxis = route.semiMajorAxis,
            craft = VesselSnapshotter.Snapshot(EditorLogic.fetch.ship, payload.Crew),
        };

        /// <summary>Test aid: put the editor craft straight into a 100 km orbit for free.</summary>
        public static void DebugSpawn(RouteScenario scenario)
        {
            PayloadInspector payload = PayloadInspector.Inspect();
            if (payload == null)
            {
                Log.Notify("Debug spawn", "There is no craft in the editor.", false);
                return;
            }
            var unavailable = CrewTransit.Problems(payload.Crew).FirstOrDefault();
            if (unavailable != null)
            {
                Log.Notify("Debug spawn", unavailable, false);
                return;
            }
            try
            {
                CelestialBody home = FlightGlobals.GetHomeBody();
                var order = new DeliveryOrder
                {
                    vesselName = payload.Name,
                    routeName = "debug",
                    dueUT = Planetarium.GetUniversalTime(),
                    body = home.bodyName,
                    semiMajorAxis = home.Radius + 100000,
                    craft = VesselSnapshotter.Snapshot(EditorLogic.fetch.ship, payload.Crew),
                };
                scenario.Orders.Add(order);
                CrewTransit.Hold(payload.Crew);
                FlyNow.LeaveEditorFor(order);
            }
            catch (Exception e)
            {
                Log.Error(e.ToString());
                Log.Notify("Debug spawn failed", e.Message + " See KSP.log.", false);
            }
        }
    }
}
