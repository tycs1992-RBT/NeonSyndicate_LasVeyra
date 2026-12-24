using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The streak a weapon, a fist or a foot draws through the air while it cuts: a ribbon between the grip and the tip
    /// over the last tenth of a second, bright at the edge, gone when the swing ends.
    /// </summary>
    public sealed class MeleeTrail : MonoBehaviour
    {
        private const int Max = 18;
        private const float Life = 0.13f;
        private readonly Vector3[] _hilt = new Vector3[Max], _tip = new Vector3[Max];
        private readonly float[] _at = new float[Max];
        private int _count;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Material _mat;
        private readonly Vector3[] _v = new Vector3[Max * 2];
        private readonly Color[] _c = new Color[Max * 2];
        private int[] _tri;

        private void Build()
        {
            _mesh = new Mesh { name = "Melee trail" };
            _mesh.MarkDynamic();
            GameObject go = new GameObject("Melee trail");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _mat = new Material(Mats.Tracer) { name = "Melee trail" };
            _mat.color = Color.white;
            _renderer.sharedMaterial = _mat;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _tri = new int[(Max - 1) * 12];
            for (int i = 0, k = 0; i < Max - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                _tri[k++] = a; _tri[k++] = b; _tri[k++] = c; _tri[k++] = c; _tri[k++] = b; _tri[k++] = d;
                _tri[k++] = a; _tri[k++] = c; _tri[k++] = b; _tri[k++] = c; _tri[k++] = d; _tri[k++] = b;
            }
        }

        private void LateUpdate()
        {
            PlayerController p = Game.Player;
            float now = Time.time;
            while (_count > 0 && now - _at[_count - 1] > Life) _count--;
            // A crystal gauntlet draws its own ribbon in the light of its family (BattleFx.Swing): the plain arc stays off for it.
            if (p != null && p.Combat != null && p.Rig != null && !p.IsDead && !p.Combat.GauntletMove && (p.Combat.SwingLive || (p.Combat.Finishing && p.Anim.AttackT > p.Anim.AttackWindup * 0.8f && p.Anim.AttackT < p.Anim.AttackWindup + p.Anim.AttackActive * 1.6f)))
            {
                Vector3 h, t;
                if (Line(p, out h, out t)) Add(h, t, now);
            }
            if (_count < 2)
            {
                if (_renderer != null && _renderer.enabled) _renderer.enabled = false;
                return;
            }
            if (_mesh == null) Build();
            Draw(p, now);
        }

        private void Add(Vector3 h, Vector3 t, float now)
        {
            if (_count > 0 && now <= _at[0]) return;
            int n = Mathf.Min(_count, Max - 1);
            for (int i = n; i > 0; i--)
            {
                _hilt[i] = _hilt[i - 1];
                _tip[i] = _tip[i - 1];
                _at[i] = _at[i - 1];
            }
            _hilt[0] = h;
            _tip[0] = t;
            _at[0] = now;
            _count = Mathf.Min(_count + 1, Max);
        }

        /// <summary>The line that cuts: the blade, or a short piece at the fist or the foot.</summary>
        private static bool Line(PlayerController p, out Vector3 h, out Vector3 t)
        {
            float radius;
            WeaponId id = p.Weapons.Current.Id;
            MeleeAnim anim = p.Anim.AttackAnim;
            bool mirror = p.Anim.AttackMirror;
            if (anim == MeleeAnim.Kick)
            {
                Transform f = p.Rig.FootR;
                h = f.position + Vector3.up * 0.1f;
                t = f.position - Vector3.up * 0.12f + f.forward * 0.12f;
                return true;
            }
            if (p.Weapons.BladeSegment04N(id, mirror, out h, out t, out radius))
            {
                h = Vector3.Lerp(h, t, 0.35f);
                return true;
            }
            Transform hand = mirror ? p.Rig.HandL : p.Rig.HandR;
            Transform held = p.Weapons.HeldModel04N;
            if (id == WeaponId.SluggerBat && held != null)
            {
                Vector3 dir = -hand.up;
                h = hand.position + dir * 0.3f;
                t = hand.position + dir * 0.85f;
                return true;
            }
            h = hand.position + Vector3.up * 0.07f;
            t = hand.position - Vector3.up * 0.07f;
            return true;
        }

        private void Draw(PlayerController p, float now)
        {
            WeaponId id = p != null && p.Weapons != null ? p.Weapons.Current.Id : WeaponId.Fists;
            Color edge = id == WeaponId.ArcGauntlets ? LookPower.Light("storm") : (id == WeaponId.VoltKatana || id == WeaponId.CrystalMaul ? LookPower.Light("void") : new Color(1f, 0.95f, 0.85f));
            bool blade = id == WeaponId.VoltKatana || id == WeaponId.CrystalMaul || id == WeaponId.Switchblade;
            float strength = blade ? 0.85f : 0.34f;
            for (int i = 0; i < Max; i++)
            {
                int s = Mathf.Min(i, _count - 1);
                float age = Mathf.Clamp01((now - _at[s]) / Life);
                float a = (1f - age) * (1f - age) * strength;
                _v[i * 2] = _hilt[s];
                _v[i * 2 + 1] = _tip[s];
                Color c = edge;
                c.a = a * 0.1f;
                _c[i * 2] = c;
                Color w = Color.Lerp(Color.white, edge, 0.25f + age * 0.75f);
                w.a = a;
                _c[i * 2 + 1] = w;
            }
            _mesh.Clear();
            _mesh.vertices = _v;
            _mesh.colors = _c;
            _mesh.triangles = _tri;
            _mesh.RecalculateBounds();
            _renderer.enabled = true;
            _renderer.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
        }
    }
}
