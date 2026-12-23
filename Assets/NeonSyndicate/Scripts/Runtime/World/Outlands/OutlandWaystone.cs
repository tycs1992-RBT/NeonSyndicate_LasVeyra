using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// An old stone that wants powers of one crystal family. A ring of light moves around it; stand inside and use a power
    /// of the stone's colour, four times. Without a power of that family the use key gives the stone crystal energy instead,
    /// so nobody is locked out.
    /// </summary>
    public sealed class OutlandWaystone : OutlandActivity
    {
        private readonly Transform[] _sockets = new Transform[OutlandRules.StoneSteps];
        private Transform _circle;
        private Light _stone, _spot;
        private float[] _cool;
        private Vector3 _target;
        private int _step, _seed;
        private float _left, _say;

        public OutlandWaystone(OutlandSystem sys, OutlandSpot spot) : base(sys, spot) { }

        protected override string Prompt { get { return "Press E to touch the waystone"; } }

        private string Powers { get { return CrystalPowerRules.FamilyName(Task.Family); } }

        protected override void OnBuild()
        {
            Leave = 45f;
            MeshBuilder b = OutlandLook.Builder();
            b.Cylinder((int)OutMat.Stone, Vector3.zero, 1.5f, 1.35f, 0.24f, 12, Quaternion.identity, true);
            b.Cylinder((int)OutMat.Stone, Vector3.up * 0.24f, 0.95f, 0.82f, 0.3f, 10, Quaternion.identity, true);
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 90f, 0f);
                b.Box((int)OutMat.Stone, q * new Vector3(0f, 1.35f, 0.46f), new Vector3(0.62f, 1.7f, 0.22f), q * Quaternion.Euler(-5f, 0f, 0f), UVMode.World);
                b.Box((int)OutMat.Iron, q * new Vector3(0f, 2.12f, 0.43f), new Vector3(0.7f, 0.1f, 0.26f), q, UVMode.World);
            }
            OutlandLook.Finish(b, Place, "Waystone");
            OutlandLook.Crystal(Root, Place.TransformPoint(Vector3.up * 1.9f), 1.5f, Spot.Yaw + 20f, Task.Family, 1);
            OutlandLook.Solid(Place, Vector3.up * 1.2f, new Vector3(1.3f, 2.4f, 1.3f), Quaternion.identity);
            Material shine = OutlandLook.Shine(Task.Family, 2.4f);
            for (int i = 0; i < _sockets.Length; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 90f, 0f);
                _sockets[i] = OutlandLook.Ring(Place, q * new Vector3(0f, 1.42f, 0.66f), 0.17f, shine, false);
                _sockets[i].localRotation = q * Quaternion.Euler(-5f, 0f, 0f);
                _sockets[i].gameObject.SetActive(false);
            }
            _stone = OutlandLook.Lamp(Place, Vector3.up * 2.8f, Tone, 10f, 1.2f);
            Material ground = OutlandLook.Shine(Task.Family, 1.8f);
            _circle = OutlandLook.Ring(Root, At, OutlandRules.StoneCircle, ground, true);
            _spot = OutlandLook.Lamp(_circle, Vector3.zero, Tone, 7f, 2f);
            _circle.gameObject.SetActive(false);
            Interactable gift = Interactable.Create("Waystone gift", At + Vector3.up * 0.6f, OutlandRules.StoneRing + OutlandRules.StoneCircle, "Press E to give the stone " + (int)OutlandRules.StoneGift + " crystal energy", Give, Root);
            gift.Condition = () => Running && Inside && !HasPower;
            gift.Priority = 1;
            Sockets(Done ? _sockets.Length : 0);
        }

        /// <summary>True when the player has at least one power of the stone's family.</summary>
        private bool HasPower
        {
            get
            {
                if (Game.Abilities == null) return false;
                for (int i = 0; i < Game.Abilities.Unlocked.Length; i++)
                    if (Game.Abilities.Unlocked[i] && CrystalPowerRules.FamilyOf(i) == Task.Family) return true;
                return false;
            }
        }

        private bool Inside { get { return MathUtil.FlatDistance(Game.PlayerPosition, _target) <= OutlandRules.StoneCircle + 0.3f; } }

        private void Sockets(int lit)
        {
            for (int i = 0; i < _sockets.Length; i++) _sockets[i].gameObject.SetActive(i < lit);
            _stone.intensity = 1.2f + lit * 0.8f;
        }

        protected override void OnBegin()
        {
            _step = 0;
            _seed++;
            _left = OutlandRules.StoneSeconds;
            _cool = new float[Game.Abilities != null ? Game.Abilities.Unlocked.Length : 0];
            Watch();
            _circle.gameObject.SetActive(true);
            Sockets(0);
            Next();
        }

        private void Next()
        {
            Vector3 way = Quaternion.Euler(0f, OutlandRules.StoneAngle(Task.Seed + _seed * 13, _step), 0f) * Vector3.forward;
            _target = OutlandSystem.Ground(At + way * OutlandRules.StoneRing);
            _circle.position = _target + Vector3.up * 0.1f;
            Objective(HasPower ? "Stand in the ring of light and use any " + Powers + " power" : "Stand in the ring of light and give the stone energy");
            Counter(Powers.ToUpperInvariant(), _step, OutlandRules.StoneSteps);
        }

        /// <summary>Remembers the recharge of every power; returns true when one of the right family was just used. Wrong is set for another family.</summary>
        private bool Watch() { bool wrong; return Watch(out wrong); }

        private bool Watch(out bool wrong)
        {
            wrong = false;
            bool right = false;
            if (Game.Abilities == null || _cool == null) return false;
            for (int i = 0; i < _cool.Length; i++)
            {
                float now = Game.Abilities.CooldownOf(i);
                if (OutlandRules.WasCast(_cool[i], now))
                {
                    if (CrystalPowerRules.FamilyOf(i) == Task.Family) right = true;
                    else wrong = true;
                }
                _cool[i] = now;
            }
            return right;
        }

        private void Give()
        {
            if (!Running || !Inside || Game.Abilities == null) return;
            if (Game.Abilities.Energy < OutlandRules.StoneGift)
            {
                if (Game.Hud != null) Game.Hud.Notify("Not enough crystal energy. It fills up on its own.", 2.5f);
                return;
            }
            Game.Abilities.AddEnergy(-OutlandRules.StoneGift);
            Fill();
        }

        private void Fill()
        {
            _step++;
            Sockets(_step);
            OutlandSounds.Play(OutlandSounds.Clip.Charge, At + Vector3.up * 2f, 0.9f, 0.9f + 0.12f * _step);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(At + Vector3.up * 2.6f, Tone, OutlandLook.Calm ? 2f : 6f, 16f, 0.6f);
                Game.Fx.CrystalBurst(_target + Vector3.up * 0.4f, Tone, OutlandLook.Calm ? 4 : 14, 1.5f);
            }
            Pad.Rumble(0.35f, 0.2f, 0.25f);
            if (_step >= OutlandRules.StoneSteps) { Win(); return; }
            Next();
        }

        protected override void OnRun(float dt)
        {
            _left -= dt;
            _say -= dt;
            if (Game.Hud != null) Game.Hud.SetTimer("STONE", Mathf.Max(0f, _left));
            if (_left <= 0f) { Fail("The stone went dark. Touch it again when you like."); return; }
            _spot.intensity = 2f + (OutlandLook.Calm ? 0f : Mathf.Sin(Clock * 5f) * 0.7f);
            bool wrong;
            bool right = Watch(out wrong);
            if (right && Inside) { Fill(); return; }
            if ((right || wrong) && _say <= 0f)
            {
                _say = 3f;
                if (Game.Hud != null) Game.Hud.Notify(right ? "Stand inside the ring of light first." : "The stone wants " + Powers + " powers.", 2.2f);
            }
        }

        protected override void OnEnd(bool won)
        {
            _circle.gameObject.SetActive(false);
            Sockets(won ? _sockets.Length : 0);
        }
    }
}
