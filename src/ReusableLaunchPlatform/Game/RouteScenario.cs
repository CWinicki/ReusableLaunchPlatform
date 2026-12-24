using System;
using System.Collections.Generic;

namespace ReusableLaunchPlatform
{
    /// <summary>Owns the mod's data in the save game and drives everything that happens over time.</summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames,
        GameScenes.SPACECENTER, GameScenes.EDITOR, GameScenes.FLIGHT, GameScenes.TRACKSTATION)]
    public class RouteScenario : ScenarioModule
    {
        internal static RouteScenario Instance { get; private set; }

        internal readonly List<RouteRecord> Routes = new List<RouteRecord>();
        internal readonly List<DeliveryOrder> Orders = new List<DeliveryOrder>();

        // Delivered craft that should have their rendezvous target selected when first flown,
        // as craft id to target id.
        internal readonly Dictionary<string, string> AutoTargets = new Dictionary<string, string>();

        private ProvingRunTracker tracker;
        private RecoveryLedger ledger;
        private StageRecoveryBridge stageRecovery;
        private RouteWindow window;
        private float nextTick;

        public override void OnAwake()
        {
            Instance = this;
            Settings.Load();
            tracker = new ProvingRunTracker(this);
            ledger = new RecoveryLedger(this);
            stageRecovery = new StageRecoveryBridge(ledger);
            window = new RouteWindow(this);
        }

        // Give the scene time to load the save's vessels before anything is added to them.
        public void Start() => nextTick = UnityEngine.Time.unscaledTime + 3f;

        public void OnDestroy()
        {
            tracker?.Dispose();
            ledger?.Dispose();
            stageRecovery?.Dispose();
            window?.Dispose();
            if (Instance == this) Instance = null;
        }

        public override void OnSave(ConfigNode node)
        {
            foreach (RouteRecord route in Routes)
                ConfigNode.CreateConfigFromObject(route, node.AddNode("ROUTE"));
            foreach (DeliveryOrder order in Orders)
                order.Save(node.AddNode("ORDER"));
            foreach (KeyValuePair<string, string> pair in AutoTargets)
            {
                ConfigNode child = node.AddNode("AUTOTARGET");
                child.AddValue("vessel", pair.Key);
                child.AddValue("target", pair.Value);
            }
        }

        public override void OnLoad(ConfigNode node)
        {
            Routes.Clear();
            Orders.Clear();
            AutoTargets.Clear();
            foreach (ConfigNode child in node.GetNodes("ROUTE"))
            {
                var route = new RouteRecord();
                ConfigNode.LoadObjectFromConfig(route, child);
                Routes.Add(route);
            }
            foreach (ConfigNode child in node.GetNodes("ORDER"))
                Orders.Add(DeliveryOrder.Load(child));
            foreach (ConfigNode child in node.GetNodes("AUTOTARGET"))
                AutoTargets[child.GetValue("vessel")] = child.GetValue("target");
        }

        public void Update()
        {
            window.Update();

            if (UnityEngine.Time.unscaledTime < nextTick) return;
            nextTick = UnityEngine.Time.unscaledTime + 1f;

            try
            {
                if (HighLogic.LoadedSceneIsFlight)
                {
                    if (!FlightGlobals.ready) return;
                    tracker.Tick();
                    Rendezvous.SelectTarget(AutoTargets);
                }
                // Not in the editor: time does not pass there.
                if (!HighLogic.LoadedSceneIsEditor)
                {
                    DeliveryProcessor.Tick(this);
                    FlyNow.Tick(this);
                }
            }
            catch (Exception e)
            {
                Log.Error(e.ToString());
            }
        }

        public void OnGUI() => window.Draw();
    }
}
