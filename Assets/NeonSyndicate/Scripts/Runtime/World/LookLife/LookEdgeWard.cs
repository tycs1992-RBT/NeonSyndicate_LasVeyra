using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The end of the world can be seen: near the border of the map pointed scales of crystal grow in the air before the player,
    /// in the light of the land they stand in, and sink again when they turn away. A touch rings through them. Two sheets (one
    /// for the walls in the west and east, one for south and north) glide along; nothing is drawn away from the border.
    /// The wall itself is the old collider of CityBuilder.
    /// </summary>
    public sealed class LookEdgeWard : MonoBehaviour
    {
        private static readonly int AtId = Shader.PropertyToID("_At"), ShowId = Shader.PropertyToID("_Show"), TouchId = Shader.PropertyToID("_Touch"), ColorId = Shader.PropertyToID("_BaseColor");
        private static LookEdgeWard _live;

        private readonly Transform[] _sheet = new Transform[2];
        private readonly MeshRenderer[] _skin = new MeshRenderer[2];
        private readonly Material[] _mat = new Material[2];
        private readonly float[] _show = new float[2], _touch = { 9f, 9f };
        private float _quiet;
        private bool _told;

        public static void ResetStatics() { _live = null; }

        /// <summary>What it shows now (debug).</summary>
        public static string DebugRow() { return _live == null ? "no edge ward" : "west or east " + _live._show[0].ToString("0.00") + ", south or north " + _live._show[1].ToString("0.00"); }

        public void Init()
        {
            Shader s = LookMats.On ? Resources.Load<Shader>("Look/Shaders/LookEdge") : null;
            if (s == null || !s.isSupported) { enabled = false; return; }
            _live = this;
            Mesh quad = Quad();
            for (int i = 0; i < 2; i++)
            {
                GameObject go = new GameObject(i == 0 ? "Edge ward west and east" : "Edge ward south and north");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                _mat[i] = new Material(s) { name = "Edge ward " + i };
                _mat[i].SetFloat("_Half", CityLayout.MapHalf);
                _skin[i] = go.AddComponent<MeshRenderer>();
                _skin[i].sharedMaterial = _mat[i];
                _skin[i].shadowCastingMode = ShadowCastingMode.Off;
                _skin[i].receiveShadows = false;
                _skin[i].lightProbeUsage = LightProbeUsage.Off;
                _skin[i].reflectionProbeUsage = ReflectionProbeUsage.Off;
                _skin[i].enabled = false;
                _sheet[i] = go.transform;
            }
        }

        private Mesh Quad()
        {
            Mesh m = new Mesh { name = "Edge ward sheet" };
            m.SetVertices(new[] { new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            return OwnedMeshes.Track(gameObject, m);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < 2; i++) if (_mat[i] != null) Destroy(_mat[i]);
            if (_live == this) _live = null;
        }

        private void LateUpdate()
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            Vector3 at = p.InVehicle ? p.CurrentVehicle.transform.position : p.transform.position, speed = p.Velocity;
            bool here = Game.State != GameState.Title && at.y > EdgeWardRules.Lowest && at.y < EdgeWardRules.Highest;
            at.y += 1f;
            float dt = Time.deltaTime;
            _quiet -= dt;
            for (int i = 0; i < 2; i++)
            {
                float distance;
                Vector3 wall = EdgeWardRules.Nearest(at, CityLayout.MapHalf, i, out distance);
                float towards = EdgeWardRules.Towards(at, speed, i), want = here ? EdgeWardRules.Show(distance, towards) : 0f;
                if (want <= 0f && _show[i] <= 0f) continue;
                // It grows faster than it sinks.
                _show[i] = Mathf.MoveTowards(_show[i], want, dt * (want > _show[i] ? 1.9f : 0.8f));
                bool on = _show[i] > 0.01f;
                if (_skin[i].enabled != on) _skin[i].enabled = on;
                if (!on) continue;
                WarFamily f = Game.Inner != null && Game.Inner.IsInner ? WarFamily.Void : LandmarkRules.FamilyAt(at.x, at.z);
                float radius = EdgeWardRules.Radius(_show[i]);
                // A hand before the collider, so that it never lies in the skin of whoever leans on it.
                wall -= (i == 0 ? Vector3.right * Mathf.Sign(at.x) : Vector3.forward * Mathf.Sign(at.z)) * 0.06f;
                _sheet[i].SetPositionAndRotation(wall, i == 0 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
                _sheet[i].localScale = new Vector3(radius * 1.7f, radius * 1.9f, 1f);
                _touch[i] += dt;
                if (towards > 2.5f && distance < (p.InVehicle ? 3.2f : 0.9f) + towards * 0.05f && _touch[i] > 0.7f)
                {
                    _touch[i] = 0f;
                    BattleSounds.Play(BattleSounds.Clip.WardHit, f, wall, 0.5f, 0.8f);
                }
                else if (_quiet <= 0f && want > 0.35f)
                {
                    _quiet = 14f;
                    BattleSounds.Play(BattleSounds.Clip.WardUp, f, wall, 0.4f, 0.7f);
                }
                if (!_told && distance < 8f && Game.State == GameState.Playing && Game.Hud != null)
                {
                    _told = true;
                    Game.Hud.Notify("The old ward. The world ends here.", 3.5f);
                }
                _mat[i].SetVector(AtId, new Vector4(wall.x, wall.y, wall.z, radius));
                _mat[i].SetFloat(ShowId, _show[i]);
                _mat[i].SetFloat(TouchId, _touch[i]);
                _mat[i].SetColor(ColorId, BattleFx.Tint(f));
            }
        }
    }
}
