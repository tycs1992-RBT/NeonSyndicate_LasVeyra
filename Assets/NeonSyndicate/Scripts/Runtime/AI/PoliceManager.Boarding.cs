using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A warden car that drives up by itself is built piece by piece: the car with its driver in one frame, every other warden in
    /// a frame of his own, the patrol on foot a moment later. All of it in one frame stopped the picture for a tenth of a second.
    /// </summary>
    public sealed partial class PoliceManager
    {
        /// <summary>Frames between a new car and the patrol on foot of the same call.</summary>
        private const int FootLater = 15;

        private struct Seat
        {
            public Vehicle Car;
            public int Index, Turn, Stars;
            public bool Swat;
        }

        private readonly Queue<Seat> _seats = new Queue<Seat>();
        private int _footIn;

        /// <summary>Builds one warden into his seat. His turn in the crew decides his part and his gear.</summary>
        private void Board(Vehicle v, int seat, int turn, int stars, bool swat)
        {
            NpcController o = NpcController.Spawn(v.transform.position + Vector3.up, v.transform.eulerAngles.y, swat ? NpcRole.Swat : NpcRole.Police, WardenLook04F(stars, swat, turn), -1);
            ArmWarden04F(o, stars, swat, turn);
            o.EnterVehicleImmediate(v, seat);
            Officers.Add(o);
        }

        /// <summary>One more warden for a car that came without its whole crew, and the patrol on foot when its moment has come.</summary>
        private void BoardNext(int stars)
        {
            if (stars == 0)
            {
                _seats.Clear();
                _footIn = 0;
                return;
            }
            if (_seats.Count > 0)
            {
                Seat s = _seats.Dequeue();
                if (s.Car != null && !s.Car.IsDestroyed && s.Car.Driver != null && !s.Car.Driver.IsPlayer && s.Index < s.Car.Occupants.Length && s.Car.Occupants[s.Index] == null)
                    Board(s.Car, s.Index, s.Turn, s.Stars, s.Swat);
                return;
            }
            if (_footIn > 0 && --_footIn == 0 && Game.IsPlaying && !Game.Player.InVehicle)
            {
                int available = AvailableOfficers(stars);
                if (available > 0) SpawnFootSquad(stars, available);
            }
        }
    }
}
