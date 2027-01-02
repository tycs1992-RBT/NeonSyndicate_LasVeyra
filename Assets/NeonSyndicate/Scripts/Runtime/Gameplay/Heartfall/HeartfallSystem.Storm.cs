using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // Act 2, the Storm: three mouths open round the field, and wave after wave runs at the anchors. Every wave is announced: the
    // mouth splits and a line of light runs to the anchor it wants.
    public sealed partial class HeartfallSystem
    {
        private sealed class HeartFoe { public NpcController Npc; public Blip Blip; }

        private static readonly int[] CrewOf = { 0, 1, 4, 7, 2, 3, 5, 6 };

        private readonly GameObject[] _mouth = new GameObject[HeartfallRules.Mouths];
        private readonly WarFamily[] _mouthFamily = new WarFamily[HeartfallRules.Mouths];
        private readonly List<HeartFoe> _foes = new List<HeartFoe>(6);
        private readonly Blip[] _anchorBlip = new Blip[HeartfallRules.Anchors];
        private int _total, _poured, _foesLeft, _stepped, _pourFrom;
        private float _pour, _foeAt;
        private bool _winged, _turned;
        private readonly float[] _bittenAt = new float[HeartfallRules.Anchors];
        private readonly System.Random _looks = new System.Random(977);

        private void BeginStorm()
        {
            HeartRun r = _run;
            EnsureField();
            HeartSky.Act(2, 4f);
            Card("II  THE STORM", "Hold the three anchors", CrystalUi.Family(WarFamily.Storm));
            Goal("Hold the anchors of the Veyari", 14f);
            WakeSwarm(true);
            int first = Random.Range(0, 4);
            for (int i = 0; i < _mouth.Length; i++)
            {
                _mouthFamily[i] = (WarFamily)((first + i) & 3);
                _mouth[i] = BreachLook.Tear(r.Site.At(HeartfallRules.AnchorAngle(i), HeartfallRules.MouthRing), _mouthFamily[i], Mathf.Clamp(r.Tier, 1, 5));
                BreachLook.Stage(_mouth[i], 0, HeartfallRules.Waves);
                _anchorBlip[i] = Blip.Add(BlipKind.Objective, _field.Anchors[i].Body.transform, _field.Anchors[i].At, CrystalUi.Gold, (i + 1).ToString(), "Anchor", true);
            }
            MoveBook.Teach("heart.anchors");
        }

        /// <summary>The shard stands, the ward is gone and the anchors are up, however the battle came to this act.</summary>
        private void EnsureField()
        {
            if (!_struck) Strike();
            if (_dome != null && !_dome.Opened) WardFell();
            for (int i = 0; i < _seals.Length; i++)
            {
                if (_seals[i] != null) Destroy(_seals[i].gameObject);
                if (_sealLook[i] != null) Destroy(_sealLook[i]);
                _seals[i] = null;
                _sealLook[i] = null;
            }
            HeartRun r = _run;
            if (_field.Anchors.Count == 0) _field.RaiseAnchors(AnchorStruck, i => r.Book.MaySing(i) && r.Book.Act == HeartAct.Storm, i => r.Book.Sing(r.Party.Mine.Index, i));
            if (SkyHunters.Instance != null) SkyHunters.Instance.Clear();
        }

        private static float SwarmHit { get { return GauntletMoves.BaseDamage(default(ArmKind)); } }

        /// <summary>The swarm wakes with the numbers of the tier. It hunts every fighter, and in act 2 the anchors too.</summary>
        private void WakeSwarm(bool anchors)
        {
            HeartRun r = _run;
            if (r.Swarm == null) r.Swarm = HordeSwarm.Make(_root);
            HordeSwarm s = r.Swarm;
            s.Fallen -= SwarmFell;
            s.Clear();
            s.Preys.Clear();
            for (int i = 0; i < r.Party.Count; i++) s.Preys.Add(new SwarmPrey { Body = r.Party[i].Body, Bites = 3 });
            if (anchors) for (int i = 0; i < _field.Anchors.Count; i++) s.Preys.Add(new SwarmPrey { Body = _field.Anchors[i].Body, Thing = true, Wide = 1.9f, Bites = 7 });
            int tier = HeartfallRules.SwarmTier(r.Tier, r.Book.Wave);
            float city = GearScoreRules.EnemyHealthScale(GearScore.Tier);
            s.Begin(r.Site.Centre, tier, HordeRules.SwarmHealth(tier, SwarmHit, city), HordeRules.Tier(tier).Bite * HeartfallRules.HarmScale(r.Tier) * HeartfallRules.ActHarm(r.Book.Act), SwarmHit * city);
            s.Fallen += SwarmFell;
            s.Angry = true;
        }

        private void SwarmFell(int i, Vector3 at, bool struck)
        {
            if (_run == null || !struck) return;
            BattleFighter f = _run.Party.Of(_run.Swarm.FelledBy);
            if (f != null) Killed(f);
        }

        private int PreyOfAnchor(int anchor) { return _run.Party.Count + anchor; }

        // ------------------------------------------------------------------ the waves

        private void WaveCalled(int wave, int aims)
        {
            HeartRun r = _run;
            _total = HeartfallRules.Bodies(wave, r.Book.Fighters);
            _foesLeft = HeartfallRules.Foes(wave, r.Book.Fighters, r.Tier);
            _poured = 0;
            _pour = 0f;
            _pourFrom = 0;
            _winged = _turned = false;
            _foeAt = 0f;
            bool flood = HeartfallRules.IsFlood(wave) || aims == 0;
            for (int i = 0; i < _mouth.Length; i++)
            {
                if ((aims & (1 << i)) == 0 && !flood) continue;
                BreachLook.Open(_mouth[i]);
                if ((aims & (1 << i)) != 0) HeartFx.WaveLine(_mouth[i].transform.position, _field.Anchors[i].At, 4f);
            }
            SwarmFx.WaveRoar(wave, _mouthFamily[First(aims)]);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Pad.Rumble(0.4f, 0.1f, 0.6f);
            Say(aims == 0 ? "No anchor stands. They come for you." : flood ? "THE TIDE. Every mouth opens." : "Wave " + wave + " runs at " + AnchorNames(aims) + ".", 4f);
        }

        private static int First(int bits) { for (int i = 0; i < 3; i++) if ((bits & (1 << i)) != 0) return i; return 0; }

        private static string AnchorNames(int bits)
        {
            string s = "";
            for (int i = 0; i < 3; i++) if ((bits & (1 << i)) != 0) s += (s.Length > 0 ? " and " : "") + (i + 1);
            return s.Length > 1 ? "anchors " + s : "anchor " + s;
        }

        private void WaveComes(int wave, int aims)
        {
            _run.Swarm.Angry = true;
            for (int i = 0; i < _mouth.Length; i++)
            {
                if ((aims & (1 << i)) == 0) continue;
                BreachLook.Stage(_mouth[i], wave, HeartfallRules.Waves);
                BreachLook.Pour(_mouth[i], true);
            }
        }

        /// <summary>The stream leaves its mouth and comes out of another one: a new line on the ground shows where it runs.</summary>
        private void WaveTurns(int wave, int aims)
        {
            for (int i = 0; i < _mouth.Length; i++)
            {
                if (_mouth[i] == null) continue;
                bool now = (aims & (1 << i)) != 0;
                if (now)
                {
                    BreachLook.Open(_mouth[i]);
                    BreachLook.Stage(_mouth[i], wave, HeartfallRules.Waves);
                    HeartFx.WaveLine(_mouth[i].transform.position, _field.Anchors[i].At, 4f);
                }
                BreachLook.Pour(_mouth[i], now);
            }
            SwarmFx.WaveRoar(wave, _mouthFamily[First(aims)]);
            if (Game.Cam != null) Game.Cam.Shake(0.3f);
            Pad.Rumble(0.5f, 0.2f, 0.5f);
            Say("THE WAVE TURNS. It runs at " + AnchorNames(aims) + ".", 4f);
        }

        private void TickStorm(float dt)
        {
            HeartRun r = _run;
            HeartfallBook b = r.Book;
            for (int i = 0; i < _field.Anchors.Count; i++) _field.Show(i, b.Charge[i]);
            if (b.WaveIs != HeartfallBook.WavePart.Run || r.Swarm == null) return;
            if (!r.Quiet) Pour(dt);
            if (!_turned && HeartfallRules.Turns(b.Wave) && _poured >= _total / 2)
            {
                _turned = true;
                b.TurnWave();
            }
            if (b.Wave == 3 && !_winged && b.WaveTime > 9f) Wings();
            if (_foesLeft > 0 && b.WaveTime > 5f && Time.time >= _foeAt && _foes.Count < HordeRules.MostFull && !r.Quiet)
            {
                _foeAt = Time.time + 4f;
                StepOut(Mathf.Max(0, First(b.WaveAims)), b.Wave >= 4 && _foesLeft == 1 ? 1 : 0);
                _foesLeft--;
            }
            if (_poured >= _total && _foesLeft <= 0 && _foes.Count == 0 && r.Swarm.Alive <= Mathf.CeilToInt(_total * 0.07f)) b.WaveBeaten();
        }

        private void Pour(float dt)
        {
            HeartRun r = _run;
            int aims = r.Book.WaveAims;
            if (_poured >= _total) return;
            // No anchor left: every mouth pours, and all of them run at the fighters.
            if (aims == 0) aims = 7;
            int most = HordeRules.Cap(0);
            if (r.Swarm.Alive >= most) return;
            _pour = Mathf.Min(_pour + HordeRules.Pour(r.Tier) * (r.Press < 1f ? 1.25f : 1f) * dt, 6f);
            while (_pour >= 1f && _poured < _total && r.Swarm.Alive < most)
            {
                _pour -= 1f;
                int from = NextMouth(aims);
                Vector3 tear = _mouth[from].transform.position, to = MathUtil.Flat(_field.Anchors[from].At - tear);
                float yaw = MathUtil.YawOf(to);
                Vector3 way = MathUtil.DirFromYaw(yaw + Roll(-40f, 40f));
                Vector3 at = tear + MathUtil.DirFromYaw(yaw + 90f) * (Roll(-1f, 1f) * BreachShapes.TearWide(r.Tier)) + way * 0.4f;
                int kind = (int)(Roll() < 0.3f ? GauntletRules.Beats(_mouthFamily[from]) : _mouthFamily[from]);
                // Three of four want the anchor, the others go for whoever is near.
                int prey = r.Book.Stands(from) && Roll() < 0.75f ? PreyOfAnchor(from) : -1;
                if (r.Swarm.Add(kind, at, way, prey) < 0) return;
                _poured++;
            }
        }

        private int NextMouth(int aims)
        {
            for (int n = 0; n < 3; n++)
            {
                _pourFrom = (_pourFrom + 1) % 3;
                if ((aims & (1 << _pourFrom)) != 0) return _pourFrom;
            }
            return 0;
        }

        /// <summary>The third wave has wings: rows of flyers go for whoever is in the air, or dive at the fighters.</summary>
        private void Wings()
        {
            _winged = true;
            int from = First(_run.Book.WaveAims);
            Vector3 tear = _mouth[from].transform.position + Vector3.up * 3f;
            _run.Swarm.MakeRoom(12, tear);
            _run.Swarm.BeginWings(tear, _mouthFamily[from]);
            for (int i = 0; i < 12; i++) _run.Swarm.Fly((int)_mouthFamily[from], i);
            SwarmFx.WaveRoar(5, _mouthFamily[from]);
        }

        private void WaveHeld(int wave)
        {
            for (int i = 0; i < _mouth.Length; i++)
            {
                BreachLook.Pour(_mouth[i], false);
                BreachLook.Stage(_mouth[i], 0, HeartfallRules.Waves);
            }
            if (_run.Swarm != null) _run.Swarm.ShatterAll();
            for (int i = 0; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                if (_run.Book.IsUp(i) && f.Here) f.Body.Health.Heal(f.Body.Health.MaxHealth * 0.12f);
            }
            if (wave < HeartfallRules.Waves) Say("Wave " + wave + " held.", 2.5f);
        }

        // ------------------------------------------------------------------ the anchors

        private void AnchorStruck(int i, float damage, CharacterBase by)
        {
            if (_run == null) return;
            bool was = _run.Book.Anchors[i] > _run.Book.AnchorFull * 0.35f;
            if (damage > 0f) _bittenAt[i] = Time.time;
            _run.Book.AnchorStruck(i, damage);
            if (was && _run.Book.Stands(i) && _run.Book.Anchors[i] <= _run.Book.AnchorFull * 0.35f) Say("Anchor " + (i + 1) + " is breaking.", 3f);
        }

        private void AnchorFull(int i)
        {
            BattleSounds.Play(BattleSounds.Clip.Loaded, WarFamily.Glass, _field.Anchors[i].TipAt, 1f, 0.8f);
            Say("Anchor " + (i + 1) + " is full. Let it sing now, or keep it for the Titan.", 5f);
            MoveBook.Teach("heart.song");
        }

        /// <summary>The moment of the act: one held note, and everything in the ring lifts, hangs and breaks.</summary>
        private void AnchorSings(int i, int fighter)
        {
            HeartRun r = _run;
            HeartField.Anchor a = _field.Anchors[i];
            float ring = HeartfallRules.SongRing(r.Book.Fighters);
            _field.Flash(i);
            HeartFx.AnchorSong(a.At, ring);
            CombatDirector.Slow(0.5f, 0.4f);
            if (Game.Cam != null) Game.Cam.Shake(0.5f);
            Pad.Rumble(0.7f, 0.7f, 0.8f);
            int broke = 0;
            StartCoroutine(After(0.3f, () =>
            {
                broke = r.Swarm != null ? r.Swarm.BreakWithin(a.At, ring, ring / 0.7f) : 0;
                for (int k = 0; k < _foes.Count; k++)
                {
                    NpcController n = _foes[k].Npc;
                    if (n == null || n.IsDead || MathUtil.FlatDistance(n.transform.position, a.At) > ring) continue;
                    n.Health.TakeDamage(DamageInfo.Make(n.Health.MaxHealth * 0.45f, n.ChestPosition, MathUtil.Flat(n.transform.position - a.At).normalized, r.Party[fighter].Body.gameObject, DamageType.Power));
                    if (!n.IsDead) n.Knockdown(MathUtil.Flat(n.transform.position - a.At).normalized * 5f + Vector3.up * 4f, n.ChestPosition, 1.6f);
                }
                _tally.Best(fighter, 12f + broke, "an anchor song that broke " + broke);
            }));
        }

        private void AnchorLost(int i, int standing)
        {
            HeartFx.AnchorDies(_field.Anchors[i].At);
            _field.AnchorDies(i);
            if (_anchorBlip[i] != null) Blip.Remove(_anchorBlip[i]);
            _anchorBlip[i] = null;
            BreachLook.Pour(_mouth[i], false);
            int aims = _run.Book.WaveAims;
            for (int k = 0; k < 3; k++) if ((aims & (1 << k)) != 0) BreachLook.Pour(_mouth[k], true);
            if (Game.Cam != null) Game.Cam.Shake(0.7f);
            Say(standing == 0 ? "The last anchor is gone. The Titan will be strong." : "An anchor is lost. The Titan grows stronger.", 4.5f);
        }

        /// <summary>The mouths close and the marks go. The anchors stay for the Titan.</summary>
        private void EndStormField()
        {
            SendFoesAway(false);
            for (int i = 0; i < _mouth.Length; i++)
            {
                if (_mouth[i] != null) BreachLook.Fold(_mouth[i], true);
                _mouth[i] = null;
                if (_anchorBlip[i] != null) Blip.Remove(_anchorBlip[i]);
                _anchorBlip[i] = null;
            }
        }

        private void EndStorm()
        {
            EndStormField();
            HordeSwarm s = _run != null ? _run.Swarm : null;
            if (s == null) return;
            s.Fallen -= SwarmFell;
            s.Angry = false;
            s.Clear();
            s.Preys.Clear();
        }

        // ------------------------------------------------------------------ full enemies

        private void StepOut(int mouth, int rank)
        {
            HeartRun r = _run;
            WarFamily family = _stepped % 3 == 2 ? GauntletRules.Beats(_mouthFamily[mouth]) : _mouthFamily[mouth];
            CrewKind kind = (CrewKind)Random.Range(0, 4);
            GangDef g = Gangs.Get(CrewOf[(int)family * 2 + (_stepped & 1)]);
            Appearance look = g != null ? Gangs.Look(g, _looks) : Appearance.Random(_looks);
            _stepped++;
            Vector3 tear = _mouth[mouth] != null ? _mouth[mouth].transform.position : r.Site.At(HeartfallRules.AnchorAngle(mouth), HeartfallRules.MouthRing);
            float yaw = MathUtil.YawOf(MathUtil.Flat(r.Site.Centre - tear));
            Vector3 at = r.Site.Floor(tear + MathUtil.DirFromYaw(yaw + Roll(-50f, 50f)) * 2f);
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
            if (n == null) return;
            HeartFoe foe = new HeartFoe { Npc = n };
            _foes.Add(foe);
            n.transform.SetParent(r.Home, true);
            n.Persistent = true;
            n.MissionTag = HeartRun.Tag;
            n.DropsLoot = false;
            n.CashDrop = 0;
            string name = (rank > 0 ? "Elite, " : "") + CrewRules.Name(family, kind);
            n.FightAs(kind, family, rank);
            if (rank > 0) n.MakeElite(name);
            n.DisplayName = name;
            n.OnKilled = who =>
            {
                if (_run == null) return;
                BattleFighter f = _run.Party.Of(who.Health.LastAttacker);
                if (f != null) Killed(f);
            };
            foe.Blip = Blip.Add(BlipKind.Enemy, n.transform, at, CrystalUi.Family(family), "", name, false);
            BattleFighter near = r.Party.Nearest(at, r.Book);
            if (near != null) n.Attack(near.Body);
            SwarmFx.Spawn(at, (int)family);
            BattleFx.Ring(family, at + Vector3.up * 0.12f, Vector3.up, 0.4f, rank > 0 ? 3.2f : 2.2f, 0.25f, 0.5f, true);
        }

        private void TickFoes()
        {
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                NpcController n = _foes[i].Npc;
                if (n != null && !n.IsDead) continue;
                if (_foes[i].Blip != null) Blip.Remove(_foes[i].Blip);
                _foes.RemoveAt(i);
            }
        }

        private void SendFoesAway(bool hard)
        {
            for (int i = 0; i < _foes.Count; i++)
            {
                if (_foes[i].Blip != null) Blip.Remove(_foes[i].Blip);
                NpcController n = _foes[i].Npc;
                if (n == null) continue;
                if (!hard) n.RingRetire(true);
                n.transform.SetParent(null, true);
                Destroy(n.gameObject, hard ? 0f : 1.4f);
            }
            _foes.Clear();
        }
    }
}
