using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The waves of a fight at a keep. While the ward is down and the siphon runs (or a counterattack is fought) the
    /// pacing director (OnslaughtRules: build up, a short peak, fade, a long relax) reads how hard the fight is from the
    /// damage the player takes and the kills near him, and the garrison spawns its bodies through the game's own
    /// spawners, never past the quality level's body cap. A local quiet lease keeps the ambient spawners, world events
    /// and roaming champions out of the keep while any fight runs there.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>Automatic aggressive producers stay out of this radius around a keep while a fight runs there.</summary>
        public const float QuietRadius = 95f;

        private OnslaughtDirector _director;
        private string _directorKeep;
        private int _shownCycle = -1;
        private OnslaughtPhase _shownPhase = OnslaughtPhase.Relax;
        private float _damageTaken;
        private CharacterHealth _hookedHealth;
        private string _quietOwner;

        /// <summary>The pacing director of the fight running now, or null.</summary>
        public OnslaughtDirector Director { get { return _director; } }

        /// <summary>Every frame of play: the director decides how many bodies come, the garrison brings them.</summary>
        private void TickWaves(float dt)
        {
            HookPlayer(Game.Player != null ? Game.Player.Health : null);
            KeepQuiet();
            bool outside;
            string fight = WaveFight(out outside);
            if (fight == null || _garrison == null || _garrison.View.Definition.id != fight)
            {
                EndWaves();
                return;
            }
            if (_director == null || _directorKeep != fight) StartWaves(fight);
            OnslaughtInput input = new OnslaughtInput
            {
                Dt = dt,
                DamageTaken = _damageTaken,
                PlayerMaxHealth = Game.Player != null && Game.Player.Health != null ? Game.Player.Health.MaxHealth : 100f,
                NearbyKills = _garrison.ReadKills(),
                AliveBodies = Mathf.CeilToInt(_garrison.AliveBodies),
                BodyCap = KeepGarrison.BodyCap()
            };
            _damageTaken = 0f;
            int count = _director.Tick(input);
            for (int i = 0; i < count; i++) if (!_garrison.SpawnWaveBody(outside)) break;
            if (_director.Cycle != _shownCycle || _director.Phase != _shownPhase)
            {
                if (_director.Phase == OnslaughtPhase.BuildUp && _director.Cycle != _shownCycle)
                    CrystalWarSounds.Play(CrystalWarSounds.Clip.Alarm, _garrison.View.Center + Vector3.up * 6f, 0.6f, 1.15f, 200f);
                _shownCycle = _director.Cycle;
                _shownPhase = _director.Phase;
            }
        }

        /// <summary>The keep whose waves run now: a siege with the ward down and the siphon not yet full, or a counterattack.</summary>
        private string WaveFight(out bool outside)
        {
            outside = false;
            string siege = Book.ActiveSiege;
            if (siege != null)
            {
                KeepStatus s = Book.Status(siege);
                if (s.State == SiegeState.WardDown || (s.State == SiegeState.Siphoning && !s.SiphonFull)) return siege;
            }
            string attack = Book.ActiveAttack;
            if (attack != null)
            {
                outside = true;
                return attack;
            }
            return null;
        }

        private void StartWaves(string id)
        {
            KeepStatus s = Book.Status(id);
            KeepView v = View(id);
            float budget = OnslaughtRules.CycleBudget(GearScore.Tier, s != null ? s.Level : 1, OnslaughtRules.PartyMultiplier);
            _director = new OnslaughtDirector(WarRandom.Hash(Game.Seed, v != null ? v.Index : 0, Book.Revision), budget);
            _directorKeep = id;
            _shownCycle = -1;
            _damageTaken = 0f;
            Log.Info(LogPrefix + TitleOf(id) + ": waves begin (threat budget " + budget.ToString("0.0") + " bodies a cycle, cap " + KeepGarrison.BodyCap() + ").");
        }

        private void EndWaves()
        {
            if (_director == null) return;
            Log.Info(LogPrefix + TitleOf(_directorKeep) + ": waves end after " + _director.SpawnedTotal + " bodies in " + (_director.Cycle + 1) + " cycles.");
            _director = null;
            _directorKeep = null;
        }

        private void HookPlayer(CharacterHealth h)
        {
            if (h == _hookedHealth) return;
            if (_hookedHealth != null) _hookedHealth.Damaged -= OnPlayerDamaged;
            _hookedHealth = h;
            if (h != null) h.Damaged += OnPlayerDamaged;
        }

        private void OnPlayerDamaged(DamageInfo info)
        {
            if (_director != null && !float.IsNaN(info.Amount) && info.Amount > 0f) _damageTaken += info.Amount;
        }

        /// <summary>Holds the keep's area quiet while a fight runs there (and only then).</summary>
        private void KeepQuiet()
        {
            string fight = Book.ActiveSiege ?? Book.ActiveAttack;
            string owner = fight != null ? KeepGarrison.TagPrefix + fight : null;
            // Re-acquired if something else released every lease (the F2 Encounters page can).
            if (owner == _quietOwner && (owner == null || LocalQuiet.Holds(owner))) return;
            if (owner != _quietOwner) ReleaseQuiet();
            KeepView v = fight != null ? View(fight) : null;
            if (v == null) return;
            LocalQuiet.AcquireAdmission(owner, v.Center, QuietRadius);
            _quietOwner = owner;
        }

        private void ReleaseQuiet()
        {
            if (_quietOwner == null) return;
            LocalQuiet.Release(_quietOwner);
            _quietOwner = null;
        }
    }
}
