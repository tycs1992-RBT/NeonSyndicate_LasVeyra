using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One small flock: it sits at a scene near the player, pecks, and flies up when somebody comes close. Later it settles at
    /// another scene. Eight birds that are used again and again, moved by one call per frame.
    /// </summary>
    public sealed class AvenueBirds
    {
        private const int Count = 8;

        private enum State { Away, Sitting, Flying }

        private sealed class Bird { public Transform Body, Left, Right; public Vector3 At, Speed; public float Phase, Yaw; }

        private readonly Bird[] _birds = new Bird[Count];
        private Transform _root;
        private State _state;
        private float _since, _next;
        private int _turn;
        private Vector3 _middle;

        /// <summary>Moves the flock on by one frame.</summary>
        public void Tick(AvenuePlan plan, Transform owner)
        {
            bool may = LookPeople.Allowed && Avenues.InGame && (Game.Atmo == null || Game.Atmo.NightFactor < 0.5f);
            Vector3 player = Game.Player != null ? Game.Player.transform.position : Vector3.zero;
            if (_state == State.Away)
            {
                if (!may || Time.time < _next) return;
                _next = Time.time + 2.5f;
                Settle(plan, owner, player);
                return;
            }
            float d = (player - _middle).magnitude;
            if (!may || d > 95f) { Hide(6f); return; }
            _since += Time.deltaTime;
            if (_state == State.Sitting)
            {
                for (int i = 0; i < Count; i++)
                {
                    Bird b = _birds[i];
                    float peck = Mathf.Max(0f, Mathf.Sin(Time.time * 2.6f + b.Phase * 5f));
                    peck *= peck * peck;
                    b.Body.rotation = Quaternion.Euler(peck * 42f, b.Yaw + 24f * Mathf.Sin(Time.time * 0.4f + b.Phase), 0f);
                }
                if (d < 8.5f || (d < 17f && Game.Player.CurrentVehicle != null)) FlyUp(player);
                return;
            }
            for (int i = 0; i < Count; i++)
            {
                Bird b = _birds[i];
                b.Speed += new Vector3(Mathf.Sin(_since * 1.3f + b.Phase) * 2.2f, -0.55f, Mathf.Cos(_since * 1.1f + b.Phase) * 2.2f) * Time.deltaTime;
                b.At += b.Speed * Time.deltaTime;
                float beat = Mathf.Sin(Time.time * 27f + b.Phase * 3f) * 58f;
                b.Body.SetPositionAndRotation(b.At, Quaternion.LookRotation(b.Speed));
                b.Left.localRotation = Quaternion.Euler(0f, 0f, -beat);
                b.Right.localRotation = Quaternion.Euler(0f, 0f, beat);
            }
            if (_since > 7f) Hide(Random.Range(10f, 24f));
        }

        private void Hide(float wait)
        {
            _state = State.Away;
            _next = Time.time + wait;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void Settle(AvenuePlan plan, Transform owner, Vector3 player)
        {
            // Goes on from where it looked last, so the flock does not always choose the same scene.
            int n = plan.Scenes.Count;
            for (int k = 0; k < n; k++)
            {
                AvenueScene s = plan.Scenes[(_turn + k) % n];
                if (s.Kind == AvenueKind.Row || !s.Standing) continue;
                float d = MathUtil.FlatDistance(s.At, player);
                if (d < 24f || d > 62f) continue;
                _turn = (_turn + k + 1) % n;
                if (_root == null) Make(owner);
                Vector3 front = MathUtil.DirFromYaw(s.Yaw), side = MathUtil.RightOf(front);
                _middle = s.At + front * (s.Front + 0.4f);
                for (int i = 0; i < Count; i++)
                {
                    Bird b = _birds[i];
                    Vector3 at = _middle + side * Random.Range(-2.6f, 2.6f) + front * Random.Range(-1.8f, 0.9f), g;
                    if (!LookPeople.Ground(at, s.At.y + 5f, out g) || g.y > s.At.y + 3f) g = new Vector3(at.x, s.At.y, at.z);
                    b.At = g + Vector3.up * 0.05f;
                    b.Yaw = Random.Range(0f, 360f);
                    b.Phase = Random.Range(0f, 6.2f);
                    b.Body.position = b.At;
                    b.Left.localRotation = Quaternion.Euler(0f, 0f, 74f);
                    b.Right.localRotation = Quaternion.Euler(0f, 0f, -74f);
                }
                _root.gameObject.SetActive(true);
                _state = State.Sitting;
                _since = 0f;
                return;
            }
        }

        private void FlyUp(Vector3 player)
        {
            _state = State.Flying;
            _since = 0f;
            for (int i = 0; i < Count; i++)
            {
                Vector3 away = MathUtil.Flat(_birds[i].At - player).normalized + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
                _birds[i].Speed = away.normalized * Random.Range(4.2f, 6.8f) + Vector3.up * Random.Range(4f, 6f);
            }
        }

        private void Make(Transform owner)
        {
            _root = new GameObject("Avenue birds").transform;
            _root.SetParent(owner, false);
            Material dark = AvenueLook.Materials[(int)AvenueMat.Iron];
            MeshBuilder body = new MeshBuilder(1), left = new MeshBuilder(1), right = new MeshBuilder(1);
            body.Sphere(0, new Vector3(0f, 0.05f, 0f), new Vector3(0.048f, 0.05f, 0.1f), 5, 8, Quaternion.identity);
            body.Sphere(0, new Vector3(0f, 0.105f, 0.085f), new Vector3(0.033f, 0.034f, 0.038f), 4, 7, Quaternion.identity);
            body.Cylinder(0, new Vector3(0f, 0.1f, 0.115f), 0.011f, 0.002f, 0.035f, 5, QMath.AX(90f), false);
            LookLifeProps.Both(body, 0, new Vector3(-0.02f, 0.055f, -0.08f), new Vector3(0.02f, 0.055f, -0.08f), new Vector3(0.036f, 0.05f, -0.18f), new Vector3(-0.036f, 0.05f, -0.18f));
            Wing(left, -1f);
            Wing(right, 1f);
            Mesh m0 = Shape(body), m1 = Shape(left), m2 = Shape(right);
            Material[] mats = { dark };
            for (int i = 0; i < Count; i++)
            {
                Transform t = Shapes.MeshObject("Bird", m0, mats, _root, false).transform;
                Transform l = Shapes.MeshObject("Left", m1, mats, t, false).transform, r = Shapes.MeshObject("Right", m2, mats, t, false).transform;
                l.localPosition = new Vector3(-0.036f, 0.075f, 0.02f);
                r.localPosition = new Vector3(0.036f, 0.075f, 0.02f);
                t.localScale = Vector3.one * (1.15f + 0.05f * (i % 4));
                _birds[i] = new Bird { Body = t, Left = l, Right = r };
            }
        }

        private Mesh Shape(MeshBuilder b)
        {
            Mesh m = b.ToMesh("Avenue bird");
            return OwnedMeshes.Track(_root.gameObject, m);
        }

        private static void Wing(MeshBuilder b, float side)
        {
            LookLifeProps.Both(b, 0, new Vector3(0f, 0f, 0.05f), new Vector3(side * 0.1f, 0f, 0.055f), new Vector3(side * 0.1f, 0f, -0.045f), new Vector3(0f, 0f, -0.05f));
            LookLifeProps.Both(b, 0, new Vector3(side * 0.1f, 0f, 0.055f), new Vector3(side * 0.21f, 0f, 0f), new Vector3(side * 0.19f, 0f, -0.035f), new Vector3(side * 0.1f, 0f, -0.045f));
        }
    }
}
