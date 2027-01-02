using UnityEngine;

namespace NeonSyndicate
{
    // Act 4, the Titan, and how the battle ends: the fall and the chest, or the heart that went home.
    public sealed partial class HeartfallSystem
    {
        private const float LostSeconds = 5.5f;
        private TitanFight _titan;
        private float _endFor;
        private bool _ended;
        private HeartChest[] _chests;
        private HeartResult _result;

        private void BeginTitan()
        {
            EnsureField();
            EndStormField();
            EndWardens();
            HeartSky.Act(4, 5f);
            WakeSwarm(false);
            _stragglerAt = Time.time + 26f;
            _titan = TitanFight.Raise(_run, _field, _tally);
            _field.Beat = 1f;
            if (Game.Cam != null) Game.Cam.Shake(0.5f);
            // The shard falls back, and something stands up in it.
            _field.Lift(0f, ShardFalls);
            StartCoroutine(After(ShardFalls, () =>
            {
                HeartFx.Stomp(_run.Site.Centre, 16f);
                BattleSounds.Play(BattleSounds.Clip.Break, WarFamily.Void, _run.Site.Centre, 1f, 0.5f);
                if (Game.Cam != null) Game.Cam.Shake(0.9f);
            }));
            Goal("Bring down Ombral", 14f);
            StartCoroutine(After(3.2f, () => Card("IV  THE TITAN", "Ombral the Heartbound", CrystalUi.Family(WarFamily.Void))));
            StartCoroutine(After(7f, () =>
            {
                // Whoever stands on the ground now should be on a pet: the first tide comes soon.
                Say("Get off the ground. Ride, leap, or take the wind of an anchor.", 5f);
                MoveBook.Teach("heart.titan");
            }));
        }

        private void TickTitan(float dt)
        {
            if (_titan != null) _titan.Tick(dt);
            TickStragglers(4, _run.Book.Phase == 2 ? 22f : 30f);
        }

        private void TitanHears(HeartWord w)
        {
            if (_titan != null) _titan.Hear(w);
            if (w.What == HeartNews.PhaseEnds && w.A < HeartfallRules.Phases)
            {
                string line = w.A == 1 ? "Its crown is broken. It grows strings." : "The heart lies open. It calls it home.";
                Say(line, 4f);
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (_run.Book.IsUp(i) && f.Here) f.Body.Health.Heal(f.Body.Health.MaxHealth * 0.2f);
                }
            }
            if (w.What == HeartNews.RaceBegins)
            {
                AllMasters();
                for (int i = 0; i < _run.Party.Count; i++) _run.Party[i].FillBar(1f);
                Say("Become one. Break the heart.", 5f);
            }
        }

        /// <summary>In the race the open heart feeds the bond: he stays one with his pet longer.</summary>
        internal static float OneLonger
        {
            get { return Instance != null && Instance._run != null && Instance._run.Book.Act == HeartAct.Titan && Instance._run.Book.Phase == 3 ? HeartfallRules.RaceLonger : 1f; }
        }

        private void EndTitan()
        {
            if (_titan != null) _titan.Leave();
            _titan = null;
            if (_chests != null) for (int i = 0; i < _chests.Length; i++) if (_chests[i] != null) Destroy(_chests[i].gameObject);
            _chests = null;
        }

        // ------------------------------------------------------------------ won

        private void BeginWon()
        {
            HeartRun r = _run;
            EndDown();
            if (r.Swarm != null) r.Swarm.ShatterAll();
            SendFoesAway(false);
            CombatDirector.Slow(1.1f, 0.3f);
            if (Game.Cam != null) Game.Cam.Shake(1f);
            Pad.Rumble(1f, 1f, 1.4f);
            _endFor = _titan != null ? _titan.Fall() : 2f;
            if (_titan != null) StartCoroutine(WatchFall(_titan.Feet, _titan.Ahead));
            _ended = false;
            if (Game.Hud != null) Game.Hud.ClearObjective();
            _result = Settle(true);
            StartCoroutine(After(2.6f, () => Card("THE HEART IS HELD", "Time " + HeartTally.Time(r.Book.Clock), HeartParts.Gold)));
            StartCoroutine(After(6.5f, () => HeartSky.End(7f)));
        }

        /// <summary>The camera steps back until the whole giant is in the picture, and follows it down.</summary>
        private System.Collections.IEnumerator WatchFall(Vector3 feet, Vector3 ahead)
        {
            if (Game.Cam == null) yield break;
            _watches = true;
            float from = MathUtil.YawOf(ahead), side = Mathf.DeltaAngle(from, MathUtil.YawOf(MathUtil.Flat(_run.Party.Mine.Feet - feet))) < 0f ? -1f : 1f;
            for (float t = 0f; t < WatchSeconds && _watches && _run != null && Game.Cam != null; t += Time.deltaTime)
            {
                float u = t / WatchSeconds, s = u * u * (3f - 2f * u);
                Vector3 at = feet + MathUtil.DirFromYaw(from + side * Mathf.Lerp(64f, 40f, s)) * Mathf.Lerp(34f, 29f, s);
                at.y = _run.Site.Floor(at).y + Mathf.Lerp(3.2f, 5.6f, s);
                Game.Cam.SetCinematic(at, feet + ahead * Mathf.Lerp(1f, 7f, s) + Vector3.up * Mathf.Lerp(9.5f, 3f, s), 56f);
                yield return null;
            }
            EndWatch();
        }

