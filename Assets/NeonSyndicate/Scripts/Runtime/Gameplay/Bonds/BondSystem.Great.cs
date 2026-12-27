using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one great attack of the one being: hold the right mouse button and tap C (hold LT and tap Y). It burns what is left of
    /// the Bond bar, the ancient sire rises over him, the camera swings round, and for about four seconds one attack fills the
    /// field. Nothing can hurt him meanwhile. Then the two part and the pet rests. The numbers, the moments and the ways are in
    /// GreatRules, the light is GreatFx, the camera PlayerCamera.Great.
    /// </summary>
    public sealed partial class BondSystem
    {
        private sealed class GreatFoe
        {
            public CharacterBase Who;
            public GreatPrey Kind;
            public int Struck;
            public float Seed;
        }

        private bool _greatOn;
        private int _greatPet, _greatLegs, _greatLeg, _greatBosses;
        private float _greatT, _greatSeen, _greatWorth, _greatBar, _greatLook, _greatWay, _wallsT = -1f, _wallsLook;
        private WarFamily _greatHeart;
        private Vector3 _greatAt, _greatDir, _wallsAt, _wallsDir;
        private readonly List<GreatFoe> _greatFoes = new List<GreatFoe>(48);
        private readonly List<Vector3> _greatSpots = new List<Vector3>(48);
        private readonly List<float> _greatWeights = new List<float>(48);
        private readonly Vector3[] _huntPath = new Vector3[GreatRules.HuntMost + 1];
        private readonly int[] _huntWho = new int[GreatRules.HuntMost + 1];

        /// <summary>The side the camera swings to (1 his right, minus 1 his left). The sire rises on the other one.</summary>
        internal float GreatSide { get; private set; } = 1f;

        /// <summary>True while the great attack runs: it moves him, and his own buttons wait.</summary>
        public bool GreatHolds { get { return _greatOn; } }

        /// <summary>Where the camera has to look. False when no great attack runs.</summary>
        internal bool GreatScene(out Vector3 at, out Vector3 dir, out int pet, out float way)
        {
            at = _greatAt;
            dir = _greatDir;
            pet = _greatPet;
            way = _greatWay;
            return _greatOn && _greatT < GreatRules.Length(_greatPet) - 0.25f;
        }

        /// <summary>How high he hangs over firm ground (99 when there is none).</summary>
        private static float OverGround(PlayerController pl, out Vector3 feet)
        {
            RaycastHit hit;
            feet = pl.transform.position;
            if (!Physics.Raycast(feet + Vector3.up * 1f, Vector3.down, out hit, 40f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return 99f;
            float high = feet.y - hit.point.y;
            feet = hit.point;
            return high;
        }

        /// <summary>Why the great attack cannot begin now ("" when it can).</summary>
        public string WhyNoGreat()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || !Whole) return "You two are not one.";
            int pet = PetBattleRules.Index(r.Archetype);
            if (_linkMeter < GreatRules.Needs) return "The bond is too low for " + GreatRules.Name(pet) + ".";
            if (pl.IsDead || pl.IsRagdolled || pl.InVehicle || pl.HeldPerson != null || pl.HeldVehicle != null) return "Not now.";
            Vector3 feet;
            return OverGround(pl, out feet) > GreatRules.Highest ? "Come down first: " + GreatRules.Name(pet) + " needs ground under you." : "";
        }

        /// <summary>The two buttons while they are one. Also the door for tests and pictures.</summary>
        internal bool TryGreat()
        {
            if (_greatOn) return true;
            string why = WhyNoGreat();
            if (why.Length > 0)
            {
                PlayRefuse(true);
                Say(why, 2.5f, true);
                return false;
            }
            BeginGreat(Active, Game.Player);
            return true;
        }

        private static GreatPrey GreatKind(CharacterBase c)
        {
            NpcController n = c as NpcController;
            if (n != null && n.FightsWithCrystal) return n.CrewRank >= 2 ? GreatPrey.Captain : n.CrewRank == 1 ? GreatPrey.Elite : GreatPrey.Crew;
            if (Creature.InSwarm(c)) return GreatPrey.Plain;
            if (ResonanceSystem.IsBossLike(c)) return GreatPrey.Boss;
            if (n != null) return n.IsChampion ? GreatPrey.Captain : n.Elite ? GreatPrey.Elite : GreatPrey.Plain;
            Creature k = c as Creature;
            return k == null ? GreatPrey.Plain : k.Elite ? GreatPrey.Elite : k.SkyBrain != null ? GreatPrey.Crew : GreatPrey.Plain;
        }

        /// <summary>Everybody it may strike. Those who come later are added; the hunt keeps to those it chose.</summary>
        private void GreatGather(PlayerController pl)
        {
            _fieldFoes.Clear();
            _fieldFoes.AddRange(LootCombat.FoesAround(_greatAt + Vector3.up, GreatRules.Reach(_greatPet) + 6f, pl.gameObject));
            for (int i = 0; i < _fieldFoes.Count && _greatFoes.Count < 90; i++)
            {
                CharacterBase c = _fieldFoes[i];
                if (!FairGame(c)) continue;
                bool known = false;
                for (int k = 0; k < _greatFoes.Count && !known; k++) known = _greatFoes[k].Who == c;
                if (known) continue;
                GreatFoe g = new GreatFoe { Who = c, Kind = GreatKind(c), Seed = Random.value };
                if (g.Kind == GreatPrey.Boss) _greatBosses++;
                _greatFoes.Add(g);
            }
        }

        private void BeginGreat(CompanionRecord r, PlayerController pl)
        {
            WarFamily f = HeartOf(r);
            Vector3 cam, look, feet;
            float high = OverGround(pl, out feet);
            if (!View(out cam, out look)) look = pl.transform.forward;
            _greatOn = true;
            _greatPet = PetBattleRules.Index(r.Archetype);
            _greatHeart = f;
            _greatT = _greatSeen = _greatLook = 0f;
            _greatBar = _linkMeter;
            _greatWorth = GreatRules.Worth(_linkMeter);
            _greatAt = feet;
            _greatWay = 0f;
            _greatBosses = _greatLegs = _greatLeg = 0;
            _greatFoes.Clear();
            _bosses.Clear();
            GreatGather(pl);
            _greatSpots.Clear();
            _greatWeights.Clear();
            for (int i = 0; i < _greatFoes.Count; i++)
            {
                _greatSpots.Add(_greatFoes[i].Who.transform.position);
                _greatWeights.Add(GreatRules.Weight(_greatFoes[i].Kind));
            }
            _greatDir = GreatRules.Aim(_greatPet, _greatSpots, _greatWeights, feet, look);
            if (_greatPet == 3) PlanHunt();
            float yaw = MathUtil.YawOf(_greatDir);
            if (high > 0.4f) pl.Teleport(feet + Vector3.up * 0.05f, yaw);
            else pl.GreatLead(yaw);
            RaiseSire(r, feet, yaw);
            for (int i = 0; i < _greatFoes.Count; i++) Pin(_greatFoes[i].Who, _greatFoes[i].Kind == GreatPrey.Boss ? 1.2f : GreatFx.HitAt(_greatPet));
            if (_oneLook != null)
            {
                _oneLook.Roar(1.1f);
                _oneLook.Burn(GreatRules.Length(_greatPet));
                _oneLook.Spread = 1f;
            }
            GreatPose(0f, true);
            CombatDirector.Slow(0.5f, 0.3f);
            CombatDirector.MarkCombat();
            BattleFx.ScreenVignette(BattleFx.Tint(f), ReducedEffectsH8S ? 0.08f : 0.16f, 0.8f);
            GreatCry(CreatureCry.Roar);
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.9f, 0.6f);
            BattleSounds.Play(BattleSounds.Clip.ClashWin, f, feet + Vector3.up * 3f, 1f, 0.6f);
            if (Game.Cam != null) Game.Cam.Shake(0.45f);
            Pad.Rumble(0.9f, 0.9f, 0.6f);
            PetTitle.Show(GreatRules.Name(_greatPet), PetStageRules.SireName(r.Archetype), PetHeartRules.Ink(f), 1.6f, false);
            MoveBook.Used("pet.great");
            _cardRefreshH8S = 0f;
            Log.Info("Bonds: " + GreatRules.Name(_greatPet) + " with " + _linkMeter.ToString("0.00") + " of the bar, " + _greatFoes.Count + " in reach.");
        }

        /// <summary>The sire: the body that GreatFx draws, or its living one. Under a roof it stays small.</summary>
        private void RaiseSire(CompanionRecord r, Vector3 feet, float yaw)
        {
            float height = _greatPet == 0 || _greatPet == 4 ? 10f : _greatPet == 1 ? 8f : _greatPet == 2 ? 11f : 7f;
            RaycastHit hit;
            if (Physics.Raycast(feet - _greatDir * 3f + Vector3.up * 1.5f, Vector3.up, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) height = Mathf.Clamp(hit.distance + 0.8f, 4f, height);
            GreatSide = Game.Cam != null ? Game.Cam.GreatSideFor(_greatPet, _greatAt, _greatDir, _greatWay) : 1f;
            bool real = _sire != null && height > 6.9f;
            Vector3? stand = null;
            GreatFx.Mouth = null;
            PetSire body = _sire;
            GreatFx.BodyOf = real ? (System.Func<int, Transform>)(k => body != null ? body.transform : null) : null;
            if (real)
            {
                float behind, aside, most, hover;
                GreatRules.Stand(_greatPet, out behind, out aside, out most, out hover);
                Vector3 at = PedManager.Ground(feet - _greatDir * behind - MathUtil.RightOf(_greatDir) * (aside * GreatSide) + Vector3.up * 3f);
                stand = at;
                _sire.Rise(at, yaw, _greatHeart, hover, most, 2.2f);
                _sire.LookAt(feet + _greatDir * 18f + Vector3.up);
                if (_greatPet == 0) GreatFx.Mouth = _sire.MouthGrown;
                SirePose(-1f);
            }
            GreatFx.Rise(_greatPet, _greatHeart, feet, _greatDir, height, GreatRules.Length(_greatPet), stand);
            GreatFx.Attack(_greatPet, _greatHeart, feet, _greatDir, GreatRules.Reach(_greatPet), _greatWorth, GreatRules.Length(_greatPet));
        }

        /// <summary>The sire does what he does: it breathes with him, its fists fall with his, it howls, it closes the night.</summary>
        private void SirePose(float was)
        {
            if (_sire == null || !_sire.gameObject.activeSelf) return;
            bool first = was < 0f;
            switch (_greatPet)
            {
                case 0:
                    if (first) _sire.Do(CreatureAction.Breath, 3.4f, 0.22f, 0.9f, null);
                    break;
                case 1:
                    if (first) _sire.Do(CreatureAction.Slam, 2.1f, 0.42f, 0.667f, null);
                    else if (GreatPassed(was, 2.2f)) _sire.Do(CreatureAction.Roar, 1.5f, 0.3f, 0.8f, null);
                    break;
                case 2:
                    if (first) _sire.Do(CreatureAction.Roar, 1.5f, 0.3f, 0.86f, null);
                    else if (GreatPassed(was, 2.4f)) _sire.Do(CreatureAction.Slam, 1.6f, 0.35f, 0.5f, null);
                    break;
                case 3:
                    if (first) _sire.Do(CreatureAction.Roar, 1.9f, 0.3f, 0.86f, null);
                    else if (GreatPassed(was, 2.2f)) _sire.Do(CreatureAction.Roar, 1.5f, 0.3f, 0.86f, null);
                    break;
                default:
                    if (first) _sire.Do(CreatureAction.Roar, 1.7f, 0.3f, 0.86f, null);
                    else if (GreatPassed(was, 2.4f)) _sire.Do(CreatureAction.Slam, 1.5f, 0.35f, 0.534f, null);
                    break;
            }
        }

        private void GreatCry(CreatureCry cry) { CreatureAudio.Play(CreatureSpeciesDb.Get(CryOf[_greatPet]), cry, _greatAt - _greatDir * 4f + Vector3.up * 7f, 9f); }

        private bool GreatPassed(float was, float at) { return was < at && _greatT >= at; }

        private void TickGreat(CompanionRecord r, PlayerController pl, float dt)
        {
            TickWalls(pl, dt);
            if (!_greatOn) return;
            if (r == null || pl == null || pl.IsDead || !Whole || pl.InVehicle || Game.State == GameState.Cutscene || Game.State == GameState.Loading || Game.State == GameState.Title)
            {
                StopGreat();
                return;
            }
            float was = _greatT, len = GreatRules.Length(_greatPet);
            _greatT += dt;
            // The bar burns down with it, and never quite to nothing before it is over.
            _linkMeter = Mathf.Max(0.004f, _greatBar * (1f - _greatT / len));
            CombatDirector.MarkCombat();
            GreatPose(was, false);
            SirePose(was);
            GreatMoments(r, pl, was);
            if (_greatPet == 3) RunHunt(pl, was);
            _greatLook -= dt;
            if (_greatLook <= 0f)
            {
                _greatLook = 0.06f;
                if (_greatPet != 3) GreatStrikes(pl);
                _greatSeen = _greatT;
            }
            if (_greatT >= len) EndGreat(r, pl);
        }

        /// <summary>What his arms do: a gesture of the crystal powers, held for as long as the attack needs it.</summary>
        private void GreatPose(float was, bool first)
        {
            PlayerController pl = Game.Player;
            if (pl == null || pl.Anim == null) return;
            switch (_greatPet)
            {
                case 0:
                    if (first) pl.Anim.HoldPower(CrystalPowerRules.ShardGaze, 3.1f);
                    else if (_greatT > 0.8f && _greatT < 3.05f) pl.GreatLead(MathUtil.YawOf(GreatRules.Turned(_greatDir, GreatRules.Sweep(_greatT) * 0.8f)));
                    break;
                case 1:
                    if (first) pl.Anim.HoldPower(CrystalPowerRules.Cinderfall, 1.22f, true);
                    else if (GreatPassed(was, 1.24f)) pl.Anim.HoldPower(CrystalPowerRules.Cinderfall, 1.3f);
                    break;
                case 2:
                    if (first) pl.Anim.HoldPower(CrystalPowerRules.RocCall, 3.5f);
                    break;
                case 3:
                    if (first) pl.Anim.HoldPower(CrystalPowerRules.VoltDash, 0.55f, true);
                    break;
                default:
                    if (first) pl.Anim.HoldPower(CrystalPowerRules.GhostFrequency, 2.95f);
                    else if (GreatPassed(was, 3.05f)) pl.Anim.CastPower(CrystalPowerRules.MirageStep);
                    break;
            }
        }

        /// <summary>The sounds and shakes of each attack, and what it does to all of them at once.</summary>
        private void GreatMoments(CompanionRecord r, PlayerController pl, float was)
        {
            WarFamily f = _greatHeart;
            Vector3 mid = _greatAt + _greatDir * 6f + Vector3.up;
            switch (_greatPet)
            {
                case 0:
                    if (GreatPassed(was, 0.8f)) GreatSound(BattleSounds.Clip.Beam, mid, 0.55f, 0.35f);
                    if (GreatPassed(was, 1.9f)) GreatSound(BattleSounds.Clip.Beam, mid, 0.62f, 0.25f);
                    if (GreatPassed(was, 3f)) GreatSound(BattleSounds.Clip.Shatter, mid, 0.6f, 0.7f);
                    break;
                case 1:
                    if (GreatPassed(was, 1.4f))
                    {
                        PetSounds.Play(PetSounds.Clip.Slam, mid, 1f, 0.42f);
                        GreatSound(BattleSounds.Clip.WardBreak, mid, 0.5f, 0.9f);
                        if (Game.Fx != null) Game.Fx.GroundDust(_greatAt + _greatDir * 3f, 3.4f, 22);
                        _wallsT = _greatT;
                        _wallsAt = _greatAt;
                        _wallsDir = _greatDir;
                        StrikeThings(r, _greatAt + _greatDir * 8f + Vector3.up, 9f, OwnWorth(r) * 2f, true);
                    }
                    break;
                case 2:
                    if (GreatPassed(was, 0.8f)) GreatSound(BattleSounds.Clip.WardUp, mid, 0.45f, 0.4f);
                    if (GreatPassed(was, 3.2f))
                    {
                        GreatCry(CreatureCry.Attack);
                        GreatSound(BattleSounds.Clip.ClashWin, mid, 0.7f, 0.7f);
                    }
                    if (_greatT > 0.9f && _greatT < 3.2f) Whirl(pl);
                    break;
                case 3:
                    if (GreatPassed(was, 3f)) GreatSound(BattleSounds.Clip.WardBreak, pl.ChestPosition, 0.5f, 0.6f);
                    break;
                default:
                    if (GreatPassed(was, 0.9f)) GreatSound(BattleSounds.Clip.WardUp, mid, 0.42f, 0.45f);
                    if (GreatPassed(was, 1f))
                    {
                        BattleFx.ScreenVignette(BattleFx.Tint(f), ReducedEffectsH8S ? 0.12f : 0.3f, 2.4f);
                        for (int i = 0; i < _greatFoes.Count; i++)
                        {
                            CharacterBase c = _greatFoes[i].Who;
                            if (!FairGame(c) || MathUtil.FlatDistance(c.transform.position, _greatAt) > GreatRules.Reach(4)) continue;
                            // Inside the night everything is slow.
                            Creature k = c as Creature;
                            if (k != null) k.Frost(0.3f, 2.3f);
                            Pin(c, _greatFoes[i].Kind == GreatPrey.Boss ? 1f : 2.3f);
                        }
                    }
                    if (GreatPassed(was, 3.2f)) GreatSound(BattleSounds.Clip.Shatter, mid, 0.45f, 0.9f);
                    break;
            }
        }

        private void GreatSound(BattleSounds.Clip clip, Vector3 at, float pitch, float shake)
        {
            BattleSounds.Play(clip, _greatHeart, at, 1f, pitch);
            if (Game.Cam != null) Game.Cam.Shake(shake);
            Pad.Rumble(Mathf.Clamp01(shake + 0.2f), Mathf.Clamp01(shake + 0.1f), 0.35f);
        }

        /// <summary>The whirl carries those it lifted round him.</summary>
        private void Whirl(PlayerController pl)
        {
            for (int i = 0; i < _greatFoes.Count; i++)
            {
                CharacterBase c = _greatFoes[i].Who;
                if (c == null || c.IsDead || !c.IsRagdolled || c.Ragdoll.HipsBody == null || c.Ragdoll.HipsBody.isKinematic) continue;
                Vector3 off = MathUtil.Flat(c.Ragdoll.HipsBody.position - _greatAt);
                float far = off.magnitude;
                if (far < 0.5f || far > GreatRules.Reach(2) + 4f) continue;
                Vector3 round = MathUtil.RightOf(off / far) * (9f + 0.25f * far), inward = off / far * (7f + 6f * _greatFoes[i].Seed - far) * 1.2f;
                float lift = _greatAt.y + 3.2f + 3.6f * _greatFoes[i].Seed - c.Ragdoll.HipsBody.position.y;
                c.Ragdoll.HipsBody.linearVelocity = Vector3.Lerp(c.Ragdoll.HipsBody.linearVelocity, round + inward + Vector3.up * Mathf.Clamp(lift * 3f, -6f, 8f), 0.35f);
            }
        }

        // ------------------------------------------------------------------ the blows

        private void GreatStrikes(PlayerController pl)
        {
            GreatGather(pl);
            int struck = 0;
            for (int i = 0; i < _greatFoes.Count; i++)
            {
                GreatFoe g = _greatFoes[i];
                if (!FairGame(g.Who)) continue;
                for (int blow = 0; blow < GreatRules.Blows(_greatPet); blow++)
                {
                    if ((g.Struck & (1 << blow)) != 0) continue;
                    if (!GreatRules.Strikes(_greatPet, blow, _greatSeen, _greatT, _greatAt, _greatDir, g.Who.transform.position, g.Who.BodyRadius, g.Seed)) continue;
                    g.Struck |= 1 << blow;
                    if (_greatPet == 2 && blow == 1)
                    {
                        // One bolt out of her eye into each of them.
                        PetFx.TagLink(2, _greatHeart, _greatAt + Vector3.up * 11f, g.Who.ChestPosition, 1.4f, 0.8f);
                        if (struck < 3) BattleSounds.Play(BattleSounds.Clip.Bolt, _greatHeart, g.Who.ChestPosition, 0.8f, 0.8f);
                    }
                    GreatHit(pl, g, GreatRules.Part(_greatPet, blow), _greatAt, blow);
                    struck++;
                }
            }
            if (struck == 0) return;
            if (Game.Cam != null) Game.Cam.Shake(Mathf.Min(0.35f, 0.12f + 0.04f * struck));
            Pad.Rumble(0.5f, 0.7f, 0.1f);
        }

        /// <summary>One blow on one enemy, a share of all it has.</summary>
        private void GreatHit(PlayerController pl, GreatFoe g, float part, Vector3 from, int blow)
        {
            CharacterBase c = g.Who;
            if (!FairGame(c) || part <= 0f) return;
            WarFamily f = _greatHeart;
            float share = GreatRules.Share(g.Kind, _greatBosses) * _greatWorth * part;
            Vector3 chest = c.ChestPosition, away = FlatOr(c.transform.position - from, _greatDir);
            if (g.Kind == GreatPrey.Boss)
            {
                float had = c.Health.Health, want = c.Health.MaxHealth * share;
                LinkFusion.Hit(c, from, want, pl.gameObject, 0f, f);
                float lost = had - c.Health.Health;
                // A glowing core may let more through than was sent: what went over its share goes back.
                if (!c.IsDead && lost > want) c.Health.Health = Mathf.Min(had, c.Health.Health + lost - want);
                if (c.IsDead) return;
                if (ResonanceSystem.StateOf(c) == ResonanceState.None) GauntletMarks.PetMark(c, f, 3f);
                Pin(c, 1f);
                return;
            }
            if (!LinkFusion.Hit(c, from, (c.Health.MaxHealth + c.Health.Armor) * share, pl.gameObject, 60f, f)) return;
            BattleFx.Impact(chest, -away, f, 1.4f);
            if (c.IsDead || c.Health == null) return;
            if (f == WarFamily.Ember) c.Health.Burning = Mathf.Max(c.Health.Burning, 3f);
            else if (f == WarFamily.Glass && _greatPet != 2) Freeze(c);
            if (!Light(c))
            {
                Pin(c, 1.2f);
                return;
            }
            switch (_greatPet)
            {
                case 0: if (blow == 1) c.Knockdown(away * 6f + Vector3.up * 5f, chest, 1f); else Pin(c, 2.4f); break;
                case 1: c.Knockdown(Vector3.up * 8f + away * 3f, chest, 1.2f); break;
                case 2: c.Knockdown(blow == 0 ? Vector3.up * 10f + MathUtil.RightOf(away) * 7f : Vector3.down * 7f + away * 3f, chest, blow == 0 ? 2.6f : 1.2f); break;
                case 3: c.Knockdown(away * 4f + Vector3.up * 5f, chest, 1f); break;
                default: c.Knockdown(away * 9f + Vector3.up * 4f, chest, 1.4f); break;
            }
        }

        /// <summary>The walls of the kiln burn on for a while after it is over.</summary>
        private void TickWalls(PlayerController pl, float dt)
        {
            if (_wallsT < 0f || pl == null) return;
            _wallsT += dt;
            if (_wallsT >= GreatRules.WallsUntil)
            {
                _wallsT = -1f;
                return;
            }
            _wallsLook -= dt;
            if (_wallsT < GreatRules.WallsFrom || _wallsLook > 0f) return;
            _wallsLook = 0.25f;
            List<CharacterBase> near = LootCombat.FoesAround(_wallsAt + _wallsDir * 15f + Vector3.up, 19f, pl.gameObject);
            for (int i = 0; i < near.Count; i++)
                if (FairGame(near[i]) && GreatRules.InWall(_wallsAt, _wallsDir, near[i].transform.position, near[i].BodyRadius)) near[i].Health.Burning = Mathf.Max(near[i].Health.Burning, 2.5f);
        }

        // ------------------------------------------------------------------ the hunt

        /// <summary>The way from one to the next, laid down when it begins. Walls end it.</summary>
        private void PlanHunt()
        {
            _greatLegs = GreatRules.Hunt(_greatAt, _greatDir, _greatSpots, _huntPath, _huntWho);
            for (int i = 1; i <= _greatLegs; i++)
            {
                Vector3 to = PedManager.Ground(_huntPath[i] + Vector3.up * 1.5f), from = _huntPath[i - 1];
                RaycastHit hit;
                if (Mathf.Abs(to.y - from.y) > 4f || Physics.SphereCast(from + Vector3.up * 1.4f, 0.5f, (to - from).normalized, out hit, Mathf.Max(0.1f, (to - from).magnitude - 0.6f), Layers.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    _greatLegs = i - 1;
                    break;
                }
                _huntPath[i] = to;
                _greatWay += MathUtil.FlatDistance(from, to);
            }
            if (_greatLegs > 0) _greatDir = FlatOr(_huntPath[1] - _huntPath[0], _greatDir);
        }

        /// <summary>He is light: leg after leg, and the jaws shut on the last.</summary>
        private void RunHunt(PlayerController pl, float was)
        {
            if (_greatLegs == 0) return;
            float leg = Mathf.Min(0.34f, (GreatRules.HuntUntil - GreatRules.HuntFrom) / _greatLegs), at = (_greatT - GreatRules.HuntFrom) / leg;
            while (_greatLeg < _greatLegs && at >= _greatLeg)
            {
                // The start of a leg.
                Vector3 from = _huntPath[_greatLeg], to = _huntPath[_greatLeg + 1];
                if (_greatLeg > 0) HuntHit(pl, _greatLeg - 1);
                GreatFx.Leg(from, to, _greatHeart);
                pl.Anim.CastPower(CrystalPowerRules.VoltDash);
                BattleSounds.Play(BattleSounds.Clip.Slip, _greatHeart, from + Vector3.up, 1f, 0.7f + 0.04f * _greatLeg);
                if (Game.Cam != null) Game.Cam.Shake(0.12f);
                _greatLeg++;
            }
            if (at >= 0f)
            {
                int i = Mathf.Clamp(Mathf.FloorToInt(at), 0, _greatLegs - 1);
                float k = Mathf.Clamp01(at - i);
                Vector3 from = _huntPath[i], to = _huntPath[i + 1];
                pl.GreatRun(Vector3.Lerp(from, to, k * (2f - k)), MathUtil.YawOf(FlatOr(to - from, _greatDir)));
            }
            if (GreatPassed(was, GreatRules.HuntFrom + leg * _greatLegs)) HuntHit(pl, _greatLegs - 1);
            if (!GreatPassed(was, 3.3f)) return;
            // The jaws of the first wolf shut on the last of them.
            int last = -1;
            for (int i = _greatLegs - 1; i >= 0 && last < 0; i--) last = _huntWho[i];
            if (last < 0 || last >= _greatFoes.Count) return;
            GreatHit(pl, _greatFoes[last], GreatRules.HuntJaws, pl.transform.position, 1);
            if (Game.Cam != null) Game.Cam.Shake(0.5f);
        }

        /// <summary>The end of a leg: the one who stands there is bitten, and whoever stands close by gets a graze.</summary>
        private void HuntHit(PlayerController pl, int leg)
        {
            Vector3 at = _huntPath[leg + 1];
            int who = _huntWho[leg];
            if (who >= 0 && who < _greatFoes.Count)
            {
                GreatHit(pl, _greatFoes[who], 1f / GreatRules.Visits(_huntWho, _greatLegs, who), _huntPath[leg], 0);
                PetSounds.Play(PetSounds.StrikeOf(_greatHeart), at + Vector3.up, 0.8f, 0.8f);
            }
            for (int i = 0; i < _greatFoes.Count; i++)
            {
                GreatFoe g = _greatFoes[i];
                if (i == who || !FairGame(g.Who) || (g.Struck & 1) != 0 || SkyFightRules.FromLane(_huntPath[leg], at, g.Who.transform.position) > 1.8f + g.Who.BodyRadius) continue;
                bool chosen = false;
                for (int k = 0; k < _greatLegs && !chosen; k++) chosen = _huntWho[k] == i;
                if (chosen) continue;
                g.Struck |= 1;
                GreatHit(pl, g, 0.7f, _huntPath[leg], 0);
            }
        }

        // ------------------------------------------------------------------ the end

        /// <summary>It is over: the sire breaks up, the two part and the pet lies down.</summary>
        private void EndGreat(CompanionRecord r, PlayerController pl)
        {
            _greatOn = false;
            GreatFx.End(_greatPet, _greatHeart, pl.transform.position, 1f);
            GreatFx.BodyOf = null;
            GreatFx.Mouth = null;
            if (_sire != null) _sire.Sleep();
            pl.Anim.HoldPower(-1, 0f);
            Vector3 feet = pl.transform.position - _greatDir * 4f;
            EndForm();
            _oneRestAt = _lineRestAt = Time.time + GreatRules.Rest;
            BattleSounds.Play(BattleSounds.Clip.Shatter, _greatHeart, pl.ChestPosition, 1f, 0.6f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.8f, 0.8f, 0.4f);
            LieDown(r, pl, feet, pl.Yaw, _greatHeart, GreatRules.Rest);
            _greatFoes.Clear();
        }

        /// <summary>Something else ends it (he fell, a scene, another pet): no show.</summary>
        private void StopGreat()
        {
            _greatOn = false;
            _wallsT = -1f;
            GreatFx.BodyOf = null;
            GreatFx.Mouth = null;
            _greatFoes.Clear();
            if (_sire != null) _sire.Sleep();
            if (Game.Player != null && Game.Player.Anim != null) Game.Player.Anim.HoldPower(-1, 0f);
            if (_whole) EndForm();
        }

        /// <summary>For tests and pictures: one great attack with a full bar.</summary>
        public string GreatNow()
        {
            _linkMeter = 1f;
            _oneRestAt = 0f;
            string why = WhyNoGreat();
            return why.Length > 0 ? why : TryGreat() ? GreatRules.Name(_greatPet) + ", " + _greatFoes.Count + " in reach, " + _greatBosses + " bosses, way " + _greatWay.ToString("0") : "no";
        }

        /// <summary>What it does now, for tests.</summary>
        public string GreatState() { return _greatOn ? GreatRules.Name(_greatPet) + " " + _greatT.ToString("0.0") + " leg " + _greatLeg + "/" + _greatLegs + " bar " + _linkMeter.ToString("0.00") : "off, bar " + _linkMeter.ToString("0.00") + " rest " + _restLeft.ToString("0"); }
    }
}
