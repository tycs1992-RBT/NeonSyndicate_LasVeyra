using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The sign of a hidden place in the sky (PlaceSignRules has the numbers): one slowly turning object, its crystals and
    /// its stones each joined into one mesh, with a far light in every crystal at night. When the Artifact of the place is
    /// taken the sign stands still and its lights are out. Over the Veilwell the tower of the Veil shows as a mirage.
    /// </summary>
    internal sealed class PlaceSign : MonoBehaviour
    {
        private static readonly string[] Names = { "ember", "storm", "void", "glass" };

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private PlaceSite _site;
        private Quaternion _straight;
        private MeshRenderer _stars, _mirage;
        private Material _mirageMat, _stone;
        private float _turned;

        /// <summary>Builds the sign of a place under this parent, or returns null when it has none or the parts are missing.</summary>
        internal static PlaceSign Make(PlaceSite site, Transform parent)
        {
            if (site == null || !LookMats.On) return null;
            List<SignPiece> pieces = PlaceSignRules.Pieces(site.Id);
            if (pieces.Count == 0) return null;
            GameObject go = new GameObject("Sign of " + site.Name);
            try
            {
                go.transform.SetParent(parent, true);
                PlaceSign sign = go.AddComponent<PlaceSign>();
                sign.Build(site, pieces);
                return sign;
            }
            catch (System.Exception e)
            {
                Log.Exception("The sign of " + site.Name, e);
                Destroy(go);
                return null;
            }
        }

        /// <summary>Shown under the open sky, hidden from rooms and from the deep.</summary>
        internal void Show(bool on)
        {
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        private void Build(PlaceSite site, List<SignPiece> pieces)
        {
            _site = site;
            _straight = Quaternion.Euler(0f, site.Yaw, 0f);
            transform.SetPositionAndRotation(PlacePlanner.ToWorld(site.Origin, site.Yaw, PlaceSignRules.Axis(site.Id)), _straight);
            List<LookFarLights.Star> stars = new List<LookFarLights.Star>();
            for (int f = -1; f < Names.Length; f++)
            {
                // Crystals of their own, few and large: the crowns of the towers have so many small faces that a sign made of
                // them looked like crumpled foil from half a kilometre away.
                LookPart part = LookKit.Get(f < 0 ? "place_tide_stone" : LookKit.Has("sign_" + Names[f]) ? "sign_" + Names[f] : "crown_" + Names[f]);
                if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) continue;
                List<CombineInstance> all = new List<CombineInstance>();
                for (int i = 0; i < pieces.Count; i++)
                {
                    SignPiece p = pieces[i];
                    if (p.Family != f) continue;
                    Quaternion turn = Quaternion.AngleAxis(p.Yaw, Vector3.up) * Quaternion.AngleAxis(p.Lean, Vector3.right);
                    Matrix4x4 m = Matrix4x4.TRS(p.At, turn, Vector3.one * p.Tall);
                    for (int s = 0; s < part.Levels[0].subMeshCount; s++) all.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = s, transform = m });
                    if (f >= 0) stars.Add(new LookFarLights.Star { At = m.MultiplyPoint3x4(new Vector3(0f, 0.45f, 0f)), Size = Mathf.Clamp(p.Tall * 0.17f, 0.9f, 2.6f), Tone = LookFarLightRules.Of((WarFamily)f) });
                }
                if (all.Count == 0) continue;
                Mesh mesh = LookJoin.Pieces("Sign " + site.Name + " " + f, all, f >= 0);
                _meshes.Add(mesh);
                Material mat = f < 0 ? Stone() : LookFarLights.SignSkin(Names[f]);
                Hang(f < 0 ? "Stones" : "Crystals " + Names[f], mesh, mat);
            }
            if (stars.Count > 0 && LookFarLights.Paint != null)
            {
                Mesh lights = LookFarLights.MeshOf("Sign lights", stars);
                _meshes.Add(lights);
                _stars = Hang("Lights", lights, LookFarLights.Paint);
                _stars.enabled = false;
            }
            if (site.Id == PlaceId.Well) Mirage();
        }

        /// <summary>The black stone of the pit the stones rise from.</summary>
        private Material Stone()
        {
            LookRow row = new LookRow { Map = "RockDry", Tile = 2.2f, Desat = 1f, Bump = 1.2f, Smooth = 0.95f, SmoothAdd = 0.08f, Grime = 0.3f };
            _stone = new Material(LookMats.Make("Sign basalt", row, LookMats.TintTo(row, new Color(0.075f, 0.070f, 0.090f)))) { name = "Sign stone" };
            if (_stone.HasProperty("_Kit")) _stone.SetFloat("_Kit", 1f);
            return _stone;
        }

        private MeshRenderer Hang(string name, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        private void Mirage()
        {
            LookPart tower = LookKit.Get("place_well_tower");
            _mirageMat = BattleFx.GhostPaint("Well mirage");
            if (tower == null || _mirageMat == null || tower.Levels == null || tower.Levels.Length == 0) return;
            Mesh whole = tower.Levels[tower.Levels.Length - 1];
            List<CombineInstance> all = new List<CombineInstance>();
            // The part stands in the frame of the place; the sign has its foot on the axis of the tower.
            Matrix4x4 back = Matrix4x4.Translate(-PlaceSignRules.Axis(PlaceId.Well));
            for (int s = 0; s < whole.subMeshCount; s++) all.Add(new CombineInstance { mesh = whole, subMeshIndex = s, transform = back });
            Mesh mesh = LookJoin.Pieces("Sign mirage", all);
            _meshes.Add(mesh);
            _mirage = Hang("Mirage", mesh, _mirageMat);
            _mirageMat.SetColor("_Tint", BattleFx.GhostEdge(WarFamily.Void));
            _mirageMat.SetFloat("_Inside", 0.22f);
            _mirageMat.SetFloat("_Rim", 1.7f);
            _mirage.enabled = false;
        }

        private void Update()
        {
            bool done = _site.Done;
            if (!done)
            {
                _turned = Mathf.Repeat(_turned + PlaceSignRules.Turn(_site.Id) * Time.deltaTime, 360f);
                transform.rotation = _straight * Quaternion.AngleAxis(_turned, Vector3.up);
            }
            if (_stars != null)
            {
                bool lit = !done && LookFarLights.Shining;
                if (_stars.enabled != lit) _stars.enabled = lit;
            }
            if (_mirage == null) return;
            // The tower does not turn with its crown.
            _mirage.transform.rotation = _straight;
            Camera cam = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam : Camera.main;
            float veil = Game.Inner != null ? Game.Inner.Blend : 0f;
            float fade = cam == null ? 0f : PlaceSignRules.Mirage(MathUtil.FlatDistance(cam.transform.position, transform.position), Time.time, veil);
            bool on = fade > 0.01f;
            if (_mirage.enabled != on) _mirage.enabled = on;
            if (on) _mirageMat.SetFloat("_Fade", fade);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Count; i++) if (_meshes[i] != null) Destroy(_meshes[i]);
            _meshes.Clear();
            if (_mirageMat != null) Destroy(_mirageMat);
            if (_stone != null) Destroy(_stone);
        }
    }
}