        private void EndWatch()
        {
            if (!_watches) return;
            _watches = false;
            if (Game.Cam == null) return;
            Game.Cam.ClearCinematic();
            Game.Cam.SnapBehindPlayer();
            // He looks at the place where it fell: there the chests come out of the ground.
            Vector3 to = _run != null && _run.Party.Mine != null ? MathUtil.Flat(FallenHeart() - _run.Party.Mine.Feet) : Vector3.zero;
            if (to.sqrMagnitude < 1f) return;
            Game.Cam.Yaw = MathUtil.YawOf(to);
            Game.Cam.Pitch = 9f;
        }

        /// <summary>Where the giant's heart lies when it has fallen on its face.</summary>
        private Vector3 FallenHeart() { return _titan != null ? _titan.Feet + _titan.Ahead * 9f : _run.Site.Centre; }

        private const float WatchSeconds = 7.4f;
        private bool _watches;

        private void BeginLost()
        {
            HeartRun r = _run;
            _result = Settle(false);
            _endFor = LostSeconds;
            _ended = false;
            r.QuietUntil = Time.time + 60f;
            CombatDirector.Slow(1.2f, 0.3f);
            if (Game.Hud != null)
            {
                Game.Hud.ClearObjective();
                StartCoroutine(After(LostSeconds - 1.3f, () => Game.Hud.FadeTo(1f, 1f)));
            }
            Card("THE HEART WENT HOME", "Try again at the beacon", CrystalUi.Family(WarFamily.Void));
        }

        private void TickEnding(float dt)
        {
            if (_sceneT < _endFor || _ended) return;
            _ended = true;
            if (_gameOver)
            {
                HeartResult res = _result;
                End(true);
                GoHome();
                if (Game.Hud != null) Game.Hud.FadeTo(0f, 0.8f);
                _lostPage = res;
                _lostUntil = Time.unscaledTime + 20f;
                return;
            }
            _scene = Scene.Chest;
            _sceneT = 0f;
            BringChests();
        }

        private HeartResult _lostPage;
        private float _lostUntil;

        /// <summary>The page after a lost battle. The phone or a menu may be open in this moment: then it waits for its turn.</summary>
        private void TickLostPage()
        {
            if (_lostPage == null) return;
            if (Running || _panel == null || Time.unscaledTime > _lostUntil || _panel.Open(HeartfallPanel.Page.Result, _lostPage)) _lostPage = null;
        }

        /// <summary>Back before the beacon in the court, on his feet.</summary>
        private void GoHome()
        {
            PlayerController p = MyBody();
            if (p == null) return;
            Vector3 at = _beacon != null ? _beacon.transform.position + Vector3.back * 4f : new Vector3(0f, 0.2f, -27f);
            p.Teleport(at + Vector3.up * 0.2f, 0f);
            if (p.Health.Health < p.Health.MaxHealth * 0.6f) p.Health.Revive(p.Health.MaxHealth * 0.6f);
            if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
        }

        // ------------------------------------------------------------------ the chests

        private void BringChests()
        {
            HeartRun r = _run;
            BattleFighter me = r.Party.Mine;
            Vector3 heart = FallenHeart(), way = MathUtil.Flat(me.Feet - heart);
            way = way.sqrMagnitude > 1f ? way.normalized : r.Site.Way(180f);
            Vector3 first = r.Site.Floor(me.Feet - way * Mathf.Clamp(MathUtil.FlatDistance(me.Feet, heart), 5f, 9f));
            _chests = new HeartChest[r.Party.Count];
            for (int i = 0; i < _chests.Length; i++)
            {
                int index = i;
                Vector3 at = i == 0 ? first : r.Site.Floor(first + MathUtil.RightOf(way) * (3.4f * ((i + 1) / 2) * (i % 2 == 1 ? 1f : -1f)) - way * 1.4f);
                _chests[i] = HeartChest.Make(r.Home, at, MathUtil.YawOf(way), r.Party[i], _result.Rarity, () => Opened(index));
                if (i > 0) _chests[i].OpensAt = Time.time + 5f + i;
            }
            Goal("Open the Heartshard", 999f);
            KeepIt();
        }

        private float _pageAt = -1f;

        private void Opened(int i)
        {
            if (_run == null || i != _run.Party.Mine.Index) return;
            PayThings(_result, _chests[i].transform.position);
            _pageAt = Time.time + 3.6f;
            if (Game.Hud != null) Game.Hud.ClearObjective();
            KeepIt();
        }

        private void TickChest(float dt)
        {
            HeartRun r = _run;
            if (_pageAt > 0f && Time.time >= _pageAt && Game.IsPlaying)
            {
                _pageAt = -1f;
                if (_panel != null && _panel.Open(HeartfallPanel.Page.Result, _result)) return;
                _pageAt = Time.time + 1f;
                return;
            }
            bool far = MathUtil.FlatDistance(r.Party.Mine.Feet, r.Site.Centre) > HeartfallRules.Leash + 60f;
            if (!far && _sceneT < 240f) return;
            // He walked away from it: what is his is his all the same.
            if (!_result.Paid) PayThings(_result, r.Party.Mine.Feet);
            End(false);
            KeepIt();
        }

        /// <summary>The end page was closed.</summary>
        internal void PageClosed(HeartfallPanel.Then then)
        {
            int tier = _result != null ? _result.Tier : 1, echoes = Save.Echoes;
            if (Running) End(false);
            KeepIt();
            _stays = then == HeartfallPanel.Then.Again || then == HeartfallPanel.Then.Next;
            if (then == HeartfallPanel.Then.Home) GoHome();
            else if (then == HeartfallPanel.Then.Again) Call(tier, echoes);
            else if (then == HeartfallPanel.Then.Next) Call(Mathf.Min(HeartfallRules.Tiers, tier + 1), echoes);
        }
    }
}
