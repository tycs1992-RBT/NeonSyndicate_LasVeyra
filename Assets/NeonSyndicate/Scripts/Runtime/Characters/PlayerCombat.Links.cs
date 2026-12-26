using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The second half of a link between two hand moves, as his body does it: the giant hand takes an enemy out of the air, a pound
    /// starts from the ground by itself, and a dash punch flies after the one his palm has pushed. No stop between the two moves:
    /// the first one is cut where its hit is out, and he turns to his target by himself. Which link is open is known by ArmWeapons.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        private bool _linkGiant, _linkPound, _linkDash, _linkClick;
        private float _useAsked = -9f, _hitAsked = -9f, _linkDashAt = -9f, _linkPoundAt = -9f, _linkRise;
        private CharacterBase _linkPrey;
        private Transform _linkGrip;

        /// <summary>The giant hand that runs now took its enemy out of the air.</summary>
        internal bool LinkGiant { get { return _giantOn && _linkGiant; } }

        /// <summary>The pound that runs now sets the seeds of his clap off.</summary>
        internal bool LinkPound { get { return _linkPound && State == Phase.Attacking && _move != null; } }

        /// <summary>The dash punch that runs now is the one after a palm blast, and whom it goes for.</summary>
        internal bool LinkDash { get { return _linkDash && State == Phase.Attacking && _move != null; } }
        internal CharacterBase LinkPrey { get { return _linkPrey; } }

        /// <summary>He is on his way to the one his palm pushed; the blow waits until he is there.</summary>
        internal bool LinkFlying { get { return LinkDash && _t < _move.Windup && _linkPrey != null && Time.time - _linkDashAt < LinkRules.FlyMost; } }

        private void ResetLinks()
        {
            _linkGiant = _linkPound = _linkDash = _linkClick = false;
            _linkPrey = null;
            _useAsked = _hitAsked = _linkDashAt = _linkPoundAt = -9f;
        }

        private static ArmWeapons Links { get { return ArmWeapons.Instance; } }

        // ------------------------------------------------------------------ uppercut into giant hand

        /// <summary>
        /// The enemy that hangs in the air after his uppercut, open to the giant hand. Null when there is none. While there is one the
        /// use button is his (PlayerController grabs nobody else with it), and no words stand over him: the sign speaks.
        /// </summary>
        internal CharacterBase LinkInAir
        {
            get { return Links == null || Finishing || !GauntletsOn || P.IsDead || P.IsRagdolled || P.InVehicle ? null : Links.LinkFoe(P, LinkRules.Giant); }
        }

        /// <summary>The use button while somebody hangs in the air. A press a moment too early counts as well.</summary>
        private bool StartsLinkGiant()
        {
            if (Act.Hands || Act.PadFinish) _useAsked = Time.time;
            if (Time.time - _useAsked > LinkRules.Early) return false;
            CharacterBase t = LinkInAir;
            if (t == null) return false;
            _useAsked = -9f;
            _linkGiant = true;
            if (!BeginGiant(t))
            {
                _linkGiant = false;
                return false;
            }
            Links.TookLink(P, LinkRules.Giant, _giantForm, t);
            return true;
        }

        /// <summary>How tall a body is. People carry no height of their own (0), so the hand closed round their feet.</summary>
        private static float TallOf(CharacterBase c) { return c.BodyHeight > 0.2f ? c.BodyHeight : MeleeComboRules.PersonHeight * (c.Rig != null ? Mathf.Clamp(c.Rig.Scale, 0.5f, 1.6f) : 1f); }

        /// <summary>How fast the giant hand works now: a linked one is quicker.</summary>
        private float GiantRate { get { return _linkGiant ? LinkRules.GiantRate : 1f; } }

        /// <summary>What the giant hand reaches for: the body where it hangs. (A thrown body leaves its own transform behind.)</summary>
        private Transform GiantAim(CharacterBase t)
        {
            if (!t.IsRagdolled) return t.transform;
            if (_linkGrip == null) _linkGrip = new GameObject("Link grip").transform;
            FollowGrip(t);
            return _linkGrip;
        }

        private void FollowGrip(CharacterBase t)
        {
            if (_linkGrip != null && t != null && t.IsRagdolled) _linkGrip.position = t.Ragdoll.HipsPosition - Vector3.up * (TallOf(t) * 0.5f);
        }

        /// <summary>The fingers are around somebody in the air: he stays where he hangs and is not set down first. Returns where his feet are.</summary>
        private Vector3 TakeFromAir(NpcController n)
        {
            Vector3 hips = n.Ragdoll.HipsPosition;
            n.GetUp();
            float leg = n.Rig != null ? n.Rig.HipsHeight : TallOf(n) * 0.53f;
            Vector3 feet = new Vector3(hips.x, Mathf.Max(n.transform.position.y, hips.y - leg), hips.z);
            if (n.Rig == null || n.Rig.Hips == null || n.Anim == null) return feet;
            // Getting up is meant for the ground: here his place goes up to him, and the limp pose he hangs in stays as it is.
            Quaternion turn = n.Rig.Hips.rotation;
            n.transform.position = feet;
            n.Rig.Hips.SetPositionAndRotation(hips, turn);
            n.Anim.SyncAfterRagdoll();
            return feet;
        }

        // ------------------------------------------------------------------ clap into ground pound

        /// <summary>A heavy press while the seeds of his clap lie in the ground: he hops up by himself and comes down on them.</summary>
        private bool StartsLinkPound(MoveKind kind, MeleeClass c)
        {
            _linkPound = false;
            if (kind != MoveKind.Heavy || Links == null || !GauntletMoves.Is(c) || P.InVehicle || !Links.LinkReady(P, LinkRules.Pound)) return false;
            // An uppercut that landed after the clap asks for its slam.
            if (SlamReady && ArmWeapons.OpenLink != LinkRules.Pound) return false;
            Stamina = Mathf.Max(Stamina, GauntletMoves.InAir(c, true).Stamina);
            _linkPound = true;
            _linkPoundAt = Time.time;
            _linkRise = P.IsGroundedPublic ? LinkRules.PoundRise : 0f;
            if (_linkRise > 0f) P.HopUp(LinkRules.PoundHop);
            _poiseUntil = Mathf.Max(_poiseUntil, Time.time + 0.6f);
            Links.PoundStarts(P);
            return true;
        }

        // ------------------------------------------------------------------ palm blast into dash punch

        /// <summary>A close move starts. A dash or roll hit with the link open goes for the pushed one, far and hard.</summary>
        private void NoteLink(MeleeMove move)
        {
            _linkDash = false;
            _linkPrey = null;
            // Only the pound that begins in the very moment the seeds were taken is a linked one; the next is an ordinary pound again.
            if (!move.Area || _burst || Time.time > _linkPoundAt) _linkPound = false;
            if (!_gaunt || _burst || Links == null || (move.Kind != MoveKind.Running && move.Kind != MoveKind.Roll)) return;
            CharacterBase prey = Links.LinkFoe(P, LinkRules.Dash);
            if (prey == null) return;
            _linkDash = true;
            _linkPrey = prey;
            _linkDashAt = Time.time;
            _moveBaseDamage *= LinkRules.DashPower;
            // Nothing shakes him on the way.
            _poiseUntil = Mathf.Max(_poiseUntil, Time.time + 0.6f);
            Links.LinkStarts(LinkRules.Dash);
        }

        /// <summary>The way that is left to the pushed one, measured to where the fist lands.</summary>
        internal float LinkGap
        {
            get { return _linkPrey == null ? 0f : MathUtil.Flat(_linkPrey.ChestPosition - P.transform.position).magnitude - _linkPrey.BodyRadius - LinkRules.FlyNear; }
        }

        /// <summary>Seconds of the flight that begins now (for the light behind him).</summary>
        private float LinkFlight { get { return _linkDash ? LinkRules.FlyTime(LinkGap) : 0f; } }

        /// <summary>The time step of a linked move: the flying fist and the falling pound wait at the end of their wind-up until they are there.</summary>
        private float LinkStep(MeleeMove m, float dt)
        {
            bool waits = false;
            if (_linkDash && _t < m.Windup && Time.time - _linkDashAt < LinkRules.FlyMost && _linkPrey != null && !_linkPrey.IsDead)
            {
                Vector3 to = MathUtil.Flat(_linkPrey.ChestPosition - P.transform.position);
                if (to.sqrMagnitude > 0.04f) Facing = MathUtil.YawOf(to);
                waits = LinkGap > 0.05f;
            }
            else if (_linkPound && m.Area && _t < m.Windup && !P.IsGroundedPublic && Time.time - _airFrom < 1.1f)
            {
                waits = true;
                if (Time.time - _airFrom >= _linkRise) P.FallAt(SlamFall);
            }
            // Never past the end of the wind-up, however long this frame was.
            return waits ? Mathf.Clamp(m.Windup * 0.95f - _t, 0f, dt) : dt;
        }

        /// <summary>
        /// A dodge under an open link does not run to its end: as soon as he asks for the blow he flies out of it. The same while he
        /// sprints and the palm that opened the link is not quite down yet.
        /// </summary>
        private void LinkCutsDodge(WeaponDef d, bool melee)
        {
            if (melee && GauntletsOn) BreathForLink(StyleOf(d.Id));
            if (_linkClick)
            {
                // The click that started the flight is used up, also when it is let go later.
                _lmbConverted = true;
                _linkClick = GInput.GameMouse(0);
            }
            bool dodges = State == Phase.Dodging, runs = State == Phase.Free && HandsTaken && P.Sprinting;
            if ((!dodges && !runs) || !melee || !GauntletsOn || Links == null) return;
            // The press itself counts here, also with the aim button still down from the palm blast.
            if (GInput.GameMouseDown(0) || Act.PadLight || Act.PalmDown) _hitAsked = Time.time;
            if (dodges && _dodgeT < LinkRules.DodgeLeast) return;
            bool asked = Time.time - _hitAsked < LinkRules.Early || (_hasQueue && _queued == MoveKind.Light) || (_askKind == MoveKind.Light && FightFeelRules.Remembered(Time.time, _askAt));
            if (!asked || Links.LinkFoe(P, LinkRules.Dash) == null || (runs && !Links.PalmYields(P))) return;
            _hasQueue = false;
            _askAt = _hitAsked = -9f;
            _rollEndedAt = Time.time;
            State = Phase.Free;
            P.Anim.DodgeT = -1f;
            _linkClick = GInput.GameMouse(0);
            BeginAttack(MoveKind.Light, d, true);
        }

        /// <summary>An open link never fails for want of breath: he always has what its second move costs, however tired the first one left him.</summary>
        private void BreathForLink(MeleeClass c)
        {
            int open = ArmWeapons.OpenLink;
            if ((open != LinkRules.Pound && open != LinkRules.Dash) || !GauntletMoves.Is(c)) return;
            float costs = open == LinkRules.Pound ? GauntletMoves.InAir(c, true).Stamina : Mathf.Max(MeleeMoves.RollAttack(c).Stamina, MeleeMoves.Running(c).Stamina);
            Stamina = Mathf.Max(Stamina, costs + 1f);
        }

        /// <summary>The linked dash punch met the one it flew after.</summary>
        private void LinkDashLanded(int from)
        {
            if (!_linkDash || _linkPrey == null || Links == null) return;
            for (int i = from; i < _hits.Count; i++)
            {
                if (_hits[i] != _linkPrey) continue;
                Links.TookLink(P, LinkRules.Dash, _moveForm, _linkPrey);
                _linkPrey = null;
                return;
            }
        }

        /// <summary>The same for a body that lay or flew (ArmWeapons has hit it).</summary>
        internal void LinkMet(CharacterBase c)
        {
            if (!_linkDash || Links == null) return;
            _linkPrey = null;
            if (!_hits.Contains(c)) _hits.Add(c);
            Links.TookLink(P, LinkRules.Dash, _moveForm, c);
        }

        // ------------------------------------------------------------------ for captures

        /// <summary>Presses the second move of a link as if its button went down (captures and checks). False when he cannot now.</summary>
        internal bool DebugLinkPress(int link)
        {
            if (!GauntletsOn || P.InVehicle || Finishing) return false;
            WeaponDef d = P.Weapons.Current;
            Stamina = MaxStamina;
            if (link == LinkRules.Giant)
            {
                _useAsked = Time.time;
                return true;
            }
            MoveKind kind = link == LinkRules.Pound ? MoveKind.Heavy : MoveKind.Light;
            if (State == Phase.Attacking)
            {
                _queued = kind;
                _hasQueue = true;
                _queuedAt = Time.time;
                return true;
            }
            if (State != Phase.Free) return false;
            if (link == LinkRules.Dash)
            {
                if (HandsTaken && Links != null && !Links.PalmYields(P)) return false;
                _rollEndedAt = Time.time;
            }
            BeginAttack(kind, d, true);
            return State == Phase.Attacking;
        }
    }
}
