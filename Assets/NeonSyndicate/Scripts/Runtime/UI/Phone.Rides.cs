using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The phone's My rides pages: the bike from Jax, every kept car and bike, and what can be done with one of them.</summary>
    public sealed partial class Phone
    {
        private int _rideUid;

        private void RideRows()
        {
            PersonalGarage g = Game.Garage;
            if (g == null) { AddRow("No ride hall", "It is not ready yet.", null); return; }
            Vehicle on = GarageDoors.RideOnPad();
            if (on != null) AddRow("Put the " + on.Def.Name + " away", "It stands on the blue ring.", () => StoreFromPad(on));
            ChassisRecord bike = g.Personal;
            if (bike != null)
            {
                Vehicle body = g.PersonalBody;
                AddRow("My own bike", (bike.Wrecked ? "burnt out, " : "") + (body != null ? "stands " + Meters(body.transform.position) + " away" : "in the ride hall") + ". Bring it here.", BringBike);
            }
            foreach (RideRecord r in g.Rides)
            {
                RideRecord ride = r;
                Vehicle body = g.RideBody(ride.Uid);
                AddRow(ride.Model, RideRules.StateWord(ride) + ", " + (body != null ? "stands " + Meters(body.transform.position) + " away" : "in the ride hall"), () =>
                {
                    _rideUid = ride.Uid;
                    GoPage(App.Ride);
                });
            }
            Vector3 door;
            string name;
            if (GarageDoors.Nearest(Game.PlayerPosition, out door, out name))
                AddRow("Show the nearest ride hall", name + ", " + Meters(door) + ". Drive onto the blue ring to keep a ride.", () => ShowOnMap(door, name));
            else if (g.Rides.Count == 0) AddRow("No rides yet", "Bring a ride onto the blue ring of a ride hall.", null);
            if (g.Data.BestTrick > 0) AddRow("Best bike jump: " + g.Data.BestTrick, g.Data.BestTrickName, null);
        }

        private void StoreFromPad(Vehicle v)
        {
            string line = "It is gone.";
            if (v != null && Game.Garage != null && Game.Garage.PutAway(v, out line)) MoveBook.Used("keep_ride");
            Tell(line);
        }

        private void OneRideRows()
        {
            PersonalGarage g = Game.Garage;
            RideRecord r = g != null ? g.FindRide(_rideUid) : null;
            VehicleDef def = PersonalGarage.ModelOf(r);
            if (def == null) { AddRow("It is gone", "Go back to the list.", PageBack); return; }
            Vehicle body = g.RideBody(r.Uid);
            AddRow("Bring it here", "A runner leaves it 20 to 40 m away.", () =>
            {
                string line;
                g.BringRide(_rideUid, out line);
                Say("Runner", line);
            });
            int repair = RideRules.RepairPrice(r, def.Price);
            if (repair > 0)
                AddRow("Repair it  " + MathUtil.Money(repair), RideRules.StateWord(r) + ". Works wherever it stands.", () =>
                {
                    string line;
                    g.RepairRide(_rideUid, out line);
                    Tell(line);
                });
            else AddRow("Nothing to repair", RideRules.StateWord(r), null);
            if (body != null)
                AddRow("Send it back", "It stands " + Meters(body.transform.position) + " away.", () =>
                {
                    string line;
                    g.SendRideBack(_rideUid, out line);
                    Tell(line);
                });
            int sale = RideRules.SalePrice(r, def.Price);
            AddRow(Asking("sell ride") ? "Sell it? Press again" : "Sell it  " + MathUtil.Money(sale), "It is gone for good then.", () =>
            {
                if (!Sure("sell ride")) return;
                string line;
                bool sold = g.SellRide(_rideUid, out line);
                if (sold) GoPage(App.Rides);
                Tell(line);
            });
        }
    }
}
