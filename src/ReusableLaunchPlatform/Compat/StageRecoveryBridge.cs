using System;
using System.Linq;
using System.Reflection;

namespace ReusableLaunchPlatform
{
    /// <summary>Listens to StageRecovery, if it is installed, without depending on it.</summary>
    internal class StageRecoveryBridge : IDisposable
    {
        private const BindingFlags Anything =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private readonly RecoveryLedger ledger;
        private readonly Action<Vessel, float[], string> handler;
        private object successEvent;

        public StageRecoveryBridge(RecoveryLedger ledger)
        {
            this.ledger = ledger;
            handler = OnRecovered;
            try
            {
                Type api = AssemblyLoader.loadedAssemblies
                    .Select(a => a.assembly.GetType("StageRecovery.APIManager"))
                    .FirstOrDefault(t => t != null);
                if (api == null) return;

                object manager = Read(api, null, "instance");
                successEvent = Read(api, manager, "RecoverySuccessEvent");
                Call("Add");
                Log.Info("Listening to StageRecovery.");
            }
            catch (Exception e)
            {
                successEvent = null;
                Log.Error("Could not connect to StageRecovery: " + e);
            }
        }

        private static object Read(Type type, object target, string name)
        {
            PropertyInfo property = type.GetProperty(name, Anything);
            return property != null ? property.GetValue(target, null) : type.GetField(name, Anything).GetValue(target);
        }

        private void Call(string method) =>
            successEvent?.GetType().GetMethod(method).Invoke(successEvent, new object[] { handler });

        public void Dispose() => Call("Remove");

        // info is { speed percent, funds returned, science }.
        private void OnRecovered(Vessel vessel, float[] info, string reason)
        {
            if (vessel?.protoVessel != null && info != null && info.Length > 1)
                ledger.CreditLumpSum(vessel.protoVessel, info[1]);
        }
    }
}
