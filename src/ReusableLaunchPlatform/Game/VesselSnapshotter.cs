using System.Collections.Generic;
using System.Linq;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// Turns the craft in the editor into the part nodes a vessel in the save is made of. Done in the
    /// editor because the parts exist there, and so later edits to the craft do not affect an order.
    /// </summary>
    internal static class VesselSnapshotter
    {
        public static ConfigNode Snapshot(ShipConstruct ship, List<CrewTransit.Seat> crew)
        {
            Part root = ship.parts[0].localRoot;
            var parts = new List<Part>();
            Collect(root, parts);
            if (parts.Count != ship.parts.Count)
                throw new System.InvalidOperationException("The craft has parts that are not attached to it.");

            var craft = new ConfigNode("CRAFT");
            var proto = new ProtoVessel(new ConfigNode(), HighLogic.CurrentGame);
            int stages = 0;
            try
            {
                foreach (Part part in parts)
                {
                    part.UpdateOrgPosAndRot(root);
                    proto.protoPartSnapshots.Add(new ProtoPartSnapshot(part, proto));
                    stages = System.Math.Max(stages, part.inverseStage + 1);
                }
                Link(parts, proto.protoPartSnapshots);

                craft.AddValue("type", root.vesselType == VesselType.Debris ? VesselType.Ship : root.vesselType);
                craft.AddValue("stage", stages);
                foreach (ProtoPartSnapshot snapshot in proto.protoPartSnapshots)
                    snapshot.Save(craft.AddNode("PART"));

                ConfigNode[] partNodes = craft.GetNodes("PART");
                foreach (CrewTransit.Seat seat in crew)
                {
                    partNodes[parts.FindIndex(p => p.craftID == seat.CraftId)].AddValue("crew", seat.Name);
                    ConfigNode record = craft.AddNode("CREWSEAT");
                    record.AddValue("name", seat.Name);
                    record.AddValue("seat", seat.Index);
                }
            }
            finally
            {
                foreach (Part part in parts) part.protoPartSnapshot = null;
            }
            return craft;
        }

        /// <summary>
        /// Records how the parts connect. The game's ProtoPartSnapshot.storePartRefs does this for a
        /// vessel in flight, and throws in the editor where there is no Vessel to look parts up in.
        /// </summary>
        private static void Link(List<Part> parts, List<ProtoPartSnapshot> snapshots)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                Part part = parts[i];
                ProtoPartSnapshot snapshot = snapshots[i];

                // The root is listed as its own parent.
                snapshot.parentIdx = part.parent == null ? 0 : parts.IndexOf(part.parent);
                snapshot.parent = snapshots[snapshot.parentIdx];

                snapshot.symLinkIdxs = part.symmetryCounterparts
                    .Select(other => parts.IndexOf(other)).Where(index => index >= 0).ToList();
                snapshot.symLinks = snapshot.symLinkIdxs.Select(index => snapshots[index]).ToList();

                snapshot.attachNodes = part.attachNodes.Select(node => Reference(node, parts)).ToList();
                snapshot.srfAttachNode = part.srfAttachNode == null ? null : Reference(part.srfAttachNode, parts);
            }
        }

        private static AttachNodeSnapshot Reference(AttachNode node, List<Part> parts)
        {
            int index = node.attachedPart == null ? -1 : parts.IndexOf(node.attachedPart);
            return new AttachNodeSnapshot(node.id + ", " + index) { srfAttachMeshName = node.srfAttachMeshName };
        }

        // Parents must come before their children.
        private static void Collect(Part part, List<Part> into)
        {
            into.Add(part);
            foreach (Part child in part.children) Collect(child, into);
        }
    }
}
