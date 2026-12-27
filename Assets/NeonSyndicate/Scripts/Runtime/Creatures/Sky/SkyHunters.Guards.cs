using System;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The guardians of the three aeries: Oriss over Windrest, Karth over Cinderperch, Nyvael over the Crown of Dusk. Each circles its
    /// nest, seen from far away, and wakes when he comes with his pet. Beaten, it leaves the nest open for good (BondSave.Guardians).
    /// Whoever loses is set down on the land below. A gift he already has never asks for a fight.
    /// </summary>
    public sealed partial class SkyHunters
    {
        private const float SeenFrom = 330f, GoneFrom = 460f, WakesAt = 47f, HoldsTo = 200f, Remembers = 90f;
        private static readonly string[] GuardNames = { "Oriss", "Karth", "Nyvael" };
        private static readonly string[] GuardTitles = { "the Gale Keeper", "the Cinder Talon", "the Dusk Mother" };
        private static readonly string[] GuardWords = { "Earn the wind.", "Earn the fire.", "Earn the dark." };
        private static readonly string[] GuardBodies = { "rime_griffin", "quartz_drake", "violet_wyvern" };
        private static readonly float[] GuardSizes = { 2.2f, 1.2f, 2.3f };

        private SkyHunter _guard;
        private int _guardAt = -1;
        private Task<CreatureBody> _guardBody;
        private float _guardFar, _guardRest, _kept, _keptUntil;
        private int _keptOf = -1;
        private bool _guardOn;

        /// <summary>The name of the guardian of an aerie.</summary>
        public static string GuardName(int i) { return GuardNames[Mathf.Clamp(i, 0, GuardNames.Length - 1)]; }

        /// <summary>True while a guardian fights him (for the bar on the screen).</summary>
        public static bool Guardian(out CharacterBase boss, out float poise, out string label)
        {
            SkyHunters s = Instance;
            boss = null;
            poise = 0f;
            label = "";
            if (s == null || !s._guardOn || s._guard == null || s._guard.Body == null || s._guard.Body.IsDead) return false;
            boss = s._guard.Body;
            poise = Mathf.Clamp01(s._guard.Body.Poise / Mathf.Max(1f, s._guard.Body.MaxPoise));
            label = s._guard.Late ? "SECOND HALF" : "GUARDIAN";
            return true;
        }

        private static CreatureLook GuardLook(int i)
        {
            string id = GuardBodies[i];
            CreatureLook k = CreatureLooks.For(id, 61724 + i * 131).Clone();
            ObsidianLookH8S.Apply(k, id);
            CrystalFamilyH8S f = i == 0 ? CrystalFamilyH8S.Azure : i == 1 ? CrystalFamilyH8S.Ember : CrystalFamilyH8S.Amethyst;
            k.Species = id;
            k.FamilyH8S = f;
            k.Hide = ObsidianPaletteH8S.BodyCell(ObsidianPaletteH8S.RegionalBody(f));
            k.Membrane = k.Hide;
            k.Crystal = ObsidianPaletteH8S.CrystalCell(f, ObsidianPaletteH8S.Mid);
            k.Glow = ObsidianPaletteH8S.GlowCell(f);
            k.ClusterH8S = 0.9f;
            k.Crest = true;
            k.Scale *= GuardSizes[i];
            return k;
        }

        /// <summary>Over a nest whose guardian is still up there nothing wild comes, not even while the guardian catches its breath.</summary>
        private bool GuardedSky(PlayerController p) { return _guard != null && _guard.Body != null && (p.transform.position - AerieRules.Place(_guardAt)).sqrMagnitude < HoldsTo * HoldsTo; }

        private void TickGuards(PlayerController p, float dt)
        {
            BondSystem b = Game.Bonds;
            if (b == null) return;
            if (_guard != null && _guard.Body == null) DropGuard();
            if (_guard == null)
            {
                int near = -1;
                float best = SeenFrom;
                for (int i = 0; i < AerieRules.Count; i++)
                {
                    if (b.NestOpen(i)) continue;
                    float d = (AerieRules.Place(i) - p.transform.position).magnitude;
                    if (d >= best) continue;
                    best = d;
                    near = i;
                }
                if (near < 0 || p.IsDead || (Game.Inner != null && Game.Inner.IsInner))
                {
                    _guardBody = null;
                    return;
                }
                if (_guardBody == null || _guardAt != near)
                {
                    _guardAt = near;
                    CreatureLook look = GuardLook(near);
                    _guardBody = Task.Run(() => CreatureBuilder.Build(look, 2));
                }
                else if (_guardBody.IsCompleted) RaiseGuard();
                return;
            }
            if (_guard.Body.IsDead)
            {
                GuardFell(p, b);
                return;
            }
            Vector3 nest = AerieRules.Place(_guardAt);
            float far = (p.transform.position - nest).magnitude;
            if (!_guardOn)
            {
                if (far > GoneFrom || b.NestOpen(_guardAt)) DropGuard();
                else if ((far < WakesAt || _guard.Phase != SkyPhase.Perch) && Time.time > _guardRest && !p.IsDead && b.Active != null && !b.GiftOn && !b.RiteOn) WakeGuard(p, b);
                return;
            }
            CombatDirector.MarkCombat();
            _guardFar = far > HoldsTo ? _guardFar + dt : 0f;
            if (p.IsDead || _guardFar > 8f) EndGuard(b);
            else if (p.Health.Health < p.Health.MaxHealth * 0.12f) SetDown(p, b);
        }

        /// <summary>This is the guardian of a nest and it does not fight now (its bar stays away until it wakes).</summary>
        internal bool Rests(Creature c) { return c != null && _guard != null && _guard.Body == c && !_guardOn; }

        private void RaiseGuard()
        {
            Task<CreatureBody> made = _guardBody;
            _guardBody = null;
            if (made.IsFaulted || made.Result == null)
            {
                Log.Warn("Sky: the body of " + GuardNames[_guardAt] + " could not be built.");
                _guardRest = Time.time + 60f;
                return;
            }
            try
            {
                CreatureSpecies sp = CreatureSpeciesDb.Get(GuardBodies[_guardAt]);
                Vector3 nest = AerieRules.Place(_guardAt);
                Creature c = Creature.Spawn(sp, nest + new Vector3(24f, 10f, 0f), 0f, new CreatureSpawnOptions
                {
                    Tag = "sky_guardian", Hostile = true, Persistent = true, NoRewards = true, DisplayName = GuardNames[_guardAt] + ", " + GuardTitles[_guardAt], Seed = 61724 + _guardAt * 131
                }, made.Result, null);
                if (Game.Creatures != null && Game.Creatures.Live != null && !Game.Creatures.Live.Contains(c)) Game.Creatures.Live.Add(c);
                _guard = new SkyHunter(c, 2 + _guardAt, AerieRules.Family(_guardAt)) { Home = nest };
                if (!c.SkyTake(_guard))
                {
                    Log.Warn("Sky: " + GuardNames[_guardAt] + " cannot fly.");
                    c.Despawn(false);
                    _guard = null;
                    return;
                }
                _all.Add(_guard);
                Log.Info("Sky: " + GuardNames[_guardAt] + " circles over " + AerieRules.Name(_guardAt) + ".");
            }
            catch (Exception e)
            {
                Log.Exception("Sky: guardian", e);
                _guard = null;
            }
        }

        private void DropGuard()
        {
            if (_guard != null)
            {
                _all.Remove(_guard);
                if (_guard.Body != null && !_guard.Body.IsDead) _guard.Body.Despawn(false);
            }
            _guard = null;
            _guardOn = false;
            _guardAt = -1;
        }

        private void WakeGuard(PlayerController p, BondSystem b)
        {
            _guardOn = true;
            _guardFar = 0f;
            Clear();
            Creature c = _guard.Body;
            c.Health.MaxHealth = SkyFightRules.GuardianHealth(StageOf(p), PetRideRules.Flies(b.Active.Archetype), (int)Settings.Difficulty);
            // It remembers a fight that was broken off a moment ago: only a part of its strength has come back.
            float left = _keptOf == _guardAt && Time.time < _keptUntil ? Mathf.Clamp01(_kept + 0.12f) : 1f;
            c.Health.Health = c.Health.MaxHealth * left;
            c.SkyAnger(p);
            _guard.Wake();
            _strikeAt = Time.time + 2.4f;
            CreatureAudio.Play(c.Species, CreatureCry.Roar, p.transform.position + (c.transform.position - p.transform.position).normalized * 16f, c.Size);
            PetTitle.Show((GuardNames[_guardAt] + ", " + GuardTitles[_guardAt]).ToUpperInvariant(), GuardWords[_guardAt], PetHeartRules.Ink(_guard.Family), 4f, false);
            if (Game.Cam != null) Game.Cam.Shake(0.35f);
            if (p.Combat != null) p.Combat.SkyLock(c);
            MoveBook.Teach("sky.fight");
            Log.Info("Sky: " + GuardNames[_guardAt] + " wakes, health " + Mathf.RoundToInt(c.Health.MaxHealth) + ".");
        }

        /// <summary>He fell or fled: it goes back to its nest and heals.</summary>
        private void EndGuard(BondSystem b)
        {
            _guardOn = false;
            _guardRest = Time.time + 5f;
            if (_guard.Body != null && _guard.Body.Health != null) _kept = _guard.Body.Health.Health / Mathf.Max(1f, _guard.Body.Health.MaxHealth);
            _keptOf = _guardAt;
            _keptUntil = Time.time + Remembers;
            _guard.Settle();
            b.Say(GuardNames[_guardAt] + " still keeps the nest.", 5f, false);
        }

        /// <summary>He is nearly beaten: both are set down on the land below with half their health.</summary>
        private void SetDown(PlayerController p, BondSystem b)
        {
            EndGuard(b);
            _guardRest = Time.time + 14f;
            BattleFx.ScreenDim(0.95f, 0.8f);
            if (p.Mounted) p.DropMount();
            Vector3 nest = AerieRules.Place(_guardAt), at = PedManager.Ground(new Vector3(nest.x, 60f, nest.z));
            Vector3 safe = Game.Root != null ? Game.Root.SafeRespawnPoint(at) : at;
            if (MathUtil.FlatDistance(safe, at) < 160f) at = safe;
            p.Teleport(at + Vector3.up * 0.1f, p.transform.eulerAngles.y);
            p.Health.Health = Mathf.Max(p.Health.Health, p.Health.MaxHealth * 0.5f);
            b.SetDown();
        }

        private void GuardFell(PlayerController p, BondSystem b)
        {
            int i = _guardAt;
            WarFamily f = AerieRules.Family(i);
            _all.Remove(_guard);
            Vector3 at = _guard.Body.ChestPosition;
            _guard = null;
            _guardOn = false;
            _guardAt = -1;
            FamilyCrystals.Give(f, 6, true);
            BattleFx.Impact(at, Vector3.up, f, 3f);
            LookPower.Burst(at - Vector3.up, at, PetHeartRules.MarkOf(f), 2f);
            b.OpenNest(i, GuardNames[i]);
        }

        /// <summary>For tests and pictures: strikes the guardian that fights now down to a share of its health (0 = beaten).</summary>
        public string GuardNow(float share)
        {
            if (_guard == null || _guard.Body == null) return "no guardian here";
            if (share <= 0f) _guard.Body.Health.TakeDamage(DamageInfo.Make(999999f, _guard.Body.ChestPosition, Vector3.down, Game.Player.gameObject, DamageType.Power));
            else _guard.Body.Health.Health = _guard.Body.Health.MaxHealth * share;
            return _guard.State;
        }
    }
}
