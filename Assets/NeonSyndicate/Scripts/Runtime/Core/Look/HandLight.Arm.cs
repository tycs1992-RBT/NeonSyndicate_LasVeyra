using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The arm of light: bands and rows of broken plates in the family's shape that join the wrist of a big hand to his own
    /// cuff. It leaves the cuff along his real forearm and is laid anew every frame, so it follows his hand. When the hand
    /// breaks it breaks too, from the big wrist back to his fist; the cord of a hand that flies off snaps after 0.2 s with a
    /// small spark at the cuff. A fixed pool, one draw call each, nothing is allocated while it runs.
    /// </summary>
    public static partial class HandLight
    {
        /// <summary>Most arms of light at once; a hand that finds none free goes without.</summary>
        public const int Arms = 8;

        private const int ArmCorners = HandLightRules.ArmMost * HandLightRules.ArmSides * 6;

        private sealed class Arm
        {
            public GameObject Go;
            public Transform T;
            public MeshRenderer Render;
            public Mesh Mesh;
            public Item On;
            public readonly Vector3[] Points = new Vector3[ArmCorners], Normals = new Vector3[ArmCorners];
            public readonly Vector4[] Pieces = new Vector4[ArmCorners];
            public Vector3 Way, Back;
            public float Length, Wide;
        }

        private static readonly int OrderId = Shader.PropertyToID("_Order");
        private static Arm[] _arms;

        /// <summary>Where the wrists of the led hands of light are in this frame (right, left), and whether his pose follows one of them.</summary>
        private static Vector3 _reachR, _reachL;
        private static bool _wantR, _wantL, _reaching;

        private static void ResetArms() { _arms = null; _wantR = _wantL = _reaching = false; }

        /// <summary>
        /// Called once a frame after the hands were placed: while one led hand of light hangs on his arm, his real arm is
        /// stretched out at its wrist, so it is one long arm and never a sign that stands beside him. Two hands (the twin
        /// beam) have a pose of their own, and a clash has the last word.
        /// </summary>
        private static void ReachOut()
        {
            PlayerController p = Game.Player;
            HumanoidPose pose = p != null && p.Anim != null ? p.Anim.Pose : null;
            bool one = _wantR != _wantL && pose != null && !CrewBattle.InClash;
            if (one)
            {
                pose.HandGoal = _wantR ? _reachR : _reachL;
                pose.HandGoalKind = _wantR ? 1 : 3;
                _reaching = true;
            }
            else if (_reaching)
            {
                _reaching = false;
                if (pose != null && !CrewBattle.InClash) pose.HandGoalKind = 0;
            }
            _wantR = _wantL = false;
        }

        /// <summary>How many arms of light are drawn now.</summary>
        public static int LiveArms
        {
            get
            {
                int n = 0;
                for (int i = 0; _arms != null && _root != null && i < _arms.Length; i++) if (_arms[i].On != null) n++;
                return n;
            }
        }

        /// <summary>His wrist on that side, the way his forearm points, and his size. False when he is not there.</summary>
        private static bool Cuff(HumanoidRig rig, bool left, out Vector3 wrist, out Vector3 way, out float scale)
        {
            wrist = Vector3.zero; way = Vector3.forward; scale = 1f;
            if (rig == null) return false;
            Transform arm = left ? rig.ForearmL : rig.ForearmR, hand = left ? rig.HandL : rig.HandR;
            if (arm == null || hand == null) return false;
            wrist = hand.position;
            way = wrist - arm.position;
            way = way.sqrMagnitude > 1e-8f ? way.normalized : hand.forward;
            scale = Mathf.Max(0.3f, rig.Scale) / LookArmRules.MadeFor;
            // The arm of light starts on his cuff, above the wrist, so its first band wraps the metal.
            wrist -= way * (HandLightRules.CuffUp * scale);
            return true;
        }

        /// <summary>Ties a new hand of light to his arm on its side. A thrown hand only when it is big and starts near his fist.</summary>
        private static void Join(Item it)
        {
            PlayerController p = Game.Player;
            Vector3 wrist, way;
            float scale;
            if (p == null || !Cuff(p.Rig, it.Left, out wrist, out way, out scale)) return;
            if (it.Mode == Mode.Thrown && !HandLightRules.Corded(it.Size, (it.From - wrist).magnitude)) return;
            it.Rig = p.Rig;
            if (_arms == null || _arms.Length == 0 || _arms[0].Go == null) MakeArms();
            for (int i = 0; i < _arms.Length; i++)
            {
                if (_arms[i].On != null) continue;
                _arms[i].On = it;
                it.Arm = _arms[i];
                _arms[i].Render.sharedMaterial = it.Render.sharedMaterial;
                _arms[i].Render.enabled = false;
                _arms[i].Go.SetActive(true);
                return;
            }
        }

        private static void Loose(Item it)
        {
            Arm a = it.Arm;
            it.Arm = null;
            if (a == null || a.On != it) return;
            a.On = null;
            if (a.Go != null) a.Go.SetActive(false);
        }

        private static void MakeArms()
        {
            _arms = new Arm[Arms];
            int[] tris = new int[ArmCorners];
            Vector3[] edge = new Vector3[ArmCorners];
            for (int i = 0; i < ArmCorners; i++) tris[i] = i;
            // Every plate is two triangles (a, b, c) and (a, c, d): their shared edge is not a cut edge.
            for (int q = 0; q < ArmCorners / 6; q++)
            {
                edge[q * 6] = new Vector3(1f, 1f, 0f); edge[q * 6 + 1] = new Vector3(0f, 2f, 0f); edge[q * 6 + 2] = new Vector3(0f, 1f, 1f);
                edge[q * 6 + 3] = new Vector3(1f, 0f, 1f); edge[q * 6 + 4] = new Vector3(0f, 1f, 1f); edge[q * 6 + 5] = new Vector3(0f, 0f, 2f);
            }
            for (int i = 0; i < Arms; i++)
            {
                Arm a = new Arm { Go = new GameObject("Arm of light " + i) };
                a.T = a.Go.transform;
                a.T.SetParent(_root, false);
                a.Mesh = new Mesh { name = "Arm of light", hideFlags = HideFlags.DontSave };
                a.Mesh.MarkDynamic();
                a.Mesh.SetVertices(a.Points);
                a.Mesh.SetNormals(a.Normals);
                a.Mesh.SetUVs(1, a.Pieces);
                a.Mesh.SetUVs(2, edge);
                a.Mesh.SetTriangles(tris, 0, false);
                a.Go.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
                a.Render = a.Go.AddComponent<MeshRenderer>();
                a.Render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                a.Render.receiveShadows = false;
                a.Render.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                a.Render.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                a.Go.SetActive(false);
                _arms[i] = a;
            }
        }

        private static float ArmChance(int a, int b)
        {
            float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        /// <summary>
        /// Called for a tied hand after it was placed: lays the arm from his cuff to the wrist of the hand (its place, the
        /// way its fingers point, the metres of one unit of the hand), or lets it break.
        /// </summary>
        private static void ArmTick(Item it, float age, float broken, bool calm, Vector3 wrist, Vector3 fingers, float unit, Color rim)
        {
            Arm a = it.Arm;
            Vector3 cuff, forearm;
            float body;
            float gone = it.Mode == Mode.Thrown ? HandLightRules.CordBroken(age, it.Seconds, calm) : broken;
            if (a == null || a.Go == null || !Cuff(it.Rig, it.Left, out cuff, out forearm, out body) || gone >= 1f || (_plain && gone > 0f)) { Loose(it); return; }
            bool snap = false;
            if (gone <= 0f)
            {
                a.Length = (wrist - cuff).magnitude;
                if (a.Length < 0.04f) { a.Render.enabled = false; return; }
                a.Way = (wrist - cuff) / a.Length;
                a.Back = (cuff - wrist) * 0.8f;
                a.Wide = HandLightRules.WristWide * unit;
                a.T.SetPositionAndRotation(cuff, Quaternion.identity);
                Lay(a, it.Tone.Family, forearm, wrist - cuff, fingers, HandLightRules.CuffWide * body, a.Wide);
                if (it.Mode == Mode.Led && Game.Player != null && it.Rig == Game.Player.Rig)
                {
                    if (it.Left) { _wantL = true; _reachL = wrist; } else { _wantR = true; _reachR = wrist; }
                }
            }
            else if (!it.Snapped)
            {
                it.Snapped = true;
                snap = it.Mode == Mode.Thrown && age < it.Seconds;
            }
            a.Render.enabled = a.Length >= 0.04f;
            if (!_plain)
            {
                _block.SetFloat(FamilyId, (int)it.Tone.Family);
                _block.SetFloat(GrowId, 1f);
                _block.SetFloat(BreakId, gone);
                _block.SetFloat(OrderId, 1f);
                _block.SetVector(AxisId, new Vector4(a.Way.x, a.Way.y, a.Way.z, 0f));
                _block.SetVector(SpanId, new Vector4(a.Length, Mathf.Max(0.02f, a.Wide), a.Wide * (calm ? 0.6f : 1.2f), (it.Stamp % 89) * 0.41f));
                // The pieces fly back along the arm: it is drawn back into his fist.
                _block.SetVector(PushId, a.Back);
                _block.SetColor(RimId, rim);
                a.Render.SetPropertyBlock(_block);
            }
            // The cord of a hand that flies on has snapped: a small spark of the family at his cuff.
            if (snap) Thrown(HandShape.Spread, it.Left, cuff, cuff + forearm * (0.14f * body), Quaternion.LookRotation(forearm, Mathf.Abs(forearm.y) > 0.9f ? Vector3.forward : Vector3.up), 0.2f * body, 0.04f, it.Tone);
        }

        /// <summary>Lays the pieces along the arm, in the space of the cuff (the wrist of the big hand lies at to).</summary>
        private static void Lay(Arm a, WarFamily family, Vector3 forearm, Vector3 to, Vector3 fingers, float cuffWide, float wristWide)
        {
            int pieces = HandLightRules.ArmPieces(a.Length), n = 0;
            Vector4 look = HandLightRules.ArmPlates(family);
            Vector3 low = Vector3.zero, high = Vector3.zero, zero = Vector3.zero;
            for (int i = 0; i < pieces; i++)
            {
                // Bands and rows of broken plates take turns; the first band lies round his cuff.
                bool band = (i & 1) == 0;
                int sides = band ? HandLightRules.ArmSides : Mathf.Clamp((int)look.x, 3, HandLightRules.ArmSides);
                float t0 = HandLightRules.ArmPlace((i + 0.08f) / pieces), t1 = HandLightRules.ArmPlace((i + (band ? 0.46f : 0.94f)) / pieces);
                float open = band ? 1.04f : look.y, keep = band ? 1f : look.z, fill = band ? 0.93f : look.w;
                Vector3 c0 = HandLightRules.ArmPoint(zero, forearm, to, fingers, t0), c1 = HandLightRules.ArmPoint(zero, forearm, to, fingers, t1);
                Vector3 w0 = HandLightRules.ArmWay(zero, forearm, to, fingers, t0).normalized, w1 = HandLightRules.ArmWay(zero, forearm, to, fingers, t1).normalized;
                Vector3 u0 = Vector3.Cross(w0, Mathf.Abs(w0.y) > 0.92f ? Vector3.right : Vector3.up).normalized, v0 = Vector3.Cross(w0, u0);
                Vector3 u1 = Vector3.Cross(w1, Mathf.Abs(w1.y) > 0.92f ? Vector3.right : Vector3.up).normalized, v1 = Vector3.Cross(w1, u1);
                float r0 = HandLightRules.ArmWide(t0, cuffWide, wristWide), r1 = HandLightRules.ArmWide(t1, cuffWide, wristWide) * open;
                float half = Mathf.PI / sides * fill, turn = i * 0.55f;
                for (int j = 0; j < sides; j++)
                {
                    float at = turn + j * 2f * Mathf.PI / sides, rough = band ? 1f : 0.95f + 0.1f * ArmChance(i, j);
                    Vector3 p0 = c0 + (u0 * Mathf.Cos(at - half) + v0 * Mathf.Sin(at - half)) * r0;
                    Vector3 p1 = c0 + (u0 * Mathf.Cos(at + half) + v0 * Mathf.Sin(at + half)) * r0;
                    Vector3 p2 = c1 + (u1 * Mathf.Cos(at + half * keep) + v1 * Mathf.Sin(at + half * keep)) * (r1 * rough);
                    Vector3 p3 = c1 + (u1 * Mathf.Cos(at - half * keep) + v1 * Mathf.Sin(at - half * keep)) * (r1 * rough);
                    Vector3 normal = Vector3.Cross(p1 - p0, p3 - p0).normalized, mid = (p0 + p1 + p2 + p3) * 0.25f;
                    Vector4 piece = new Vector4(mid.x, mid.y, mid.z, i * HandLightRules.ArmSides + j);
                    a.Points[n] = p0; a.Points[n + 1] = p1; a.Points[n + 2] = p2; a.Points[n + 3] = p0; a.Points[n + 4] = p2; a.Points[n + 5] = p3;
                    for (int k = 0; k < 6; k++) { a.Normals[n + k] = normal; a.Pieces[n + k] = piece; }
                    n += 6;
                    low = Vector3.Min(low, Vector3.Min(Vector3.Min(p0, p1), Vector3.Min(p2, p3))); high = Vector3.Max(high, Vector3.Max(Vector3.Max(p0, p1), Vector3.Max(p2, p3)));
                }
            }
            for (int i = n; i < ArmCorners; i++) { a.Points[i] = zero; a.Pieces[i] = Vector4.zero; }
            a.Mesh.SetVertices(a.Points);
            a.Mesh.SetNormals(a.Normals);
            a.Mesh.SetUVs(1, a.Pieces);
            // The pieces fly when it breaks: the bounds are wide enough for it, so it is never cut away.
            Bounds b = new Bounds((low + high) * 0.5f, high - low);
            b.Expand(a.Length * 1.5f + 1f);
            a.Mesh.bounds = b;
        }
    }
}
