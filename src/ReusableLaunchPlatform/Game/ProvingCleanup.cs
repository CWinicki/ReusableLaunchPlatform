using System;
using System.Linq;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// Removes the spent mock payload from orbit once the first delivery on its route arrives, so
    /// that the prepaid delivery stands in for what the proving flight carried.
    /// </summary>
    internal static class ProvingCleanup
    {
        public static void Remove(RouteRecord route)
        {
            try
            {
                Vessel vessel = FlightGlobals.Vessels.FirstOrDefault(v =>
                    v.protoVessel != null && v.protoVessel.protoPartSnapshots.Any(
                        p => p.partName == ModuleMockPayload.PartName && p.launchID == route.launchId));
                if (vessel == null) return;

                string keep = ReasonToKeep(vessel, route.launchId);
                if (keep != null)
                {
                    Log.Notify("Mock payload left in orbit", $"{vessel.GetDisplayName()} {keep}.");
                    return;
                }

                string name = vessel.GetDisplayName();
                HighLogic.CurrentGame.flightState.protoVessels.Remove(vessel.protoVessel);
                vessel.Die();
                Log.Info("Removed the proving vessel " + name);
            }
            catch (Exception e)
            {
                // The delivery has already happened, so this must not reach the refund handling.
                Log.Error(e.ToString());
            }
        }

        // Only ever delete something that is clearly just the leftover ballast.
        private static string ReasonToKeep(Vessel vessel, uint launchId)
        {
            var parts = vessel.protoVessel.protoPartSnapshots;
            if (vessel.loaded) return "is nearby";
            if (vessel.protoVessel.GetVesselCrew().Count > 0) return "has crew aboard";
            if (parts.Any(p => p.launchID != launchId)) return "has something from another launch docked to it";
            if (parts.Any(p => p.modules.Any(m => m.moduleName == "ModuleCommand"))) return "has a command module or probe core";
            return null;
        }
    }
}
