using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A calm beast of burden that walks slowly up and down a stretch of road with bags, a bedroll and a lamp on its back.
    /// It is scenery with a real animated body: it does not fight, and it only stops when there is danger near.
    /// </summary>
    public sealed class LookPackBeast : MonoBehaviour
    {
        /// <summary>Walking speed in metres per second.</summary>
        public const float Speed = 1.15f;
        /// <summary>True once the body is there.</summary>
        public bool Ready { get { return _rig != null; } }
        public Vector3 Velocity { get; private set; }
        private Vector3 _a, _b;
        private Task<CreatureBody> _job;
        private CreatureRig _rig;
        private CreatureBody _body;
        private Transform _packs, _front, _back;
        private bool _toB = true;
        private float _yaw, _rest, _ground, _groundNext, _rate;
        private int _threat;

        /// <summary>Starts at the middle between two points and walks between them.</summary>
        public void Init(Vector3 a, Vector3 b, int seed)
        {
            _a = a;
            _b = b;
            _threat = Threats.LatestSerial;
            _yaw = Quaternion.LookRotation(MathUtil.Flat(b - a).normalized).eulerAngles.y;
            transform.SetPositionAndRotation(Vector3.Lerp(a, b, 0.4f), Quaternion.Euler(0f, _yaw, 0f));
            _ground = transform.position.y;
            gameObject.layer = Layers.Characters;
            CreatureLook look = ObsidianLookH8S.For("ash_burrower", seed).Clone();
            look.Scale *= 1.42f;
            look.GlowStrength *= 0.5f;
            int detail = BodyFactory.AmbientDetail;
            _job = Task.Run(() => CreatureBuilder.Build(look, detail));
        }

        private void Update()
        {
            if (_job != null)
            {
                if (!_job.IsCompleted) return;
                Task<CreatureBody> done = _job;
                _job = null;
                if (done.IsFaulted || done.Result == null) { Log.Warn("Pack beast was not built."); return; }
                _body = done.Result;
                _rig = CreatureRig.Build(gameObject, _body, null, true);
                _rig.SetGlow(0.5f);
                Pack();
            }
            if (_rig == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Move(dt);
            CreaturePoseInput p = CreaturePoseInput.Idle(transform.position, _yaw);
            p.Velocity = Velocity;
            p.YawRate = _rate;
            p.Time = Time.time;
            if (Game.Player != null && (Game.Player.transform.position - transform.position).sqrMagnitude < 49f)
            {
                p.HasLookTarget = true;
                p.LookTarget = Game.Player.HeadPosition;
            }
            _rig.Pose.Solve(ref p, dt);
            _rig.ApplyPose();
        }

        private void Move(float dt)
        {
            ThreatEvent danger;
            if (Threats.Query(transform.position, _threat, out danger)) { _threat = Threats.LatestSerial; _rest = Mathf.Max(_rest, 6f); }
            _rest -= dt;
            Vector3 goal = _toB ? _b : _a, to = MathUtil.Flat(goal - transform.position);
            if (to.magnitude < 1.2f) { _toB = !_toB; _rest = 9f; }
            float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(_yaw, want);
            float speed = 0f;
            _rate = 0f;
            if (_rest <= 0f)
            {
                _rate = Mathf.Clamp(off * 1.5f, -32f, 32f);
                _yaw += _rate * dt;
                speed = Speed * Mathf.Clamp(1f - Mathf.Abs(off) / 120f, 0.35f, 1f);
                if (Game.Player != null && Ahead(Game.Player.transform.position)) speed = 0f;
            }
            Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Velocity = Vector3.MoveTowards(Velocity, forward * speed, dt * 1.6f);
            Vector3 at = transform.position + Velocity * dt;
            if (Time.time > _groundNext)
            {
                _groundNext = Time.time + 0.2f;
                Vector3 g;
                if (LookPeople.Ground(at, at.y + 2.5f, out g) && Mathf.Abs(g.y - at.y) < 1.2f) _ground = g.y;
            }
            at.y = Mathf.MoveTowards(at.y, _ground, dt * 0.8f);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, _yaw, 0f));
        }

        private bool Ahead(Vector3 p)
        {
            Vector3 local = transform.InverseTransformPoint(p);
            return local.z > 0f && local.z < 3.4f && Mathf.Abs(local.x) < 1.1f && Mathf.Abs(local.y) < 2f;
        }

        // ------------------------------------------------------------------ the load on its back

        /// <summary>Measures the back in the body's own points, so the load sits on it whatever the beast looks like.</summary>
        private void Pack()
        {
            CreatureSkeleton s = _body.Skeleton;
            if (s.Chest < 0 || s.Pelvis < 0) return;
            _front = _rig.Bones[s.Chest];
            _back = _rig.Bones[s.Pelvis];
            Vector3 middle = transform.InverseTransformPoint(Vector3.Lerp(_front.position, _back.position, 0.5f));
            float top = middle.y + 0.2f, half = 0.25f;
            List<Vector3> points = _body.Mesh.Vertices;
            for (int i = 0; i < points.Count; i++)
            {
                if (Mathf.Abs(points[i].z - middle.z) > 0.22f) continue;
                if (Mathf.Abs(points[i].x) < 0.16f) top = Mathf.Max(top, points[i].y);
                if (points[i].y > middle.y - 0.1f) half = Mathf.Max(half, Mathf.Abs(points[i].x));
            }
            float up = Mathf.Min(top - middle.y, 0.75f), w = Mathf.Min(half, 0.62f);
            MeshBuilder b = LookLifeProps.Builder();
            b.Box((int)LifeMat.Red, new Vector3(0f, up + 0.01f, 0f), new Vector3(w * 1.5f, 0.05f, 0.85f), UVMode.World);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box((int)LifeMat.Red, new Vector3(side * w * 0.96f, up * 0.62f, 0f), new Vector3(0.05f, up * 0.85f, 0.85f), QMath.AZ(side * 16f), UVMode.World);
                for (int k = -1; k <= 1; k += 2)
                {
                    b.Sphere((int)LifeMat.Linen, new Vector3(side * (w + 0.13f), up * 0.45f, k * 0.23f), new Vector3(0.17f, 0.25f, 0.21f), 7, 10, Quaternion.identity);
                    b.Limb((int)LifeMat.Iron, new Vector3(side * (w + 0.12f), up * 0.45f + 0.22f, k * 0.23f), new Vector3(0f, up + 0.06f, k * 0.2f), 0.014f, 4);
                }
            }
            b.Cylinder((int)LifeMat.Teal, new Vector3(-w * 0.72f, up + 0.15f, -0.24f), 0.13f, 0.13f, w * 1.44f, 12, QMath.AZ(-90f), true);
            LookLifeProps.Crate(b, new Vector3(0f, up + 0.03f, 0.17f), 4f, 0.36f);
            LookLifeProps.Lantern(b, new Vector3(w * 0.55f, up + 0.30f, 0.46f), 0.24f);
            GameObject packs = LookLifeProps.Finish(b, transform, "Packs");
            if (packs == null) return;
            packs.layer = Layers.Characters;
            _packs = packs.transform;
            LookLifeProps.Lamp(_packs, new Vector3(w * 0.55f, up + 0.45f, 0.55f), new Color(1f, 0.66f, 0.34f), 7f, 1.3f);
        }

        private void LateUpdate()
        {
            if (_packs == null || _front == null || _back == null) return;
            Vector3 along = _front.position - _back.position;
            if (along.sqrMagnitude < 0.001f) return;
            _packs.SetPositionAndRotation(Vector3.Lerp(_front.position, _back.position, 0.5f), Quaternion.LookRotation(along.normalized, Vector3.Slerp(Vector3.up, transform.up, 0.5f)));
        }
    }
}
