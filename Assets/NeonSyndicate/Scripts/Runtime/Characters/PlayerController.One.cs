using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How he moves while he and a master are one: he runs and leaps like the pet, comes down without a scratch, nothing throws him
    /// off his feet, and where the pet has wings one more press of jump in the air carries him. The numbers stand in OneRules, the
    /// change itself in BondSystem.One.
    /// </summary>
    public sealed partial class PlayerController
    {
        /// <summary>How deep he is one with a grown pet: 0 himself, 2 its arms, back and crest, 3 its whole body (LookOneBody sets it).</summary>
        [System.NonSerialized] public int MorphDepth;

        /// <summary>The pet he is one with, whole ("" while he is himself).</summary>
        private static string OneKind { get { return Game.Bonds != null ? Game.Bonds.WholeKind : ""; } }

        /// <summary>True where the wings of the one being can carry him.</summary>
        private bool OneWings
        {
            get
            {
                string k = OneKind;
                return k.Length > 0 && OneRules.Flies(k) && TravelAllowed;
            }
        }

        private static float OneSpeed
        {
            get
            {
                string k = OneKind;
                return k.Length > 0 ? OneRules.Run(k) : 1f;
            }
        }

        /// <summary>The speed upwards of an ordinary jump. As the one being he leaps like the pet, and far ahead when he runs.</summary>
        private float OneJump(Vector3 wish)
        {
            string k = OneKind;
            if (k.Length == 0) return 5.3f;
            if (wish.sqrMagnitude > 0.1f) _vel += wish.normalized * OneRules.JumpAhead(k);
            return OneRules.JumpSpeed(k);
        }

        /// <summary>He comes down as the one being: no fall hurts him, and a hard landing throws up a ring. False while he is himself.</summary>
        private bool OneComesDown(float fall)
        {
            if (OneKind.Length == 0) return false;
            Game.Bonds.OneLands(fall);
            return true;
        }

        /// <summary>He melted together with the pet that flew under him: its wings are his now, and the flight goes on.</summary>
        internal void OneFliesOn(Vector3 v)
        {
            _vel = MathUtil.Flat(v);
            _vy = v.y;
            _grounded = false;
            if (OneWings) StartFlight();
            else EnterAir(false, false);
        }

        /// <summary>A great attack turns him.</summary>
        internal void GreatLead(float yaw)
        {
            _yaw = yaw;
            _vel = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>The hunt of light carries him along its way, through whoever stands there.</summary>
        internal void GreatRun(Vector3 feet, float yaw)
        {
            bool was = Controller.enabled;
            Controller.enabled = false;
            transform.position = feet + Vector3.up * 0.04f;
            Controller.enabled = was;
            _vy = 0f;
            GreatLead(yaw);
        }

        /// <summary>Nothing throws the one being off its feet: what would throw him down pushes him back a little.</summary>
        public override void KnockdownWithVelocity(Vector3 inherited, Vector3 velocityChange, Vector3 point, float minSeconds)
        {
            if (OneKind.Length > 0 && !IsDead && !IsRagdolled && !InVehicle)
            {
                _external += Vector3.ClampMagnitude(MathUtil.Flat(velocityChange) * 0.6f, 6f);
                return;
            }
            base.KnockdownWithVelocity(inherited, velocityChange, point, minSeconds);
        }
    }
}
