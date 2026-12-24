using System.Collections.Generic;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// Looks after kerbals between ordering a delivery and its arrival. They cannot be left
    /// "Assigned" without a vessel, because the game then declares them missing. Instead they stay
    /// "Available" but typed "Unowned", which hides them from the Astronaut Complex and crew lists.
    /// Which kerbal sits where is recorded in the CREWSEAT and crew entries of the order's craft node.
    /// </summary>
    internal static class CrewTransit
    {
        public class Seat
        {
            public string Name;
            public uint CraftId;
            public int Index;
        }

        private static KerbalRoster Roster => HighLogic.CurrentGame.CrewRoster;

        /// <summary>Who the VAB's crew assignment currently puts aboard.</summary>
        public static List<Seat> AssignedInEditor(ShipConstruct ship)
        {
            var seats = new List<Seat>();
            VesselCrewManifest manifest = Manifest();
            if (manifest == null) return seats;

            foreach (Part part in ship.parts)
            {
                ProtoCrewMember[] crew = manifest.GetPartCrewManifest(part.craftID)?.GetPartCrew();
                if (crew == null) continue;
                for (int i = 0; i < crew.Length; i++)
                    if (crew[i] != null)
                        seats.Add(new Seat { Name = crew[i].name, CraftId = part.craftID, Index = i });
            }
            return seats;
        }

        public static IEnumerable<string> Problems(List<Seat> seats)
        {
            foreach (Seat seat in seats)
            {
                ProtoCrewMember kerbal = Roster[seat.Name];
                if (kerbal == null || kerbal.rosterStatus != ProtoCrewMember.RosterStatus.Available || kerbal.inactive)
                    yield return seat.Name + " is not available.";
                else if (kerbal.type != ProtoCrewMember.KerbalType.Crew)
                    yield return seat.Name + " is not one of your crew. Tourists cannot fly delivery routes.";
            }
        }

        /// <summary>Takes the kerbals out of circulation and out of the VAB's seats.</summary>
        public static void Hold(List<Seat> seats)
        {
            if (seats.Count == 0) return;
            VesselCrewManifest manifest = Manifest();
            foreach (Seat seat in seats)
            {
                Roster[seat.Name].type = ProtoCrewMember.KerbalType.Unowned;
                // Otherwise launching the craft still in the VAB would fly a second copy of them.
                manifest?.GetPartCrewManifest(seat.CraftId)?.RemoveCrewFromSeat(seat.Index);
            }
            if (manifest == null) return;
            ShipConstruction.ShipManifest = manifest;
            KSP.UI.CrewAssignmentDialog.Instance.RefreshCrewLists(manifest, true, true);
        }

        /// <summary>Puts the kerbals of an order aboard, just before its vessel is created.</summary>
        public static void Board(ConfigNode craft)
        {
            foreach (ConfigNode seat in craft.GetNodes("CREWSEAT"))
            {
                ProtoCrewMember kerbal = Roster[seat.GetValue("name")];
                if (kerbal == null) continue;
                kerbal.type = ProtoCrewMember.KerbalType.Crew;
                kerbal.rosterStatus = ProtoCrewMember.RosterStatus.Assigned;
                kerbal.seatIdx = int.Parse(seat.GetValue("seat"));
            }
        }

        /// <summary>Returns the kerbals of an order that could not be delivered.</summary>
        public static void Release(ConfigNode craft)
        {
            foreach (ConfigNode seat in craft.GetNodes("CREWSEAT"))
            {
                ProtoCrewMember kerbal = Roster[seat.GetValue("name")];
                if (kerbal == null) continue;
                kerbal.type = ProtoCrewMember.KerbalType.Crew;
                kerbal.rosterStatus = ProtoCrewMember.RosterStatus.Available;
                kerbal.seatIdx = -1;
            }
        }

        /// <summary>
        /// Kills the kerbals of an order, as the game does: with the reputation penalty, and with them
        /// returning later if the difficulty settings say so. Returns their names.
        /// </summary>
        public static List<string> Kill(ConfigNode craft)
        {
            var dead = new List<string>();
            foreach (ConfigNode seat in craft.GetNodes("CREWSEAT"))
            {
                ProtoCrewMember kerbal = Roster[seat.GetValue("name")];
                if (kerbal == null) continue;
                kerbal.type = ProtoCrewMember.KerbalType.Crew;
                kerbal.seatIdx = -1;
                kerbal.Die();
                if (HighLogic.CurrentGame.Parameters.Difficulty.MissingCrewsRespawn) kerbal.StartRespawnPeriod();
                dead.Add(kerbal.name);
            }
            return dead;
        }

        public static bool Exists(string name) => Roster[name] != null;

        private static VesselCrewManifest Manifest() =>
            KSP.UI.CrewAssignmentDialog.Instance == null ? null : KSP.UI.CrewAssignmentDialog.Instance.GetManifest();
    }
}
