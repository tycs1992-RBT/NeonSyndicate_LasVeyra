using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where a hunter of the sky is in its fight.</summary>
    internal enum SkyPhase { Perch, Come, Circle, Sign, Strike, Open, Tumble, Go }

    /// <summary>
    /// One flyer that fights a flying pair. It comes, keeps its place before him so that he sees it, shows the sign of its next attack,
    /// strikes, hangs open for a moment and begins again. A hard blow makes it tumble. The attacks stand in SkyHunter.Moves, the numbers
    /// in SkyFightRules. A guardian of an aerie is the same with its own attacks and a second half.
    /// </summary>
    internal sealed partial class SkyHunter
    {
        public readonly Creature Body;
        /// <summary>0 wyvern, 1 griffin, 2 Oriss, 3 Karth, 4 Nyvael.</summary>
        public readonly int Kind;
        public readonly WarFamily Family;
        public readonly float Born;
        /// <summary>Called by the land: it flies away and is gone. A creature that lived there goes home.</summary>
        public bool Guest;
        public Vector3 Home;
        public SkyPhase Phase { get; private set; }
        public SkyMove Move { get; private set; }
        /// <summary>Hits it landed on him and hits it took, for tests.</summary>
        public int Landed, Falls;
        public float QuietFor { get { return Time.time - _quietAt; } }
        /// <summary>Seconds in this phase.</summary>
        public float Since { get { return _t; } }

        private readonly float _seed;
        private float _t, _wait, _quietAt, _tumbleFor, _steadyAt, _metAt, _goSide;
        private Vector3 _from, _to, _mark;
        private bool _hit, _blown;
        private int _step;

        public SkyHunter(Creature body, int kind, WarFamily family)
        {
            Body = body;
            Kind = kind;
            Family = family;
            Born = _quietAt = Time.time;
            _seed = (body.GetInstanceID() & 1023) * 0.37f;
            Home = body.transform.position;
            Phase = kind >= 2 ? SkyPhase.Perch : SkyPhase.Come;
        }

        public bool Guardian { get { return Kind >= 2; } }

        /// <summary>A guardian in the second half of its health.</summary>
        public bool Late { get { return Guardian && Body.Health != null && Body.Health.Health < Body.Health.MaxHealth * 0.5f; } }

        /// <summary>It hangs open: blows are worth more.</summary>
        public float Weak { get { return Phase == SkyPhase.Open ? 1.35f : Phase == SkyPhase.Tumble ? 1.5f : 1f; } }

        /// <summary>The middle of the pair: between him and the back that carries him.</summary>
        public static Vector3 Middle(PlayerController p) { return p.Mounted ? (p.ChestPosition + p.transform.position + Vector3.up) * 0.5f : p.ChestPosition; }

        private static float Girth(PlayerController p) { return p.Mounted ? PetRideRules.Radius(p.MountStage) + 0.5f : p.Morphed ? 1.1f : 0.6f; }

        private Vector3 Chest { get { return Body.ChestPosition; } }

        private void Go(SkyPhase next)
        {
            Phase = next;
            _t = 0f;
        }

        /// <summary>Wakes a guardian, or calls it to come.</summary>
        public void Wake()
        {
            if (Phase != SkyPhase.Perch) return;
            Body.SkyAct(CreatureAction.Roar, 1.4f, 0.25f, 0.6f);
            Go(SkyPhase.Come);
            _wait = 2.2f;
        }

        public void Leave()
        {
            if (Phase == SkyPhase.Go) return;
            Go(SkyPhase.Go);
            _goSide = 0f;
            Body.SkyGlow(0f);
            Body.SkyFade(1f);
        }

        /// <summary>A guardian goes back to its nest and heals (he fell, or fled too far).</summary>
        public void Settle()
        {
            Body.Health.Health = Body.Health.MaxHealth;
            Go(SkyPhase.Perch);
        }

        /// <summary>A blow that would throw it down: it tumbles out of its attack and catches itself lower.</summary>
        public void Tumble(float seconds)
        {
            if (Phase == SkyPhase.Perch) Wake();
            if (Phase == SkyPhase.Tumble || Phase == SkyPhase.Go || Time.time < _steadyAt) return;
            Falls++;
            _quietAt = Time.time;
            _tumbleFor = Mathf.Clamp(seconds, 0.8f, SkyFightRules.TumbleSeconds) * (Guardian ? 0.8f : 1f);
            _steadyAt = Time.time + _tumbleFor + (Guardian ? SkyFightRules.SteadyGuard : SkyFightRules.SteadyWild);
            _metAt = Time.time + _tumbleFor + SkyFightRules.MetRest;
            Body.SkyAct(CreatureAction.None, 0.1f, 0f, 1f);
            Body.SkyGlow(0f);
            Body.SkyFade(1f);
            Go(SkyPhase.Tumble);
        }

        /// <summary>Its jaws met his: a bite as it comes throws it out of its attack.</summary>
        public bool Met()
        {
            _quietAt = Time.time;
            if (Time.time < _metAt || (Phase != SkyPhase.Strike && !(Phase == SkyPhase.Sign && _t > SkyFightRules.Sign(Move, Late) * 0.55f))) return false;
            _steadyAt = 0f;
            Tumble(SkyFightRules.TumbleSeconds);
            return true;
        }

        public void Hurt() { _quietAt = Time.time; }

        // ------------------------------------------------------------------ one frame

        public void Step(float dt)
        {
            PlayerController p = Game.Player;
            _t += dt;
            if (p == null || Body == null || Body.IsDead) return;
            float cruise = p.Mounted && PetRideRules.Flies(p.MountKind) ? PetRideRules.Fly(p.MountKind, p.MountStage, false) : 20f;
            switch (Phase)
            {
                case SkyPhase.Perch: Perched(dt); break;
                case SkyPhase.Come:
                case SkyPhase.Circle: Circles(p, cruise, dt); break;
                case SkyPhase.Sign: Signs(p, cruise, dt); break;
                case SkyPhase.Strike: Strikes(p, cruise, dt); break;
                case SkyPhase.Open: Hangs(p, dt); break;
                case SkyPhase.Tumble: Tumbles(p, dt); break;
                default: Leaves(p, cruise, dt); break;
            }
        }

        /// <summary>A guardian circles its nest until somebody comes.</summary>
        private void Perched(float dt)
        {
            float a = Time.time * 0.32f + _seed;
            Vector3 at = Home + new Vector3(Mathf.Cos(a) * 25f, 9f + Mathf.Sin(a * 1.7f) * 2f, Mathf.Sin(a) * 25f);
            Steer(at, Vector3.zero, 11f, dt, null);
        }

        /// <summary>
        /// Its place in the fight: before him where he flies (before the camera while he hovers or stands), swaying from side to side.
        /// </summary>
        private Vector3 Station(PlayerController p, float far)
        {
            Vector3 v = p.Velocity, flat = MathUtil.Flat(v);
            Vector3 ahead = flat.magnitude > 6f ? flat.normalized : Game.Cam != null ? Game.Cam.FlatForward : MathUtil.DirFromYaw(p.MountYaw);
            float sway = Mathf.Sin(Time.time * 0.6f + _seed) * (6f + Body.Size);
            float high = p.MountAir || p.Morphed ? 1.6f : 4.5f;
            return Middle(p) + ahead * far + MathUtil.RightOf(ahead) * sway + Vector3.up * (high + 1.6f * Mathf.Sin(Time.time * 0.85f + _seed * 2f));
        }

        private void Circles(PlayerController p, float cruise, float dt)
        {
            Vector3 at = Station(p, (Guardian ? 21f : 16f) + Body.Size);
            float far = (Chest - Middle(p)).magnitude;
            // On the way to him it may be as fast as it likes, at his side it keeps his pace and a race outruns it.
            float most = far > 34f ? Mathf.Max(30f, cruise * 1.5f) : SkyFightRules.Pace(cruise, false) * 1.2f;
            Steer(at, p.Velocity, most, dt, p);
            _wait -= dt;
            if (Phase == SkyPhase.Come)
            {
                if (far < 34f && _wait <= 0f)
                {
                    Go(SkyPhase.Circle);
                    _wait = 0.7f;
                }
                return;
            }
            if (_wait > 0f || far > 42f || !SkyHunters.MayStrike(this, p)) return;
            Vector3 flat = MathUtil.Flat(Chest - Middle(p));
            Begin(SkyFightRules.Pick(Kind, far, Vector3.Angle(MathUtil.DirFromYaw(Body.SkyYaw), -flat), Late, Random.value, Move), p, cruise);
        }

        /// <summary>It flies towards a place that moves with this speed. Turned to him while it is slow, else along its way.</summary>
        private void Steer(Vector3 at, Vector3 pace, float most, float dt, PlayerController face)
        {
            Vector3 off = at - Chest, want = Vector3.ClampMagnitude(pace + off * 1.5f, most);
            Vector3 flat = MathUtil.Flat(Body.Velocity);
            float yaw = Body.SkyYaw;
            if (face != null && (flat.magnitude < 9f || off.magnitude < 5f)) yaw = MathUtil.YawOf(MathUtil.Flat(Middle(face) - Chest));
            else if (flat.sqrMagnitude > 4f) yaw = MathUtil.YawOf(flat);
            Body.SkyMove(want, yaw, 42f, 190f, Low, dt);
        }

        private float Low { get { return Body.Size * 0.6f + 1.2f; } }

        /// <summary>It hangs open: he comes up to it. Before one on foot it sinks down to his fists.</summary>
        private void Hangs(PlayerController p, float dt)
        {
            Vector3 mid = Middle(p), ahead = MathUtil.Flat(Chest - mid);
            ahead = ahead.sqrMagnitude < 1f ? MathUtil.DirFromYaw(p.MountYaw) : ahead.normalized;
            bool air = p.MountAir || (p.Morphed && p.TravelState == TravelMode.Flight);
            Vector3 at = mid + ahead * (Body.Radius + Girth(p) + (air ? 3.5f : 2f)) + Vector3.up * (air ? -0.4f : -0.2f);
            Vector3 want = Vector3.ClampMagnitude((air ? p.Velocity * 0.72f : Vector3.zero) + (at - Chest) * 0.7f, 17f);
            Body.SkyMove(want, MathUtil.YawOf(-ahead), 24f, 120f, air ? Low : Body.Size * 0.15f, dt);
            Body.SkyGlow(0f);
            if (_t < _wait) return;
            Go(SkyPhase.Circle);
            _wait = SkyFightRules.Rest((int)Settings.Difficulty, Guardian);
        }

        private void Tumbles(PlayerController p, float dt)
        {
            float k = _t / Mathf.Max(0.1f, _tumbleFor);
            Vector3 want = p.Velocity * 0.6f + Vector3.down * (k < 0.7f ? SkyFightRules.TumbleDeep / _tumbleFor : 0f);
            Body.SkyMove(want, Body.SkyYaw + 300f * (1f - k), 60f, 420f * (1f - k * 0.7f), Low, dt);
            if (_t < _tumbleFor) return;
            Go(SkyPhase.Circle);
            _wait = SkyFightRules.Rest((int)Settings.Difficulty, Guardian) * 0.7f;
        }

        /// <summary>It gives up: it breaks away to its side and up, faster than he flies, and one the land called dissolves in the sky.</summary>
        private void Leaves(PlayerController p, float cruise, float dt)
        {
            Vector3 off = MathUtil.Flat(Chest - Middle(p)), flat = MathUtil.Flat(p.Velocity);
            Vector3 ahead = flat.magnitude > 4f ? flat.normalized : off.sqrMagnitude > 1f ? off.normalized : MathUtil.DirFromYaw(Body.SkyYaw);
            if (_goSide == 0f) _goSide = SkyFightRules.GoSide(ahead, off);
            Vector3 way = (MathUtil.RightOf(ahead) * _goSide - ahead * 0.35f).normalized;
            Body.SkyMove(way * Mathf.Max(27f, cruise * 1.25f) + Vector3.up * 9f, MathUtil.YawOf(way), 48f, 210f, Low, dt);
            if (Guest) Body.SkyFade(Mathf.Clamp01((SkyFightRules.GoSeconds - _t) / 1.1f));
        }

        /// <summary>One line for tests.</summary>
        public string State
        {
            get
            {
                PlayerController p = Game.Player;
                return Body.DisplayName + " " + Phase + " " + Move + " t " + _t.ToString("0.0") + " far " + (p != null ? (Chest - Middle(p)).magnitude : 0f).ToString("0") + " health " +
                       Mathf.RoundToInt(Body.Health.Health) + "/" + Mathf.RoundToInt(Body.Health.MaxHealth) + " landed " + Landed + " falls " + Falls;
            }
        }
    }
}
