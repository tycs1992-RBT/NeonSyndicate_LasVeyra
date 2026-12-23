using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the arm weapon that is on Malik right now. It lets the crystal grow out of the bracer piece by piece and
    /// fold back, holds the Glass shield upright in front of him, charges the ball of lightning, and leaves the streak of the
    /// blade. It follows the bones after every pose, also on the live body. It changes nothing but the picture.
    /// </summary>
    [DefaultExecutionOrder(2100)]
    public sealed class LookArms : MonoBehaviour
    {
        private static LookArms _live;

        /// <summary>The charge of the cannon, how cracked the shield is (both 0 to 1), and whether the blade is cutting now.</summary>
        public float Charge, Cracks;
        /// <summary>The blade leaves a streak while this is set.</summary>
        public bool Cutting;
        /// <summary>The shield itself stands in front of him (the grip on the arm stays out without it).</summary>
        public bool PaneUp;

        private readonly LookArmShape[] _shapes = new LookArmShape[ArmRules.Count];
        private PlayerController _player;
        private HumanoidRig _rig;
        private Transform _stand, _ball, _halo;
        private LineRenderer[] _sparks;
        private Light _light;
        private TrailRenderer _trail;
        private ArmKind _kind;
        private float _growth, _pane, _want, _kick, _nextSpark;
        private int _warm;

        /// <summary>Forgets the live one (the objects went with the scene).</summary>
        public static void ResetStatics()
        {
            _live = null;
            LookArmShape.ResetStatics();
            LookArmFx.ResetStatics();
        }

        /// <summary>The arm of this player, made again when his body was rebuilt. Null without a body.</summary>
        public static LookArms Of(PlayerController p)
        {
            if (p == null || p.Rig == null || p.Rig.ForearmR == null || p.Rig.ForearmL == null) return null;
            if (_live != null && _live._rig == p.Rig && _live._player == p) return _live;
            if (_live != null) Destroy(_live.gameObject);
            GameObject go = new GameObject("Look arm weapons");
            _live = go.AddComponent<LookArms>();
            _live._player = p;
            _live._rig = p.Rig;
            _live.Prepare();
            return _live;
        }

        /// <summary>How far the weapon has grown, 0 folded to 1 out.</summary>
        public float Growth { get { return _growth; } }

        /// <summary>Lets a weapon grow. Another one that was out is gone at once, its shards fly off.</summary>
        public void Grow(ArmKind kind)
        {
            if (_kind != kind && _growth > 0f)
            {
                Shape(_kind).Pose(0f, 0f, 0f, 0f);
                if (Game.Fx != null) Game.Fx.CrystalBurst(Wrist(_kind), LookPower.Light(ArmRules.Family(_kind)), 8, 1.4f);
                _growth = 0f;
                _pane = 0f;
            }
            _kind = kind;
            _want = 1f;
            Charge = 0f;
        }

        /// <summary>Folds it back into the bracer.</summary>
        public void Fold()
        {
            _want = 0f;
            Cutting = false;
            PaneUp = false;
            Charge = 0f;
        }

        /// <summary>The shield left his arm (thrown or broken): the pane is gone at once and can grow again.</summary>
        public void DropPane()
        {
            PaneUp = false;
            _pane = 0f;
        }

        /// <summary>A short jolt of the weapon: a shot, or a hit on the shield.</summary>
        public void Kick(float strength) { _kick = Mathf.Max(_kick, strength); }

        /// <summary>The middle of the ball of lightning in front of the fist.</summary>
        public Vector3 Muzzle
        {
            get
            {
                Transform arm = _rig != null ? _rig.ForearmR : null;
                return arm != null ? arm.TransformPoint(0f, -LookArmRules.Muzzle * _rig.Scale, 0f) : transform.position;
            }
        }

        /// <summary>The middle of the shield.</summary>
        public Vector3 PaneCentre { get { return _stand != null ? _stand.position : transform.position; } }

        /// <summary>The wrist of the arm that carries a weapon.</summary>
        public Vector3 Wrist(ArmKind kind)
        {
            Transform hand = _rig == null ? null : LookArmRules.LeftArm(kind) ? _rig.HandL : _rig.HandR;
            return hand != null ? hand.position : transform.position;
        }

        private LookArmShape Shape(ArmKind kind)
        {
            int i = (int)kind;
            if (_shapes[i] == null)
            {
                bool left = LookArmRules.LeftArm(kind);
                _shapes[i] = new LookArmShape(kind, left ? _rig.ForearmL : _rig.ForearmR, left ? _rig.HandL : _rig.HandR, _stand, Mathf.Max(0.3f, _rig.Scale), left);
            }
            return _shapes[i];
        }

        private void Prepare()
        {
            _stand = new GameObject("Stand").transform;
            _stand.SetParent(transform, false);
            GameObject lamp = new GameObject("Light");
            lamp.transform.SetParent(transform, false);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = 5.5f;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
            GameObject ball = Shapes.MeshObject("Ball", Shapes.SphereMesh, new[] { Mats.Emissive(new Color(0.82f, 0.90f, 1f), 4f) }, transform, false);
            GameObject halo = Shapes.MeshObject("Halo", Shapes.QuadMesh, new[] { Mats.Glow(new Color(0.42f, 0.80f, 1f, 0.75f)) }, transform, false);
            _ball = ball.transform;
            _halo = halo.transform;
            ball.SetActive(false);
            halo.SetActive(false);
            _sparks = new LineRenderer[4];
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = LookArmFx.Line(transform, 7);
                _sparks[i].widthMultiplier = 0.014f;
                _sparks[i].enabled = false;
            }
            GameObject streak = new GameObject("Streak");
            streak.transform.SetParent(transform, false);
            _trail = streak.AddComponent<TrailRenderer>();
            _trail.time = 0.16f;
            _trail.minVertexDistance = 0.05f;
            _trail.widthMultiplier = 0.62f;
            _trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.35f));
            _trail.sharedMaterial = LookArmFx.Streak();
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.emitting = false;
        }

        private void LateUpdate()
        {
            if (_player == null || _rig == null || _rig.ForearmR == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            float was = _growth;
            _growth = Mathf.MoveTowards(_growth, _want, dt / (_want > _growth ? ArmRules.GrowSeconds : ArmRules.FoldSeconds));
            _pane = Mathf.MoveTowards(_pane, PaneUp ? 1f : 0f, dt / (PaneUp ? 0.20f : 0.25f));
            _kick = Mathf.MoveTowards(_kick, 0f, dt * 5f);
            bool any = _growth > 0f || was > 0f || _pane > 0f;
            _trail.emitting = Cutting && _growth > 0.5f;
            if (!any)
            {
                if (_light.enabled) Quiet();
                // One weapon is made ready at a time while nothing is out, so the first use does not stutter.
                if (_warm < ArmRules.Count && Time.frameCount % 30 == 0) Shape((ArmKind)_warm++);
                return;
            }
            PlaceStand();
            LookArmShape shape = Shape(_kind);
            shape.Pose(_growth, _pane, 1f + Charge * 9f, dt);
            if (_kind == ArmKind.Glass) shape.Crack(Cracks);
            if (_kind == ArmKind.Storm) Lightning();
            else if (_ball.gameObject.activeSelf) HideBall();
            Shine();
            if (_kind == ArmKind.Ember) _trail.transform.position = _rig.ForearmR.TransformPoint(0.05f * _rig.Scale, -LookArmRules.BladeTip * 0.72f * _rig.Scale, 0f);
        }

        private void Quiet()
        {
            _light.enabled = false;
            HideBall();
        }

        private void HideBall()
        {
            _ball.gameObject.SetActive(false);
            _halo.gameObject.SetActive(false);
            for (int i = 0; i < _sparks.Length; i++) _sparks[i].enabled = false;
        }

        /// <summary>The shield stands upright in front of the left forearm and leans back a little when it is hit.</summary>
        private void PlaceStand()
        {
            if (_kind != ArmKind.Glass) return;
            float s = _rig.Scale;
            Vector3 ahead = _player.transform.forward, side = _player.transform.right;
            Vector3 at = Vector3.Lerp(_rig.ForearmL.position, _rig.HandL.position, 0.6f) + ahead * ((0.20f - 0.06f * _kick) * s) + side * (0.05f * s) - Vector3.up * (0.22f * s);
            _stand.SetPositionAndRotation(at, Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(-7f - 9f * _kick, -5f, 3f));
        }

        private void Lightning()
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float size = Mathf.Clamp01(_growth * 2f - 1f) * (0.055f + 0.115f * Charge + 0.05f * _kick) * _rig.Scale;
            bool on = size > 0.004f;
            if (_ball.gameObject.activeSelf != on)
            {
                _ball.gameObject.SetActive(on);
                _halo.gameObject.SetActive(on);
            }
            Vector3 at = Muzzle;
            float beat = calm ? 1f : 1f + 0.12f * Mathf.Sin(Time.time * 47f);
            _ball.position = at;
            _ball.localScale = Vector3.one * (size * beat);
            _halo.position = at;
            _halo.localScale = Vector3.one * (size * 5.5f * beat);
            if (Game.Cam != null) _halo.rotation = Game.Cam.transform.rotation;
            if (Time.time < _nextSpark) return;
            _nextSpark = Time.time + 0.045f;
            Transform arm = _rig.ForearmR;
            for (int i = 0; i < _sparks.Length; i++)
            {
                bool lit = on && Random.value < (calm ? 0.25f : 0.35f + 0.6f * Charge);
                _sparks[i].enabled = lit;
                if (!lit) continue;
                float a = Random.value * 6.283f, wide = (0.10f + 0.06f * Charge) * _rig.Scale;
                Vector3 rim = arm.TransformPoint(Mathf.Cos(a) * wide, -(0.36f + 0.08f * Random.value) * _rig.Scale, Mathf.Sin(a) * wide);
                LookArmFx.Zigzag(_sparks[i], at, rim, 0.035f + 0.05f * Charge);
            }
        }

        private void Shine()
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            Color c = LookPower.Light(ArmRules.Family(_kind));
            float flick = _kind == ArmKind.Ember && !calm ? 0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 11f, 0.3f) : 1f;
            _light.enabled = _growth > 0.02f;
            _light.color = c;
            _light.intensity = _growth * (_kind == ArmKind.Void ? 1.6f : _kind == ArmKind.Glass ? 0.9f : 2.2f) * flick * (1f + Charge * 1.6f + _kick);
            _light.transform.position = _kind == ArmKind.Glass ? _stand.position + _player.transform.forward * 0.25f : Vector3.Lerp(Wrist(_kind), Muzzle, 0.6f);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _shapes.Length; i++) if (_shapes[i] != null) _shapes[i].Remove();
            if (_live == this) _live = null;
        }

        /// <summary>
        /// For pictures: all four weapons fully grown, side by side in front of a point, each on a plain dark arm. Destroy the
        /// returned object to take them away.
        /// </summary>
        public static GameObject ShowAll(Vector3 at, Quaternion turn)
        {
            GameObject root = new GameObject("Look arm weapons on show");
            root.transform.SetPositionAndRotation(at, turn);
            Material cloth = Mats.Solid(new Color(0.09f, 0.075f, 0.07f), 0.25f);
            for (int i = 0; i < ArmRules.Count; i++)
            {
                Transform arm = new GameObject(ArmRules.Names[i]).transform;
                arm.SetParent(root.transform, false);
                // Held up like raised fists, the back of the hand towards whoever looks.
                arm.localPosition = new Vector3((i - 1.5f) * 1.0f, 0.95f, 0f);
                arm.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.down);
                GameObject sleeve = Shapes.MeshObject("Sleeve", Shapes.CylinderMesh, new[] { cloth }, arm, true);
                sleeve.transform.localPosition = new Vector3(0f, -0.11f, 0f);
                sleeve.transform.localScale = new Vector3(0.115f, 0.17f, 0.115f);
                Transform hand = new GameObject("Hand").transform;
                hand.SetParent(arm, false);
                hand.localPosition = new Vector3(0f, -LookArmRules.ArmLength, 0f);
                Transform stand = new GameObject("Stand").transform;
                stand.SetParent(root.transform, false);
                stand.localPosition = arm.localPosition + new Vector3(0f, 0.12f, 0.34f);
                LookArmShape shape = new LookArmShape((ArmKind)i, arm, hand, stand, LookArmRules.MadeFor, false);
                shape.Pose(1f, 1f, 0f, 0f);
                if (i == (int)ArmKind.Glass) shape.Crack(0.5f);
            }
            return root;
        }
    }
}
