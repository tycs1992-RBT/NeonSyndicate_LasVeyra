using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// An Echo: an old pair of light that the anchors remember, played by the PC as one more fighter of the battle. The body is a
    /// friend of the city (role Companion) that wears a made body of light; its mind (EchoMind) walks it, strikes with the hand
    /// moves and leads its pet. It never dies: at zero health it tells Fell once and kneels until it is lifted.
    /// </summary>
    public sealed class EchoFighter : BattleFighter
    {
        private readonly HeartRun _run;
        private readonly int _which;
        private readonly WarFamily _family;
        private NpcController _n;
        private LookSuit _suit;
        private Light _light;
        private EchoMind _mind;
        private Func<DamageInfo, bool> _lethal;
        private Action<DamageInfo> _damaged;
        private bool _down, _told, _gone;
        private float _safeUntil = -1f, _upFor;

        /// <summary>When this Echo last spoke (the party shares one voice every forty seconds).</summary>
        internal float SpokeAt = -999f;

        /// <summary>Told once when its health would reach zero: the battle's book decides whether it goes down.</summary>
        public Action<EchoFighter> Fell;

        /// <summary>0 Ashka, 1 Virel, 2 Onn.</summary>
        public int Which { get { return _which; } }
        public bool Down { get { return _down; } }
        /// <summary>True while it holds a Link to its pet.</summary>
        internal bool Holds { get { return _mind != null && _mind.LinkOn; } }

        public override string Name { get { return EchoRules.Name(_which); } }
        public override WarFamily Family { get { return _family; } }
        public override CharacterBase Body { get { return _n; } }
        public override bool Slips { get { return _n == null || Time.time < _safeUntil || (_mind != null && _mind.Dodging); } }

        private EchoFighter(HeartRun run, int which)
        {
            _run = run;
            _which = which;
            _family = EchoRules.Family(which);
        }

        /// <summary>
        /// Calls an Echo to a place: 0 Ashka (Ember), 1 Virel (Storm), 2 Onn (Void). It does not join the party by itself.
        /// Null only when no body could be made.
        /// </summary>
        public static EchoFighter Call(HeartRun run, int which, Vector3 at, float yaw)
        {
            if (run == null) return null;
            EchoFighter f = new EchoFighter(run, Mathf.Clamp(which, 0, EchoRules.Count - 1));
            try { f.Make(at, yaw); }
            catch (Exception e)
            {
                Log.Exception("An Echo is called", e);
                f.Leave();
                return null;
            }
            return f._n != null ? f : null;
        }

        private void Make(Vector3 at, float yaw)
        {
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Companion, Appearance.Random(new System.Random(9100 + _which)), -1);
            if (n == null) return;
            _n = n;
            n.EchoBegin();
            n.DisplayName = Name;
            n.MissionTag = HeartRun.Tag;
            n.FightAs(_which == EchoRules.Ashka ? CrewKind.Striker : _which == EchoRules.Virel ? CrewKind.Caster : CrewKind.Warder, _family, 0);
            // The one number the first fighter is asked for: how much health he has at most.
            CharacterBase first = _run.Party.Count > 0 ? _run.Party[0].Body : null;
            float full = EchoRules.Health(first != null && first.Health != null ? first.Health.MaxHealth : 400f);
            n.Health.MaxHealth = n.Health.Health = full;
            n.Health.Armor = 0f;
            n.RunSpeed = _which == EchoRules.Virel ? 6.2f : 5.2f;
            _lethal = Lethal;
            _damaged = Damaged;
            n.Health.OnLethal = _lethal;
            n.Health.Damaged += _damaged;
            if (_run.Home != null) n.transform.SetParent(_run.Home, true);
            try
            {
                _suit = LookSuit.Wear(n, EchoRules.File(_which), EchoRules.Form(_which), EchoLooks.For(_which), _family, _which == EchoRules.Ashka ? 1.08f : _which == EchoRules.Onn ? 1.06f : 1f);
                EchoLooks.Paint(_suit, _which);
            }
            catch (Exception e) { Log.Exception("An Echo's body of light", e); }
            // One soft light at the heart, no shadow.
            Vector3 c = EchoRules.Light(_which);
            GameObject lg = new GameObject("Echo heart light");
            lg.transform.SetParent(n.transform, false);
            lg.transform.localPosition = new Vector3(0f, 1.25f, 0.1f);
            _light = lg.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(c.x, c.y, c.z);
            _light.range = 6f;
            _light.intensity = 1.5f;
            _light.shadows = LightShadows.None;
            _mind = new EchoMind(this, _run, _which, n);
            BattleFx.Impact(n.ChestPosition, Vector3.up, _family, 1.6f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, _family, n.ChestPosition, 0.7f, 1f);
        }

        /// <summary>One frame. The battle calls it every frame.</summary>
        public void Tick(float dt)
        {
            if (_gone || _n == null || dt <= 0f) return;
            CharacterHealth h = _n.Health;
            HeartfallBook book = _run.Book;
            h.DamageScale = book != null ? HeartfallRules.EchoHurt(book.Act) : 1f;
            // The book has the last word on who stands: the body follows it when nobody told it.
            if (book != null && Index >= 0 && Index < book.Who.Length)
            {
                bool up = book.IsUp(Index);
                if (!up && !_down) GoDown();
                if (up && _down)
                {
                    _upFor += dt;
                    if (_upFor > 0.5f) Rise(HeartfallRules.RiseHealth);
                }
                else _upFor = 0f;
            }
            // A flame that burns on never takes the last of it: only a blow puts it on one knee.
            if (h != null && h.Burning > 0f && h.Health < 12f) h.Burning = 0f;
            if (!_down && h != null) h.Health = EchoRules.Heal(h.Health, h.MaxHealth, Time.time - h.LastDamageTime, dt);
            _n.Anim.CrouchWeight = Mathf.MoveTowards(_n.Anim.CrouchWeight, _down ? 1f : 0f, dt * 4f);
            if (_light != null) _light.intensity = Mathf.MoveTowards(_light.intensity, _down ? 0.35f : 1.5f, dt * 3f);
            if (_mind != null) _mind.Tick(dt, _down);
        }

        private bool Lethal(DamageInfo info)
        {
            if (_gone || _down || _told) return true;
            _told = true;
            try
            {
                if (Fell != null) Fell(this);
                else if (_run.Book != null && _run.Book.Fell(Index)) GoDown();
            }
            catch (Exception e) { Log.Exception("An Echo falls", e); }
            return true;
        }

        private void Damaged(DamageInfo info)
        {
            if (_gone || _down || _mind == null || _n == null || _n.Health == null) return;
            _mind.Hit(info, _n.Health.LastApplied);
        }

        /// <summary>On one knee, its light dim; nothing hurts it and it does nothing until it is lifted.</summary>
        public override void GoDown()
        {
            if (_down || _n == null) return;
            _down = true;
            _upFor = 0f;
            if (_n.Health != null) _n.Health.Invulnerable = true;
            if (_mind != null) _mind.Stop();
            NpcController.EchoForget(_n);
            if (_suit != null) _suit.Tint(0.45f, 0.35f, 0.4f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, _family, _n.ChestPosition, 0.7f, 0.8f);
        }

        /// <summary>On its feet again with this share of health, safe for a moment.</summary>
        public override void Rise(float share)
        {
            if (_n == null) return;
            _down = false;
            _told = false;
            _upFor = 0f;
            if (_n.Health != null)
            {
                _n.Health.Invulnerable = false;
                _n.Health.Health = Mathf.Max(1f, _n.Health.MaxHealth * Mathf.Clamp01(share));
            }
            _safeUntil = Time.time + HeartfallRules.RiseSafe;
            if (_suit != null)
            {
                _suit.Tint(2f, 0f, 1.7f);
                _suit.Burn(1f);
            }
            BattleFx.Impact(_n.ChestPosition, Vector3.up, _family, 1.4f);
        }

        public override bool PetAt(out Vector3 at)
        {
            at = Feet;
            return _mind != null && _mind.PetAt(out at);
        }

        public override bool Line(out Vector3 a, out Vector3 b)
        {
            a = b = Feet;
            return _mind != null && _mind.Line(out a, out b);
        }

        public override bool Owns(GameObject source)
        {
            return source != null && (base.Owns(source) || (_mind != null && _mind.OwnsPet(source)));
        }

        /// <summary>The battle ended: it dissolves into light and everything it made goes with it.</summary>
        public void Leave()
        {
            if (_gone) return;
            _gone = true;
            try { if (_mind != null) _mind.End(); }
            catch (Exception e) { Log.Exception("An Echo's mind ends", e); }
            _mind = null;
            if (_suit != null) _suit.End();
            _suit = null;
            if (_light != null) UnityEngine.Object.Destroy(_light.gameObject);
            _light = null;
            if (_n == null) return;
            try
            {
                if (_n.Health != null)
                {
                    _n.Health.Damaged -= _damaged;
                    _n.Health.OnLethal = null;
                }
                BattleFx.Impact(_n.ChestPosition, Vector3.up, _family, 2f);
                PetUnleashFx.Wave(_family, _n.transform.position, 0.3f, 3f, 0f, 0.35f, true);
                _n.EchoEnd();
                _n.Persistent = false;
                _n.RingRetire(false);
            }
            catch (Exception e) { Log.Exception("An Echo leaves", e); }
            UnityEngine.Object.Destroy(_n.gameObject);
            _n = null;
        }

        /// <summary>One short line for the test bot.</summary>
        public string DebugState
        {
            get
            {
                if (_gone || _n == null) return Name + " gone";
                return Name + " " + (_down ? "down" : "up") + " " + Mathf.RoundToInt(_n.Health.Health) + "/" + Mathf.RoundToInt(_n.Health.MaxHealth) +
                       (_suit != null ? " suit" : " plain") + " " + (_mind != null ? _mind.DebugLine : "");
            }
        }
    }
}
