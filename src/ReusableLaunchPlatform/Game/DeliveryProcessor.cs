using System;
using System.Collections.Generic;
using System.Linq;
using ReusableLaunchPlatform.Core;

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
            RouteRecord proven = scenario.Routes.FirstOrDefault(r => r.id == order.routeId);
            try
            {
                LaunchDifficulty difficulty = LaunchDifficulty.Current;
                int successes = proven?.successes ?? 0;
                LaunchOutcome outcome = Reliability.Outcome(order.roll,
                    difficulty.CatastropheOdds(successes), difficulty.FailureOdds(successes));
                if (outcome != LaunchOutcome.Success)
                {
                    Lose(order, outcome);
                    if (order.usedPrepaid && proven != null) ProvingCleanup.Remove(proven);
                    return;
                }

                ProtoVessel vessel = OrbitSpawner.Spawn(order);
                if (order.targetId != "")
                    scenario.AutoTargets[vessel.vesselID.ToString("N")] = order.targetId;
                Log.Notify("Delivery complete", $"{order.vesselName} is in orbit ({order.routeName}).");
                if (proven != null) proven.successes++;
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

        // A failed launch: nothing arrives and nothing is refunded.
        private static void Lose(DeliveryOrder order, LaunchOutcome outcome)
        {
            FlyNow.Failed(order);
            if (outcome == LaunchOutcome.Abort)
            {
                CrewTransit.Release(order.craft);
                Log.Notify("Launch failed", $"{order.vesselName} was lost on the way up ({order.routeName}). " +
                    "Any crew returned safely. Nothing is refunded.", false);
                return;
            }

            List<string> dead = CrewTransit.Kill(order.craft);
            Log.Notify("Catastrophic launch failure", $"{order.vesselName} was destroyed ({order.routeName}). " +
                (dead.Count == 0 ? "Nobody was aboard." : "Killed: " + string.Join(", ", dead) + "."), false);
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
