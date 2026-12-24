using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The later Strains at work. Mirrorskin and Twin Roc live here, Flarequartz, Afterimage and Tidemend in the
    /// partials, the eight that answer the battle in StrainWorks.Battle.cs. Everything visible comes from pools, hits that a Strain causes are dealt from the frame loop (never from
    /// inside another hit), and only the player's foes are ever touched. It runs on play time, so a pause freezes it.
    /// </summary>
    public sealed partial class StrainWorks : MonoBehaviour
    {
        /// <summary>One Glassbound enemy whose hits are passed on. Hits of one frame add up and leave together.</summary>
        private sealed class MirrorWatch
        {
            /// <summary>The enemy that carries the glass mark.</summary>
            public CharacterBase Body;
            /// <summary>Its health, whose hits are listened to.</summary>
            public CharacterHealth Health;
            /// <summary>The Strains that own this watch.</summary>
            public StrainWorks Host;
            /// <summary>The listener, kept so it can be taken off again.</summary>
            public Action<DamageInfo> Handler;
            /// <summary>Where the last hit landed.</summary>
            public Vector3 At;
            /// <summary>Damage still to be passed on.</summary>
            public float Pending;
            /// <summary>Seen marked in the last look around.</summary>
            public bool Keep;

            /// <summary>Counts a hit on the watched enemy; the damage leaves in the next frame.</summary>
            public void OnDamaged(DamageInfo info)
            {
                // A hit that Mirrorskin itself dealt never comes back: no feedback between two glass bodies.
                if (Host._passing || Body == null || ResonanceSystem.StateOf(Body) != ResonanceState.Glassbound) return;
                At = Body.ChestPosition;
                Pending += StrainMoreRules.Mirrored(Health.LastApplied + Health.LastArmorApplied, Host._war.StrainStrength);
            }
        }

        private CrystalWarSystem _war;
        private StrainBeams _beams;
        private readonly List<CharacterBase> _foes = new List<CharacterBase>();
        private readonly List<MirrorWatch> _watched = new List<MirrorWatch>();
        private readonly Stack<MirrorWatch> _spare = new Stack<MirrorWatch>();
        private bool _passing;
        private float _mirrorScan, _mirrorCue, _twinAt = -1f, _teachAt;

        /// <summary>Adds the Strains under the war system.</summary>
        public static StrainWorks Create(CrystalWarSystem war)
        {
            GameObject go = new GameObject("Crystal War / Strains at work");
            go.transform.SetParent(war.transform, false);
            StrainWorks w = go.AddComponent<StrainWorks>();
            w._war = war;
            w._beams = new StrainBeams(go.transform);
            StrainSounds.Init(go.transform);
            for (int i = 0; i < StrainRules.All.Length; i++)
            {
                string id = StrainRules.All[i];
                MoveBook.Add(MoveIds[i], "Strains", StrainRules.NameOf(id), StrainMoreRules.PowerOf(id), StrainMoreRules.PowerOf(id), StrainMoreRules.Hint(id));
            }
            w.ListenToBattle();
            return w;
        }

        /// <summary>Move book ids of the Strains, in the order of StrainRules.All.</summary>
        public static readonly string[] MoveIds = BuildMoveIds();

        private static string[] BuildMoveIds()
        {
            string[] ids = new string[StrainRules.All.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = "strain." + StrainRules.All[i];
            return ids;
        }

        private static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        /// <summary>Damage of a Strain: like every power it grows with the player's power, and with the core's level.</summary>
        private float Hit(float plain) { return plain * Abilities.PowerScale * _war.StrainStrength; }

        private bool Socketed(string strain) { return _war != null && _war.Book != null && _war.Book.IsSocketed(strain); }

        private void Update()
        {
            if (_war == null || _war.Book == null || !Game.IsPlaying) return;
            float dt = Time.deltaTime;
            try
            {
                TickMirror();
                if (_twinAt >= 0f && Time.time >= _twinAt) { _twinAt = -1f; TwinStrike(); }
                TickFlare(dt);
                TickDecoy(dt);
                TickTide(dt);
                TickBattle(dt);
                TickTeach();
            }
            catch (Exception e)
            {
                Log.Exception("Strains at work", e);
                enabled = false;
            }
            _beams.Tick(dt);
        }

        private void OnDestroy()
        {
            StopListening();
            DropWatches();
            StopFlare();
            EndDecoy(false);
        }

        /// <summary>A card for each Strain the first time it sits in a socket (never during a mission).</summary>
        private void TickTeach()
        {
            if (Time.unscaledTime < _teachAt) return;
            _teachAt = Time.unscaledTime + 2f;
            WarmBattle();
            if (CrystalWarSystem.StoryMission) return;
            for (int i = 0; i < StrainRules.All.Length; i++) if (Socketed(StrainRules.All[i])) MoveBook.Teach(MoveIds[i]);
        }

        // ================================================================== Mirrorskin

        private void TickMirror()
        {
            if (!Socketed(StrainRules.Mirrorskin)) { if (_watched.Count > 0) DropWatches(); return; }
            for (int i = 0; i < _watched.Count; i++) if (_watched[i].Pending > 0f) PassOn(_watched[i]);
            if (Time.time < _mirrorScan) return;
            _mirrorScan = Time.time + 0.1f;
            for (int i = 0; i < _watched.Count; i++) _watched[i].Keep = false;
            for (int i = 0; i < NpcController.All.Count; i++) Watch(NpcController.All[i]);
            for (int i = 0; i < Creature.All.Count; i++) Watch(Creature.All[i]);
            for (int i = _watched.Count - 1; i >= 0; i--) if (!_watched[i].Keep) Drop(i);
        }

        private void Watch(CharacterBase c)
        {
            if (c == null || c.IsDead || c.Health == null || ResonanceSystem.StateOf(c) != ResonanceState.Glassbound) return;
            for (int i = 0; i < _watched.Count; i++) if (_watched[i].Body == c) { _watched[i].Keep = true; return; }
            MirrorWatch w;
            if (_spare.Count > 0) w = _spare.Pop();
            else
            {
                w = new MirrorWatch { Host = this };
                w.Handler = w.OnDamaged;
            }
            w.Body = c;
            w.Health = c.Health;
            w.Pending = 0f;
            w.Keep = true;
            w.Health.Damaged += w.Handler;
            _watched.Add(w);
        }

        private void Drop(int i)
        {
            MirrorWatch w = _watched[i];
            _watched.RemoveAt(i);
            if (w.Health != null) w.Health.Damaged -= w.Handler;
            w.Body = null;
            w.Health = null;
            w.Pending = 0f;
            _spare.Push(w);
        }

        private void DropWatches()
        {
            for (int i = _watched.Count - 1; i >= 0; i--) Drop(i);
        }

        /// <summary>A fifth of the hit leaps over glass threads to every ally close by.</summary>
        private void PassOn(MirrorWatch w)
        {
            float amount = w.Pending;
            w.Pending = 0f;
            PlayerController p = Game.Player;
            if (p == null || amount < 0.5f) return;
            Color glass = KeepLook.Glow(WarFamily.Glass);
            bool show = Time.time >= _mirrorCue;
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(w.At, StrainMoreRules.MirrorRadius, p.gameObject));
            int reached = 0;
            _passing = true;
            try
            {
                for (int i = 0; i < _foes.Count && reached < StrainMoreRules.MirrorTargets; i++)
                {
                    CharacterBase c = _foes[i];
                    if (c == null || c == w.Body || c.IsDead || c.NeverHarmed) continue;
                    Vector3 to = c.ChestPosition;
                    c.Health.TakeDamage(DamageInfo.Make(amount, to, to - w.At, p.gameObject, DamageType.Power));
                    reached++;
                    _beams.Line(w.At, to, glass, 0.14f, 0.22f, 0.06f);
                    if (show && Game.Fx != null) Game.Fx.GlassBurst(to, glass, Calm ? 4 : 9);
                }
            }
            finally { _passing = false; _foes.Clear(); }
            if (reached == 0 || !show) return;
            _mirrorCue = Time.time + 0.14f;
            if (Game.Fx != null) Game.Fx.Flash(w.At, glass, 2.4f, 4f, 0.15f);
            StrainSounds.Play(StrainSounds.Clip.Mirror, w.At, 0.7f, UnityEngine.Random.Range(0.96f, 1.08f), 45f);
            _war.StrainFired(StrainRules.Mirrorskin);
        }

        // ================================================================== Twin Roc

        /// <summary>The Roc comes round again a moment after its first strike.</summary>
        public void CallTwin()
        {
            _twinAt = Time.time + StrainMoreRules.TwinDelay;
        }

        private void TwinStrike()
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            CharacterBase best = null;
            float bestSqr = float.MaxValue;
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(p.transform.position, StrainMoreRules.TwinReach, p.gameObject));
            for (int i = 0; i < _foes.Count; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead || c.NeverHarmed || ResonanceSystem.StateOf(c) == ResonanceState.None) continue;
                float d = (c.ChestPosition - p.ChestPosition).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = c; }
            }
            _foes.Clear();
            if (best != null) StrikeTwin(best);
        }

        /// <summary>Two wings of lightning close over the target and a bolt falls between them (also the debug button).</summary>
        public void StrikeTwin(CharacterBase target)
        {
            PlayerController p = Game.Player;
            if (p == null || target == null || target.IsDead) return;
            Color storm = KeepLook.Glow(WarFamily.Storm);
            Vector3 at = target.ChestPosition, sky = at + Vector3.up * 24f;
            Vector3 side = MathUtil.Flat(Vector3.Cross(Vector3.up, at - p.ChestPosition));
            side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.right;
            Vector3 back = at + Vector3.up * 5.2f;
            for (int k = 0; k < 3; k++)
            {
                _beams.Wing(back + Vector3.up * (k * 0.45f), side, 6.5f - k * 1.5f, 2.6f, storm, 0.5f - k * 0.12f, 0.5f);
                _beams.Wing(back + Vector3.up * (k * 0.45f), -side, 6.5f - k * 1.5f, 2.6f, storm, 0.5f - k * 0.12f, 0.5f);
            }
            _beams.Line(sky, at, storm, 0.9f, 0.32f, 0.7f);
            _beams.Line(sky, at, Color.Lerp(storm, Color.white, 0.6f), 0.4f, 0.24f, 0.9f);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(at + Vector3.up, storm, Calm ? 5f : 10f, 14f, 0.28f);
                Game.Fx.Sparks(at, Vector3.up * 6f, Calm ? 14 : 36);
                Game.Fx.CrystalBurst(at, storm, Calm ? 12 : 30, 1.3f);
            }
            LookPower.Burst(target.transform.position, at, ResonanceState.Stormlit, 1.2f);
            StrainSounds.Play(StrainSounds.Clip.TwinRoc, at, 1f, 1f, 140f);
            if (Game.Cam != null) Game.Cam.Shake(Calm ? 0.15f : 0.3f);
            target.Health.TakeDamage(DamageInfo.Make(Hit(StrainMoreRules.TwinDamage), at, Vector3.down, p.gameObject, DamageType.Power));
            if (!target.IsDead)
            {
                ResonanceSystem.Prime(target, ResonanceState.Stormlit);
                // Bosses and great beasts only take the damage.
                if (!ResonanceSystem.IsBossLike(target)) target.Knockdown(Vector3.up * 2.5f, at, 1.2f);
            }
            _war.StrainFired(StrainRules.TwinRoc);
        }
    }
}
