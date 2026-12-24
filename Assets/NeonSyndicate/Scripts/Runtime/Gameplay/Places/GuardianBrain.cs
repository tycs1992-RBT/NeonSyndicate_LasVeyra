using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The keeper of a hidden place: a captain of the crystal crews, a third taller than a man, in a dress no one else
    /// wears. He stands in a crystal seal and cannot be hurt until Unward is called. Then the seal bursts, his name is
    /// called and the duel begins: a captain's own attacks, and one great attack when he has lost a third of his health
    /// and one when he has lost two thirds (GuardianBrain.Great.cs). When his health is gone he does not die like a man:
    /// his crystal goes out, he kneels, breaks, and a light goes to where the Artifact waits (GuardianBrain.Fall.cs).
    /// Then Fell is raised. Reset puts him back into his seal with full health. The numbers are in GuardianRules.
    /// </summary>
    public sealed partial class GuardianBrain : MonoBehaviour, ICrystalSign
    {
        private enum Stage { Sealed, Entrance, Fight, Great, Fall, Gone }

        /// <summary>He fell.</summary>
        public event Action Fell;

        /// <summary>
        /// Set by the builder to a method of NpcController that turns a crystal fighter to another family (his moves, his
        /// marks, the crystal on his body). The Well Warden calls it. Without it he changes what this file can reach.
        /// Code wiring, not state of a play: ResetStatics leaves it.
        /// </summary>
        public static Action<NpcController, WarFamily> CrewTurn = delegate(NpcController n, WarFamily f) { n.CrewTurn(f); };

        private static readonly List<GuardianBrain> All = new List<GuardianBrain>();
        private static GuardianBrain _debug;

        /// <summary>The guardian who winds up a great attack right now, for the ring over his head (UI/Hud.Answers.cs). Null when none does.</summary>
        public static ICrystalSign Sign
        {
            get
            {
                for (int i = 0; i < All.Count; i++)
                    if (All[i] != null && All[i]._stage == Stage.Great && All[i]._signing) return All[i];
                return null;
            }
        }

        /// <summary>Forgets every guardian (they went with the scene). Call from Game.ResetStatics.</summary>
        public static void ResetStatics()
        {
            All.Clear();
            _debug = null;
            _setFamily = null;
            GuardianLook.ResetStatics();
        }

        /// <summary>The captain's body.</summary>
        public NpcController Npc { get; private set; }
        /// <summary>The number of his place (PlaceId).</summary>
        public int Place { get; private set; }
        /// <summary>The crystal family he wears now.</summary>
        public WarFamily Family { get; private set; }
        /// <summary>True while he stands in his seal and cannot be hurt.</summary>
        public bool Warded { get { return _stage == Stage.Sealed; } }
        /// <summary>True from the moment his health is gone.</summary>
        public bool Fallen { get { return _stage == Stage.Fall || _stage == Stage.Gone; } }
        /// <summary>True while the duel runs.</summary>
        public bool Fighting { get { return _stage == Stage.Entrance || _stage == Stage.Fight || _stage == Stage.Great; } }

        private GuardianLook _look;
        private Stage _stage = Stage.Sealed;
        private Vector3 _spawn, _hall, _shrine;
        private float _yaw, _hallRadius, _t, _away, _sealHit;
        private int _fired, _worn, _seed, _errors;
        private bool _named, _hasHall, _hasShrine, _bound;
        private WarFamily _first, _heroFamily;

        // ------------------------------------------------------------------ made and unmade

        /// <summary>Puts the guardian of a place on its spot, warded until Unward is called. Null when the body cannot be made.</summary>
        public static NpcController Spawn(PlaceSite s, Vector3 at, float yaw)
        {
            if (s == null) return null;
            int place = GuardianRules.Place((int)s.Id);
            int seed = Game.Seed * 31 + place * 7919;
            WarFamily f = place == (int)PlaceId.Well ? GuardianRules.WellFirst(seed) : GuardianRules.Family(place);
            NpcController n = null;
            try
            {
                Appearance look = GuardianRules.Iron(Gangs.Look(Gangs.Get(GuardianRules.Crew(f)), new System.Random(seed)));
                look.Height = GuardianRules.RigTall;
                look.Bulk = Mathf.Max(look.Bulk, 1.3f);
                n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
                if (n == null) return null;
                n.transform.localScale = Vector3.one * GuardianRules.BodyScale;
                n.Persistent = true;
                n.MissionTag = "Guardian:" + GuardianRules.File(place);
                n.FightAs(GuardianRules.Kind(place), f, 2);
                n.DisplayName = GuardianRules.Name(place);
                n.DropsLoot = false;
                n.CashDrop = 0;
                GuardianBrain b = n.gameObject.AddComponent<GuardianBrain>();
                b.Begin(n, place, f, at, yaw, seed);
            }
            catch (Exception e)
            {
                Log.Exception("Guardian spawn", e);
            }
            return n;
        }

        private void Begin(NpcController n, int place, WarFamily f, Vector3 at, float yaw, int seed)
        {
            Npc = n;
            Place = place;
            Family = _first = _heroFamily = f;
            _spawn = _hall = at;
            _hallRadius = 15f;
            _yaw = yaw;
            _seed = seed;
            if (n.Health != null)
            {
                // Health by the seconds a duel should last (GuardianRules), not by the captain's own factor.
                n.Health.MaxHealth = n.Health.Health = GuardianRules.Health;
                n.Health.OnLethal = Lethal;
                n.Health.Damaged += OnDamaged;
            }
            BattleHooks.Answered += OnAnswered;
            _bound = true;
            _look = GuardianLook.Dress(n, place, f, at, yaw);
            All.Add(this);
            Seal(false);
        }

        /// <summary>Tells him his hall (he is put back when the player leaves it) and where the Artifact waits (his light goes there).</summary>
        public void SetHall(Vector3 centre, float radius, Vector3 shrine)
        {
            _hall = centre;
            _hallRadius = Mathf.Max(6f, radius);
            _hasHall = true;
            _shrine = shrine;
            _hasShrine = true;
        }

        private void OnDestroy()
        {
            Unbind();
            All.Remove(this);
            if (_debug == this) _debug = null;
            EndGreat();
            if (_look != null) _look.Remove();
            _look = null;
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            BattleHooks.Answered -= OnAnswered;
            if (Npc != null && Npc.Health != null)
            {
                Npc.Health.Damaged -= OnDamaged;
                if (Npc.Health.OnLethal == Lethal) Npc.Health.OnLethal = null;
            }
        }

        // ------------------------------------------------------------------ the seal

        private void Seal(bool loud)
        {
            _stage = Stage.Sealed;
            _t = 0f;
            _fired = 0;
            _worn = 0;
            _named = false;
            _away = 0f;
            if (Npc == null) return;
            Npc.Hostile = false;
            Npc.HostileUntil = 0f;
            Npc.Target = null;
            Npc.SetState(NpcState.Scripted);
            Npc.transform.position = _spawn + Vector3.up * 0.05f;
            Npc.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (Npc.Anim != null) { Npc.Anim.CrouchWeight = 0f; Npc.Anim.Telegraph = 0f; Npc.Anim.CrystalCast04G = 0f; }
            if (Npc.Health != null)
            {
                Npc.Health.Invulnerable = true;
                Npc.Health.DamageScale = 1f;
                Npc.Health.Health = Npc.Health.MaxHealth;
            }
            if (_look != null)
            {
                _look.GoOut(0);
                _look.SetSeal(true);
            }
            if (loud) BattleSounds.Play(BattleSounds.Clip.WardUp, Family, _spawn + Vector3.up * 1.5f, 0.8f, 1f);
        }

        /// <summary>The wheel was solved: his seal breaks loudly and the fight begins.</summary>
        public void Unward()
        {
            if (_stage != Stage.Sealed || Npc == null) return;
            _stage = Stage.Entrance;
            _t = 0f;
            Vector3 feet = Npc.transform.position, mid = feet + Vector3.up * 1.6f;
            if (_look != null) _look.Break();
            BattleFx.Shards(Family, mid, Vector3.up, 9f, 1f, 0.45f, 1.1f, 40);
            BattleFx.Ring(Family, feet + Vector3.up * 0.1f, Vector3.up, 1.2f, 7f, 0.35f, 0.6f, true);
            BattleFx.Glint(mid, Family, 7f, 18f, 0.35f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, Family, mid, 1f, 1f);
            PlaceSounds.Guardian(PlaceSounds.Casket, Family, mid);
            CombatDirector.HitStop(0.08f);
            if (Game.Cam != null) Game.Cam.Shake(0.6f);
        }

        /// <summary>
        /// Puts him back to the start: into his seal, on his spot, with full health, the Well Warden in his first family,
        /// nothing of the fight left behind. Unward begins the duel again. Does nothing once he has fallen.
        /// </summary>
        public void Reset()
        {
            if (Fallen || Npc == null) return;
            EndGreat();
            if (Place == (int)PlaceId.Well && Family != _first) TurnTo(_first, false);
            if (Npc.Ward != null) Npc.Ward.Raise(CrewRules.WardPool(2));
            Seal(_stage != Stage.Sealed);
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (_stage == Stage.Gone || Npc == null) return;
            try
            {
                Tick(Time.deltaTime);
            }
            catch (Exception e)
            {
                // One broken frame must not leave a guardian who can be neither fought nor passed.
                Log.Exception("Guardian", e);
                if (++_errors > 3 && _stage != Stage.Fall)
                {
                    EndGreat();
                    Finish();
                }
            }
        }

        private void Tick(float dt)
        {
            _t += dt;
            PlayerController p = Game.Player;
            switch (_stage)
            {
                case Stage.Sealed:
                    if (Npc.State != NpcState.Scripted) Npc.SetState(NpcState.Scripted);
                    Npc.Hostile = false;
                    Npc.Target = null;
                    if (Npc.Health != null) Npc.Health.Invulnerable = true;
                    if (MathUtil.FlatDistance(Npc.transform.position, _spawn) > 0.4f) Npc.transform.position = _spawn + Vector3.up * 0.05f;
                    break;
                case Stage.Entrance:
                    TickEntrance(p);
                    break;
                case Stage.Fight:
                    if (Npc.Health != null) Npc.Health.DamageScale = GuardianRules.Taken(Settings.Difficulty);
                    if (Left(p, dt)) { Reset(); return; }
                    float share = Npc.Health != null ? Npc.Health.Health / Mathf.Max(1f, Npc.Health.MaxHealth) : 1f;
                    if (GuardianRules.Fires(share, _fired) && !Npc.IsStaggered && !Npc.IsRagdolled && p != null && !p.IsDead) BeginGreat(p);
                    else if ((Npc.State == NpcState.Scripted || Npc.State == NpcState.Idle || Npc.State == NpcState.Wander) && p != null && !p.IsDead) Npc.Attack(p);
                    break;
                case Stage.Great:
                    if (Left(p, dt)) { Reset(); return; }
                    TickGreat(p, dt);
                    break;
                case Stage.Fall:
                    TickFall(dt);
                    break;
            }
            if (_look != null) _look.Tick(dt, _stage == Stage.Great && _signing ? Mathf.Clamp01(_t / Mathf.Max(0.1f, _sign)) : 0f);
        }

        private void TickEntrance(PlayerController p)
        {
            if (Npc.State != NpcState.Scripted) Npc.SetState(NpcState.Scripted);
            if (p != null) FaceTo(p.transform.position, 6f);
            if (Npc.Anim != null) Npc.Anim.CrystalCast04G = Mathf.Clamp01((_t - 0.2f) / 0.5f);
            if (!_named && _t >= GuardianRules.SealBreaks)
            {
                _named = true;
                if (Npc.Health != null) Npc.Health.Invulnerable = false;
                Vector3 feet = Npc.transform.position;
                if (Game.Hud != null) Game.Hud.CombatText(GuardianRules.Name(Place), BattleFx.Hot(Family));
                BattleSounds.Play(BattleSounds.Clip.TellBig, Family, feet + Vector3.up * 1.6f, 1f, 1f);
                BattleFx.Ring(Family, feet + Vector3.up * 0.1f, Vector3.up, 2f, 12f, 0.3f, 0.9f, false);
                if (Npc.Rig != null && Npc.Rig.HandR != null) BattleFx.Flare(Npc.Rig.HandR, Family, 0.7f, GuardianRules.EntranceLasts - GuardianRules.SealBreaks);
            }
            if (_t < GuardianRules.EntranceLasts) return;
            if (Npc.Anim != null) Npc.Anim.CrystalCast04G = 0f;
            _stage = Stage.Fight;
            _t = 0f;
            if (p != null && !p.IsDead) Npc.Attack(p);
        }

        /// <summary>True when the player has been dead, or out of the hall, for long enough to put the guardian back.</summary>
        private bool Left(PlayerController p, float dt)
        {
            bool gone = p == null || p.IsDead || _hasHall && MathUtil.FlatDistance(p.transform.position, _hall) > _hallRadius + 5f;
            _away = gone ? _away + dt : 0f;
            return _away > GuardianRules.AwayResets;
        }

        private void FaceTo(Vector3 at, float speed)
        {
            Vector3 to = MathUtil.Flat(at - Npc.transform.position);
            if (to.sqrMagnitude < 0.04f) return;
            Npc.transform.rotation = Quaternion.Slerp(Npc.transform.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), Mathf.Clamp01(Time.deltaTime * speed));
        }

        private void OnDamaged(DamageInfo info)
        {
            if (info.FromPlayer && info.HasFamily) _heroFamily = info.Family;
            if (_stage != Stage.Sealed || Time.time - _sealHit < 0.25f) return;
            // The seal takes the blow, and shows it: this is why he cannot be hurt yet.
            _sealHit = Time.time;
            BattleFx.Shards(Family, info.Point, -info.Direction, 4f, 0.8f, 0.16f, 0.5f, 6);
            BattleSounds.Play(BattleSounds.Clip.WardHit, Family, info.Point, 0.8f, 1f);
        }

        // ------------------------------------------------------------------ the ring over his head

        bool ICrystalSign.CrystalSign(out BattleAnswer best, out float run, out float left)
        {
            best = _best;
            run = Mathf.Clamp01(_t / Mathf.Max(0.1f, _sign));
            left = Mathf.Max(0f, _sign - _t);
            return _stage == Stage.Great && _signing && best != BattleAnswer.None;
        }

        Vector3 ICrystalSign.SignHead { get { return Npc != null ? Npc.transform.position + Vector3.up * (GuardianRules.Top(Place) + 0.35f) : transform.position; } }

        Vector3 ICrystalSign.SignChest { get { return Npc != null ? Npc.ChestPosition : transform.position; } }
    }
}
