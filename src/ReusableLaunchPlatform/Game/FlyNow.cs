using System;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// Takes the player to a delivery: to the Space Center, time warp until it arrives, then into
    /// flight as from the Tracking Station. Stopping the warp or going elsewhere calls it off.
    /// </summary>
    internal static class FlyNow
    {
        private const string Save = "persistent";

        // Static so they survive the scene changes.
        private static string orderId;
        // The warp rate last set here, or -1 before the warp starts.
        private static int rateSet;

        private static void Request(DeliveryOrder order)
        {
            orderId = order.id;
            rateSet = -1;
        }

        public static bool IsFor(DeliveryOrder order) => order.id == orderId;

        public static void LeaveEditorFor(DeliveryOrder order)
        {
            ShipConstruct ship = EditorLogic.fetch.ship;
            // What the game does on leaving the VAB, plus a craft file in case the design was unsaved.
            ShipConstruction.SaveShip(ship, "Auto-Saved Ship");
            ShipConstruction.CreateBackup(ship);
            ShipConstruction.ShipManifest = KSP.UI.CrewAssignmentDialog.Instance.GetManifest();
            GamePersistence.SaveGame(Save, HighLogic.SaveFolder, SaveMode.OVERWRITE);

            Request(order);
            HighLogic.LoadScene(GameScenes.SPACECENTER);
        }

        /// <summary>For an order already pending, chosen at the Space Center.</summary>
        public static void FromSpaceCenter(DeliveryOrder order) => Request(order);

        /// <summary>Called outside the editor, after any due delivery has been made.</summary>
        public static void Tick(RouteScenario scenario)
        {
            if (orderId == null) return;
            if (HighLogic.LoadedScene != GameScenes.SPACECENTER)
            {
                orderId = null;
                return;
            }

            DeliveryOrder order = scenario.Orders.Find(o => o.id == orderId);
            if (order == null)
            {
                orderId = null;
                return;
            }

            double wait = order.dueUT - Planetarium.GetUniversalTime();
            if (wait <= 0) return;

            // The rate is set here rather than with TimeWarp.WarpTo, which crawls on short waits.
            if (rateSet >= 0 && TimeWarp.CurrentRateIndex != rateSet)
            {
                orderId = null;
                Log.Notify("Jump called off", "The time warp was changed. The delivery still arrives on schedule.", false);
                return;
            }

            // This is called once a second, so take the fastest rate that will not pass arrival before
            // the next call. Near the end it holds at 10x rather than slowing further, which can
            // overshoot by a few game seconds.
            float[] rates = TimeWarp.fetch.warpRates;
            int index = 2;
            while (index + 1 < rates.Length && rates[index + 1] <= wait) index++;
            if (index != TimeWarp.CurrentRateIndex) TimeWarp.SetRate(index, true);
            rateSet = index;
        }

        /// <summary>Stops the warp for a delivery that will never arrive.</summary>
        public static void Failed(DeliveryOrder order)
        {
            if (!IsFor(order)) return;
            orderId = null;
            TimeWarp.SetRate(0, true);
        }

        public static void Delivered(DeliveryOrder order, ProtoVessel vessel)
        {
            if (order.id != orderId) return;
            orderId = null;
            if (HighLogic.LoadedScene != GameScenes.SPACECENTER) return;

            try
            {
                TimeWarp.SetRate(0, true);
                GamePersistence.SaveGame(Save, HighLogic.SaveFolder, SaveMode.OVERWRITE);
                int index = HighLogic.CurrentGame.flightState.protoVessels
                    .FindIndex(v => v.vesselID == vessel.vesselID);
                if (index >= 0) FlightDriver.StartAndFocusVessel(Save, index);
                else Log.Error("Spawned vessel is missing from the save; not switching to it.");
            }
            catch (Exception e)
            {
                // The delivery itself succeeded, so this must not reach the refund handling.
                Log.Error(e.ToString());
            }
        }
    }
}
