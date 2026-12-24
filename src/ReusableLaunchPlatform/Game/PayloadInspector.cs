using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ReusableLaunchPlatform
{
    /// <summary>Mass, cost and size of the craft currently in the editor.</summary>
    internal class PayloadInspector
    {
        public string Name;
        public double Mass;
        public double Cost;
        public Vector3 Size;
        public List<CrewTransit.Seat> Crew;
        public readonly List<string> Problems = new List<string>();

        /// <returns>null when the editor is empty.</returns>
        public static PayloadInspector Inspect()
        {
            ShipConstruct ship = EditorLogic.fetch == null ? null : EditorLogic.fetch.ship;
            if (ship == null || ship.parts.Count == 0) return null;

            VesselCrewManifest manifest = KSP.UI.CrewAssignmentDialog.Instance?.GetManifest();
            ship.GetShipMass(out float dryMass, out float fuelMass, manifest);
            float cost = ship.GetShipCosts(out _, out _, manifest);
            var result = new PayloadInspector
            {
                Name = EditorLogic.fetch.shipNameField.text,
                Mass = dryMass + fuelMass,
                Cost = cost,
                Crew = CrewTransit.AssignedInEditor(ship),
            };

            Bounds? bounds = null;
            foreach (Bounds box in ship.parts.SelectMany(PartGeometryUtil.GetPartRendererBounds))
            {
                if (bounds == null) bounds = box;
                else
                {
                    Bounds merged = bounds.Value;
                    merged.Encapsulate(box);
                    bounds = merged;
                }
            }
            result.Size = bounds?.size ?? Vector3.zero;

            if (ship.parts.Any(p => p.FindModuleImplementing<LaunchClamp>() != null))
                result.Problems.Add("Remove the launch clamps.");

            if (ResearchAndDevelopment.Instance != null)
            {
                IEnumerable<AvailablePart> stored = ship.parts
                    .SelectMany(p => p.FindModulesImplementing<ModuleInventoryPart>())
                    .Where(inventory => inventory.storedParts != null)
                    .SelectMany(inventory => Enumerable.Range(0, inventory.storedParts.Count)
                        .Select(inventory.storedParts.At))
                    .Select(item => item?.snapshot?.partInfo)
                    .Where(info => info != null);

                foreach (AvailablePart info in ship.parts.Select(p => p.partInfo).Concat(stored).Distinct())
                    if (!ResearchAndDevelopment.PartTechAvailable(info) || !ResearchAndDevelopment.PartModelPurchased(info))
                        result.Problems.Add(info.title + " is not unlocked.");
            }
            return result;
        }
    }
}
