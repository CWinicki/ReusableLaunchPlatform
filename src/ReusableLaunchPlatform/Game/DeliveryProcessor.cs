using System;
using System.Linq;

namespace ReusableLaunchPlatform
{
    internal static class DeliveryProcessor
    {
        public static void Tick(RouteScenario scenario)
        {
            double now = Planetarium.GetUniversalTime();
            DeliveryOrder order = scenario.Orders.FirstOrDefault(o => o.dueUT <= now);
            if (order == null || HighLogic.CurrentGame?.flightState == null) return;

            // Removed first: a failing order must not be retried every second.
            scenario.Orders.Remove(order);
            try
            {
                ProtoVessel vessel = OrbitSpawner.Spawn(order);
                Log.Notify("Delivery complete", $"{order.vesselName} is in orbit ({order.routeName}).");
                RouteRecord proven = scenario.Routes.FirstOrDefault(r => r.id == order.routeId);
                if (order.usedPrepaid && proven != null) ProvingCleanup.Remove(proven);
                FlyNow.Delivered(order, vessel);
            }
            catch (Exception e)
            {
                Log.Error(e.ToString());
                Refund(scenario, order);
                Log.Notify("Delivery failed", $"{order.vesselName} was refunded: {e.Message}", false);
            }
        }

        /// <summary>Withdraws a pending order. Nothing has flown yet, so everything comes back.</summary>
        public static void Cancel(RouteScenario scenario, DeliveryOrder order)
        {
            if (!scenario.Orders.Remove(order)) return;
            Refund(scenario, order);
            Log.Notify("Delivery cancelled", $"{order.vesselName} was refunded.");
        }

        private static void Refund(RouteScenario scenario, DeliveryOrder order)
        {
            CrewTransit.Release(order.craft);
            RouteRecord route = scenario.Routes.FirstOrDefault(r => r.id == order.routeId);
            if (order.usedPrepaid && route != null) route.prepaid++;
            Funding.Instance?.AddFunds(order.price, TransactionReasons.VesselRollout);
        }
    }
}
