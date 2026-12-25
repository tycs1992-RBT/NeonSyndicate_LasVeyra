namespace NeonSyndicate
{
    /// <summary>A line of help for whoever gets no further in a hidden place (PlaceHints).</summary>
    public sealed partial class PlaceSystem
    {
        private Place _helpIn;
        private int _helpBeat, _helpGot, _helpSaid;
        private float _helpStill;

        /// <summary>
        /// Counts the time in which nothing got better, and says one line when it is long. Never in a fight, never in a vehicle.
        /// Every step he makes, a lit stone or an open door, starts the time again.
        /// </summary>
        private void Help(Place a, PlayerController p)
        {
            if (a.Shell || a.Site.Done) return;
            int beat = PlaceRules.Beat(Bits(a)), got = Got(a);
            if (_helpIn != a || beat != _helpBeat || got > _helpGot)
            {
                _helpIn = a;
                _helpBeat = beat;
                _helpGot = got;
                _helpSaid = 0;
                _helpStill = 0f;
                return;
            }
            if (_fight != PlaceFight.None || p.InVehicle || CombatDirector.InCombat) return;
            _helpStill += BeatEvery;
            if (!PlaceHints.Due(_helpStill, _helpSaid)) return;
            _helpStill = 0f;
            string line = PlaceHints.Line(a.Site.Id, beat, _helpSaid, _mustLeave);
            _helpSaid++;
            if (line.Length > 0 && Game.Hud != null) Game.Hud.Notify(line, 6.5f);
        }

        /// <summary>How much of the present step is done: slabs, bells, stones, engines, bowls, sockets and open doors.</summary>
        private static int Got(Place a)
        {
            int n = 0;
            switch (a.Site.Id)
            {
                case PlaceId.Choir: n = PlaceHints.Ones(PlaceChoir.Rung); break;
                case PlaceId.Tide: n = PlaceTide.SlabsIn + PlaceHints.Ones(PlaceTide.StonesLit); break;
                case PlaceId.Cage: n = PlaceHints.Ones(PlaceCage.EnginesLit); break;
                case PlaceId.Rime: n = PlaceRime.BowlsLit; break;
                case PlaceId.Well: n = PlaceHints.Ones(PlaceWell.SocketsLit); break;
            }
            WorldObjects all = WorldObjects.Instance;
            if (all != null) for (int i = 0; i < a.Needs.Count; i++) if (all.IsOpen(a.Needs[i])) n++;
            return n;
        }
    }
}
