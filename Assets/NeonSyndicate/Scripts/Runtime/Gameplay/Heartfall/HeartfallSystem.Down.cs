using UnityEngine;

namespace NeonSyndicate
{
    // Close calls. At zero health a fighter is down, not out: the pet stands over him, a few weak swarmers come near, and any kill
    // of his or his pet's lifts him. Under a quarter of his health his blows fill the bond bar much faster (Rally).
    public sealed partial class HeartfallSystem
    {
        private const int PreyForHim = 4;
        private readonly HeartDown[] _ring = new HeartDown[HeartfallRules.MostFighters];
        private readonly Interactable[] _hand = new Interactable[HeartfallRules.MostFighters];
        private bool _rally;
        private readonly float[] _preyAt = new float[HeartfallRules.MostFighters];
        private float _safeUntil, _petAt;

        /// <summary>A deadly blow on somebody of the battle. True when it does not kill: he goes down instead.</summary>
        public static bool Catches(CharacterBase who)
        {
            HeartfallSystem s = Instance;
            if (!Running || s == null || s._run == null || s._run.Book == null || who == null || (s._scene != Scene.Fighting && s._scene != Scene.Ending)) return false;
            BattleFighter f = null;
            for (int i = 0; i < s._run.Party.Count; i++) if (s._run.Party[i].Body == who) f = s._run.Party[i];
            if (f == null) return false;
            if (who.Health.Health < 1f) who.Health.Revive(1f);
            // The battle is decided: a blow that was still in the air takes nobody off the feet any more.
            if (!s._run.Book.Running) return true;
            s._run.Book.Fell(f.Index);
            f.GoDown();
            return true;
        }

        private void WentDown(int i, int winds)
        {
            BattleFighter f = _run.Party[i];
            if (_ring[i] != null) _ring[i].Gone();
            _ring[i] = HeartFx.Down(f.Body.transform, f.Family);
            // The facet Vigil lets the pet stand a second longer.
            if (f.Mine && Save.Has(1)) _run.Book.Who[i].Left += 1f;
            _preyAt[i] = Time.time + 0.5f;
            if (f.Mine)
            {
                CombatDirector.Slow(0.7f, 0.3f);
                if (Game.Cam != null) Game.Cam.Shake(0.6f);
                Pad.Rumble(1f, 0.2f, 0.5f);
                BattleSounds.Play(BattleSounds.Clip.Break, WarFamily.Void, f.Middle, 1f, 0.5f);
                MoveBook.Teach("heart.down");
            }
            else
            {
                Say(f.Name + " is down. Give them a hand.", 3.5f);
                int index = i;
                _hand[i] = Interactable.Create("Hand for " + f.Name, f.Feet, 3f, "Get " + f.Name + " up", () => _run.Book.Help(index, _run.Party.Mine.Index), _run.Home);
                _hand[i].Priority = 20;
                _hand[i].HeightTolerance = 4f;
            }
        }

        /// <summary>Weak ones come near whoever lies there, so that there is always somebody to beat.</summary>
        private void SendPrey(BattleFighter f)
        {
            HordeSwarm s = _run.Swarm;
            if (s == null || s.Near(f.Feet, 14f) >= PreyForHim) return;
            float yaw = MathUtil.YawOf(f.Body.transform.forward);
            int family = (int)GauntletRules.Beats(f.Family), prey = f.Index;
            for (int k = 0; k < PreyForHim; k++)
            {
                Vector3 at = _run.Site.Floor(f.Feet + MathUtil.DirFromYaw(yaw + (k - 1.5f) * 34f) * (8f + k % 2));
                if (s.Add(family, at, MathUtil.Flat(f.Feet - at).normalized, prey) >= 0) SwarmFx.Spawn(at, family);
            }
            s.Angry = true;
        }

        private void TickDown(float dt)
        {
            HeartfallBook b = _run.Book;
            for (int i = 0; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                // A flame that burns on never takes the last of a fighter: it would go past the Second Wind.
                if (f.Here && f.Body.Health.Burning > 0f && f.Body.Health.Health < 12f) f.Body.Health.Burning = 0f;
                if (b.IsUp(i)) b.Health(i, f.Share);
                if (!b.IsDown(i)) continue;
                float left = Mathf.Clamp01(b.Who[i].Left / HeartfallRules.DownSeconds);
                f.Lies(left);
                if (_ring[i] != null) _ring[i].Left = left;
                if (_hand[i] != null) _hand[i].transform.position = f.Feet;
                if (_preyAt[i] > 0f && Time.time >= _preyAt[i])
                {
                    _preyAt[i] = 0f;
                    SendPrey(f);
                }
                if (!f.Mine || Game.Bonds == null) continue;
                Game.Bonds.StandOver(f.Feet, DangerTo(f));
                PetStrikes(f);
            }
            // An Echo whose body could not be made fights for nobody: when no body is left that stands or may rise, it is over.
            bool anyone = false;
            for (int i = 0; i < _run.Party.Count && !anyone; i++) anyone = _run.Party[i].Here && b.Who[i].State != FighterState.Out;
            if (!anyone) { b.GiveUp(); return; }
            BattleFighter me = _run.Party.Mine;
            float share = me.Share;
            if (b.IsUp(me.Index))
            {
                _tally.Health(share, ActNames[(int)b.Act]);
                float under = Save.Has(0) ? 0.3f : HeartfallRules.RallyUnder;
                if (!_rally && share < under) Rally(true);
                else if (_rally && share > HeartfallRules.RallyEnds) Rally(false);
            }
            else if (_rally) Rally(false);
            if (_safeUntil > 0f && Time.time >= _safeUntil)
            {
                _safeUntil = 0f;
                if (b.IsUp(me.Index)) me.Body.Health.Invulnerable = false;
            }
        }

