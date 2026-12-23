using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// A keep's own look on top of the shared castle: stone and trim in the keep's tints, its pylon frames, and its sigil,
    /// small on every banner and large and glowing over the gate. A claimed keep's banners lose the syndicate's sign and
    /// the one over the gate glows in Malik's colour.
    /// </summary>
    public sealed partial class KeepView
    {
        /// <summary>Size of the sigil over the gate and on a banner (half its width in metres).</summary>
        public const float GateSigilSize = 1.25f, BannerSigilSize = 0.36f;

        private KeepStyle _style;
        private Mesh _sigilMesh;
        private Material _sigilGlow;
        private MeshRenderer _gateSigil;
        private readonly System.Collections.Generic.List<GameObject> _bannerSigils = new System.Collections.Generic.List<GameObject>();

        /// <summary>The look of this keep.</summary>
        public KeepStyle Style { get { return _style ?? (_style = KeepStyle.For(Definition.id, Family)); } }

        private Material KeepStone(string part) { return _look.Surface(Family, "stone", Style.Stone, Definition.title + part + " stone"); }
        private Material KeepTrim(string part) { return _look.Surface(Family, "trim", Style.Trim, Definition.title + part + " trim"); }
        private Material KeepFloor() { return _look.Surface(Family, "stone", Style.Floor, Definition.title + " flagstones"); }

        private Mesh SigilMesh()
        {
            if (_sigilMesh != null) return _sigilMesh;
            MeshBuilder m = new MeshBuilder(1);
            KeepGeometry.BuildSigil(m, Style.Sigil);
            _sigilMesh = Track(m.ToMesh("Sigil " + Style.Sigil));
            _sigilGlow = KeepLook.Crystal(Family, 1.7f);
            return _sigilMesh;
        }

        private MeshRenderer Sigil(Transform parent, string name, Vector3 at, float size, float depth)
        {
            Mesh mesh = SigilMesh();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(size, size, depth);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _sigilGlow;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Triangles += mesh.triangles.Length / 3;
            return r;
        }

        /// <summary>The syndicate's sign on one banner, a hand's breadth in front of the cloth on both sides.</summary>
        private void BannerSigil(Transform banner)
        {
            if (!LookMats.On) return;
            _bannerSigils.Add(Sigil(banner, "Sigil", new Vector3(0f, -0.78f, 0f), BannerSigilSize, 0.75f).gameObject);
        }

        /// <summary>The large sign on the lintel between the gate towers, seen from the street and from the court.</summary>
        private void BuildGateSigil()
        {
            if (!LookMats.On) return;
            _gateSigil = Sigil(Root.transform, "Gate sigil", new Vector3(0f, KeepGeometry.WallHeight + 1.35f + GateSigilSize, -KeepGeometry.Half), GateSigilSize, 1f);
        }

        private void ShowSigils(bool claimed)
        {
            for (int i = 0; i < _bannerSigils.Count; i++) if (_bannerSigils[i] != null) _bannerSigils[i].SetActive(!claimed);
            if (_gateSigil != null) _gateSigil.sharedMaterial = claimed ? Mats.Emissive(KeepLook.Malik, 1.7f) : _sigilGlow;
        }
    }
}
