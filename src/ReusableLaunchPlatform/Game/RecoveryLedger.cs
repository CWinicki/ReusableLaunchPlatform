using System;
using System.Collections.Generic;
using System.Linq;
using KSP.UI.Screens;
using ReusableLaunchPlatform.Core;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// Credits recovered funds to the route whose launch the parts came from. Every part keeps its
    /// launchID, so it does not matter when or how it is recovered.
    /// </summary>
    internal class RecoveryLedger : IDisposable
    {
        private readonly RouteScenario scenario;

        public RecoveryLedger(RouteScenario scenario)
        {
            this.scenario = scenario;
            GameEvents.onVesselRecoveryProcessing.Add(OnStockRecovery);
        }

        public void Dispose() => GameEvents.onVesselRecoveryProcessing.Remove(OnStockRecovery);

        // StageRecovery also raises this event, with a factor of zero, so nothing is counted twice.
        private void OnStockRecovery(ProtoVessel vessel, MissionRecoveryDialog dialog, float factor)
        {
            if (vessel == null || factor <= 0) return;
            foreach (ProtoPartSnapshot part in vessel.GetAllProtoPartsIncludingCargo())
            {
                RouteRecord route = RouteFor(part.launchID);
                if (route != null) route.recovered += Value(part, false) * factor;
            }
        }

        /// <summary>A recovery reported as one sum for the whole vessel.</summary>
        public void CreditLumpSum(ProtoVessel vessel, double refund)
        {
            var values = new Dictionary<RouteRecord, double>();
            double total = 0;
            foreach (ProtoPartSnapshot part in vessel.protoPartSnapshots)
            {
                double value = Value(part, true);
                total += value;
                RouteRecord route = RouteFor(part.launchID);
                if (route == null) continue;
                values.TryGetValue(route, out double sum);
                values[route] = sum + value;
            }
            foreach (KeyValuePair<RouteRecord, double> entry in values)
            {
                double share = Pricing.Share(refund, entry.Value, total);
                entry.Key.recovered += share;
                Log.Info($"Credited {share:F0} to route {entry.Key.name}");
            }
        }

        private RouteRecord RouteFor(uint launchId) => scenario.Routes.FirstOrDefault(r => r.launchId == launchId);

        private static double Value(ProtoPartSnapshot part, bool includeModuleCosts)
        {
            if (part.partInfo == null) return 0;
            ShipConstruction.GetPartCosts(part, includeModuleCosts, part.partInfo, out float dry, out float fuel);
            return Math.Max(0, dry) + Math.Max(0, fuel);
        }
    }
}
