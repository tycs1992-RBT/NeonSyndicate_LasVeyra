using UnityEngine;

namespace NeonSyndicate
{
    // Act 3, the Wardens: bonded pairs, a fighter and a beast each. They know their own fight (WardenPair); this calls them, hands
    // them the words of the book, and keeps a few swarmers on the field.
    public sealed partial class HeartfallSystem
    {
        private WardenPair _pair;
        private readonly System.Collections.Generic.List<WardenPair> _pairs = new System.Collections.Generic.List<WardenPair>(3);
        private float _stragglerAt;
        private int _oath;
        private const float ShardHangs = 13f, ShardFalls = 0.55f;

        private void BeginWardens()
        {
            EnsureField();
            EndStormField();
            HeartSky.Act(3, 5f);
            Card("III  THE WARDENS", "Two who are one", CrystalUi.Family(WarFamily.Glass));
            Goal("Break the Wardens of the shard", 14f);
            // They call the shard out of the ground: it hangs over the field while they fight for it.
            _field.Lift(ShardHangs, 4.5f);
            HeartFx.Stomp(_run.Site.Centre, 13f);
            BattleSounds.Play(BattleSounds.Clip.Break, WarFamily.Void, _run.Site.Centre + Vector3.up * 4f, 1f, 0.45f);
            if (Game.Cam != null) Game.Cam.Shake(0.7f);
            WakeSwarm(false);
            _stragglerAt = Time.time + 20f;
            _oath = 0;
            MoveBook.Teach("heart.wardens");
        }

        private void PairComes(int i)
        {
            WardenPair p = WardenPair.Call(_run, i);
            if (p == null)
            {
                // Nobody to fight must never stop the battle: the book counts the pair as beaten.
                Log.Error(LogPrefix + "Warden pair " + i + " could not be made.");
                _run.Book.PairDown(i, 0);
                _run.Book.PairDown(i, 1);
                _run.Book.OneFell(i);
                return;
            }
            _pairs.Add(p);
            if (_oath != 0) p.Quick(1.3f);
            // Everybody stays with the pair they are at: the newest waits its turn.
            if (_pair == null) _pair = p;
            // The title of the act comes first and may be read.
            if (i == 0) StartCoroutine(After(2.9f, () => Card(p.Title.ToUpperInvariant(), WardenLine(0), HeartParts.Gold)));
            else Card(p.Title.ToUpperInvariant(), WardenLine(i), HeartParts.Gold);
        }

        private static string WardenLine(int i) { return i == 0 ? "Only a perfect guard opens the gate" : i == 1 ? "Cut the thread between them" : "Down both at once"; }

        private void PairHears(HeartWord w)
        {
            for (int i = 0; i < _pairs.Count; i++) if (_pairs[i] != null) _pairs[i].Hear(w);
            if (w.What == HeartNews.PairFell)
            {
                for (int i = 0; i < _run.Party.Count; i++) if (_run.Book.IsUp(i)) _tally.Best(i, 30f, "broke a pair of Wardens");
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (_run.Book.IsUp(i) && f.Here) f.Body.Health.Heal(f.Body.Health.MaxHealth * 0.25f);
                }
            }
        }

        private void TickWardens(float dt)
        {
            for (int i = _pairs.Count - 1; i >= 0; i--) if (_pairs[i] == null || _pairs[i].Over) _pairs.RemoveAt(i);
            _pair = _pairs.Count > 0 ? _pairs[0] : null;
            TickStragglers(5, 24f);
            // They take the Oath when it takes too long: faster, so that the act comes to an end.
            if (_oath == 0 && _run.Book.ActTime > 330f)
            {
                _oath = 1;
                Say("The Wardens take the Oath. They strike faster.", 4f);
                for (int i = 0; i < _pairs.Count; i++) _pairs[i].Quick(1.3f);
            }
        }

        /// <summary>A handful of weak ones now and then: something to beat for whoever is down, and food for the bond bar.</summary>
        private void TickStragglers(int most, float every)
        {
            HordeSwarm s = _run.Swarm;
            if (s == null || Time.time < _stragglerAt || _run.Quiet) return;
            _stragglerAt = Time.time + every * _run.Press;
            int n = most + _run.Party.Count - s.Alive;
            BattleFighter f = _run.Party[Random.Range(0, _run.Party.Count)];
            if (n <= 0 || !f.Here) return;
            float yaw = Roll(0f, 360f);
            int family = (int)GauntletRules.Beats(f.Family);
            Vector3 mouth = _run.Site.Floor(f.Feet + MathUtil.DirFromYaw(yaw) * 20f);
            BattleFx.Ring((WarFamily)family, mouth + Vector3.up * 0.15f, Vector3.up, 0.5f, 3.4f, 0.3f, 0.7f, true);
            for (int i = 0; i < n; i++)
            {
                Vector3 at = _run.Site.Floor(mouth + MathUtil.DirFromYaw(i * 73f) * (0.6f + 0.4f * i));
                if (s.Add(i % 3 == 2 ? (int)GauntletRules.Beats((WarFamily)family) : family, at, MathUtil.Flat(f.Feet - at).normalized) >= 0) SwarmFx.Spawn(at, family);
            }
            s.Angry = true;
        }

        private void EndWardens()
        {
            for (int i = 0; i < _pairs.Count; i++) if (_pairs[i] != null) _pairs[i].Leave();
            _pairs.Clear();
            _pair = null;
        }
    }
}