        /// <summary>His pet fights for him while he lies: it takes the nearest weak one in its reach, and the first it beats lifts him.</summary>
        private void PetStrikes(BattleFighter f)
        {
            HordeSwarm s = _run.Swarm;
            Vector3 pet;
            if (s == null || Time.time < _petAt || HeartfallRules.DownSeconds - _run.Book.Who[f.Index].Left < HeartfallRules.PetStrikesFrom || !f.PetAt(out pet)) return;
            int i = s.Nearest(pet, HeartfallRules.PetStrikeReach);
            if (i < 0) return;
            _petAt = Time.time + HeartfallRules.PetStrikeRest;
            Vector3 prey = s.At(i);
            Game.Bonds.StandOverStrikes(prey);
            StartCoroutine(After(0.34f, () =>
            {
                if (_run == null || !_run.Book.IsDown(f.Index)) return;
                Vector3 at = s.Lives(i) ? s.At(i) : prey;
                BattleFx.Glint(at, f.Family, 3f, 16f, 0.25f);
                if (s.BreakWithin(at, 1.5f, 1.5f) > 0) Killed(f);
            }));
        }

        /// <summary>Where the nearest one who wants him stands.</summary>
        private Vector3 DangerTo(BattleFighter f)
        {
            Vector3 best = f.Feet + f.Body.transform.forward * 6f;
            float bd = 40f * 40f;
            HordeSwarm s = _run.Swarm;
            for (int i = 0; s != null && i < HordeSwarm.Most; i++)
            {
                if (!s.Lives(i)) continue;
                float d = MathUtil.FlatSqrDistance(s.At(i), f.Feet);
                if (d < bd) { bd = d; best = s.At(i); }
            }
            return best;
        }

        private void Rally(bool on)
        {
            _rally = on;
            BondSystem.BarRate = on ? HeartfallRules.RallyFill : 1f;
            HeartFx.Rally(on, _run.Party.Mine.Family);
            if (!on) return;
            if (Game.Hud != null) Game.Hud.CombatText("RALLY", HeartParts.Gold);
            Pad.Rumble(0.3f, 0.5f, 0.4f);
            MoveBook.Teach("heart.rally");
        }

        private void Rose(int i, bool wasOut = false)
        {
            BattleFighter f = _run.Party[i];
            if (_ring[i] != null) _ring[i].Rise();
            _ring[i] = null;
            DropHand(i);
            f.Rise(HeartfallRules.RiseHealth);
            f.FillBar(0.5f);
            if (!f.Mine) return;
            if (Game.Bonds != null) Game.Bonds.StandOverEnds();
            f.Body.Health.Invulnerable = true;
            _safeUntil = Time.time + HeartfallRules.RiseSafe;
            CombatDirector.Slow(0.35f, 0.4f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.6f, 0.9f, 0.5f);
            if (wasOut)
            {
                if (Game.Hud != null) Game.Hud.CombatText("BACK IN THE FIGHT", HeartParts.White);
                return;
            }
            int winds = _run.Book.Winds;
            if (Game.Hud != null) Game.Hud.CombatText("SECOND WIND", HeartParts.White);
            Say(winds == 0 ? "That was the last one." : winds == 1 ? "One left." : winds + " left.", 3f);
        }

        private void WentOut(int i)
        {
            BattleFighter f = _run.Party[i];
            if (_ring[i] != null) _ring[i].Gone();
            _ring[i] = null;
            DropHand(i);
            if (f.Mine && Game.Bonds != null) Game.Bonds.StandOverEnds();
            if (_run.Book.Running) Say(f.Mine ? "You are out. The others hold on until you come back." : f.Name + " is out for now.", 4f);
        }

        private void DropHand(int i)
        {
            if (_hand[i] != null) Destroy(_hand[i].gameObject);
            _hand[i] = null;
        }

        private void EndDown()
        {
            if (_rally) Rally(false);
            _rally = false;
            BondSystem.BarRate = 1f;
            for (int i = 0; i < _ring.Length; i++)
            {
                if (_ring[i] != null) _ring[i].Gone();
                _ring[i] = null;
                DropHand(i);
            }
            if (Game.Bonds != null) Game.Bonds.StandOverEnds();
            PlayerController p = MyBody();
            if (p == null) return;
            if (p.Kneels)
            {
                p.BattleDown(false);
                p.Health.Revive(p.Health.MaxHealth * 0.6f);
            }
            if (_safeUntil > 0f) p.Health.Invulnerable = false;
            _safeUntil = 0f;
        }
    }
}
