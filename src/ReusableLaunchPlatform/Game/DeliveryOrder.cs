using System;

namespace ReusableLaunchPlatform
{
    /// <summary>A paid-for delivery, holding its own copy of the craft as it was when ordered.</summary>
    internal class DeliveryOrder
    {
        [Persistent] public string id = Guid.NewGuid().ToString("N");
        [Persistent] public string vesselName = "";
        [Persistent] public string routeName = "";
        [Persistent] public double dueUT;
        [Persistent] public double price;
        [Persistent] public string routeId = "";
        /// <summary>Whether this order spent the route's prepaid launch, to give it back if it fails.</summary>
        [Persistent] public bool usedPrepaid;

        [Persistent] public string body = "";
        [Persistent] public double inclination;
        [Persistent] public double eccentricity;
        [Persistent] public double semiMajorAxis;

        /// <summary>The vessel to rendezvous with, or empty.</summary>
        [Persistent] public string targetId = "";
        [Persistent] public string targetName = "";

        /// <summary>
        /// The random number, below 1, that decides whether the launch fails. Drawn when ordering, so
        /// that reloading a save made afterwards cannot change the result.
        /// </summary>
        [Persistent] public double roll = 1;

        /// <summary>A CRAFT node made by <see cref="VesselSnapshotter"/>.</summary>
        public ConfigNode craft;

        public void Save(ConfigNode node)
        {
            ConfigNode.CreateConfigFromObject(this, node);
            node.AddNode(craft);
        }

        public static DeliveryOrder Load(ConfigNode node)
        {
            var order = new DeliveryOrder();
            ConfigNode.LoadObjectFromConfig(order, node);
            order.craft = node.GetNode("CRAFT");
            return order;
        }
    }
}
