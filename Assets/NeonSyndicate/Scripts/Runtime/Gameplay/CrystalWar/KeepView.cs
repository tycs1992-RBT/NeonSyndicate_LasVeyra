using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// One Heartshard keep in the world, built in code: the crenellated walls, towers and gate in its family's stone, the
    /// syndicate's banners, the Heartshard on its plinth (layered glowing shards, a slowly turning core, a pulsing light,
    /// a hum with a crystal ring), the ward dome over it fed by three or four breakable pylons with glowing weak points,
    /// the shard ring, and, once claimed, a beacon and banners in Malik's colour. It only displays: every state it shows
    /// comes from the war book (Refresh), and every request goes back through the war system.
    /// </summary>
    public sealed partial class KeepView : IDisposable
    {
        public readonly KeepDefinition Definition;
        public readonly int Index;
        public readonly Vector3 Origin;
        public readonly float Yaw;
        public readonly GameObject Root;
        public readonly KeepPlan Plan;
        public readonly WarFamily Family;
        public readonly Color SyndicateColour;

        private readonly CrystalWarSystem _war;
        private readonly KeepLook _look;
        private readonly Quaternion _turn;
        private readonly List<WardPylon> _pylons = new List<WardPylon>();
        private readonly List<GameObject> _beams = new List<GameObject>();
        private readonly List<MeshRenderer> _banners = new List<MeshRenderer>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private Material _cloth, _clothMalik;
        private GameObject _dome, _heart, _rubble, _scaffold, _beacon, _ring;
        private Transform _core, _orbit;
        private Light _light, _beaconLight;
        private AudioSource _hum;
        private TextMesh _label;
        private Blip _blip;
        private Material _ringMaterial, _ringHot;
        private SphereCollider _domeCollider;
        private bool _domeWanted;
        private bool _ringLit;
        private float _phase;
        private KeepStatus _shown;

        public Vector3 Center { get { return Origin + Vector3.up * KeepGeometry.FloorTop; } }
        /// <summary>Triangles and colliders this keep built (for the log, the debug page and the sprint page).</summary>
        public int Triangles { get; private set; }
        public int Colliders { get; private set; }

        public KeepView(KeepDefinition def, int index, Vector3 origin, float yaw, CrystalWarSystem war, KeepLook look)
        {
            Definition = def;
            Index = index;
            Origin = origin;
            Yaw = yaw;
            Family = def.Family;
            _war = war;
            _look = look;
            _turn = QMath.AY(yaw);
            FactionDef faction = FactionDb.Get(def.faction);
            SyndicateColour = faction != null ? faction.Color : Color.white;
            Plan = KeepGeometry.Plan(def.pylons, def.turrets);
            Root = new GameObject("Crystal War CW1 / " + def.title);
            Root.transform.SetParent(war.transform, false);
            Root.transform.SetPositionAndRotation(origin, _turn);
            Root.SetActive(false);
            try
            {
                BuildShell();
                BuildHeart();
                BuildWard(war.PylonHealth(def));
                BuildMarks();
                Root.SetActive(true);
                Physics.SyncTransforms();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // ================================================================== points in the world

        public Vector3 World(Vector3 local) { return Origin + _turn * local; }

        /// <summary>True inside the walls (with a small margin), on the keep's own level.</summary>
        public bool InsideWalls(Vector3 p)
        {
            Vector3 l = QMath.Inverse(_turn) * (p - Origin);
            return Mathf.Abs(l.x) < KeepGeometry.Half - 0.4f && Mathf.Abs(l.z) < KeepGeometry.Half - 0.4f && Mathf.Abs(l.y) < 6f;
        }

        /// <summary>True standing in the shard ring (on the court, within the ring's radius).</summary>
        public bool InRing(Vector3 p)
        {
            return MathUtil.FlatSqrDistance(p, Origin) < KeepGeometry.RingRadius * KeepGeometry.RingRadius && Mathf.Abs(p.y - Center.y) < 2.5f;
        }

        public Vector3 GateWorld { get { return World(Plan.Gate); } }
        public float FacingYaw { get { return Yaw + 180f; } }

        // ================================================================== building

        private void BuildShell()
        {
            Material stone = KeepStone(""), trim = KeepTrim("");
            Material floor = KeepFloor(), dark = Mats.DarkMetal;
            _cloth = _look.Cloth(Family, SyndicateColour, Definition.title);
            _clothMalik = _look.Cloth(Family, KeepLook.Malik, Definition.title + " claimed");
            MeshBuilder shell = new MeshBuilder(KeepGeometry.ShellMats);
            KeepGeometry.BuildShell(shell);
            // Look Revamp: carved stones stand on the plain walls; the collision solids below stay as planned.
            shell = LookBuild.Draw(shell, stone, Root.transform, Root.transform);
            Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
            Add(parts, stone, Track(Sub(shell, KeepGeometry.Stone, "stone")), Matrix4x4.identity);
            Add(parts, trim, Track(Sub(shell, KeepGeometry.Trim, "trim")), Matrix4x4.identity);
            Add(parts, floor, Track(Sub(shell, KeepGeometry.Floor, "floor")), Matrix4x4.identity);
            Add(parts, dark, Track(Sub(shell, KeepGeometry.Dark, "dark")), Matrix4x4.identity);
            for (int i = 0; i < Plan.Kit.Count; i++)
            {
                if (Plan.Banners.Contains(i)) continue;
                KeepKitPart k = Plan.Kit[i];
                Material m = k.Role == "trim" ? trim : stone;
                Add(parts, m, _look.Kit.Model(k.Model, Settings.Graphics == GraphicsPreset.Low), Matrix4x4.TRS(k.Position, QMath.AY(k.Yaw), k.Scale));
            }
            GameObject shellGo = new GameObject("Walls, towers and gate");
            shellGo.transform.SetParent(Root.transform, false);
            List<Renderer> renderers = new List<Renderer>();
            foreach (KeyValuePair<Material, List<CombineInstance>> pair in parts) renderers.Add(Emit(shellGo.transform, pair.Key, pair.Value, true));
            LODGroup lod = shellGo.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[] { new LOD(0.01f, renderers.ToArray()) });
            lod.RecalculateBounds();
            foreach (int i in Plan.Banners)
            {
                KeepKitPart k = Plan.Kit[i];
                GameObject b = new GameObject("Banner");
                b.transform.SetParent(Root.transform, false);
                b.transform.localPosition = k.Position;
                b.transform.localRotation = QMath.AY(k.Yaw);
                b.transform.localScale = k.Scale;
                b.AddComponent<MeshFilter>().sharedMesh = _look.Kit.Model("banner", false);
                MeshRenderer r = b.AddComponent<MeshRenderer>();
                r.sharedMaterial = _cloth;
                r.shadowCastingMode = ShadowCastingMode.Off;
                _banners.Add(r);
                BannerSigil(b.transform);
                Triangles += _look.Kit.Model("banner", false).triangles.Length / 3;
            }
            foreach (KeepSolid s in Plan.Solids) Solid(Root.transform, s.Center, s.Size, s.Label);
        }

        private void BuildHeart()
        {
            _heart = new GameObject("Heartshard");
            _heart.transform.SetParent(Root.transform, false);
            MeshBuilder crystal = new MeshBuilder(1);
            KeepGeometry.BuildHeartshard(crystal, Style.Cut, Family, Definition.id.GetHashCode() & 0x7fffffff);
            Material glow = KeepLook.Crystal(Family, 1.5f);
            Renderer(_heart.transform, "Shards", Track(crystal.ToMesh("Heartshard " + Definition.id)), glow, Vector3.zero, false);
            GameObject coreGo = new GameObject("Core");
            coreGo.transform.SetParent(_heart.transform, false);
            coreGo.transform.localPosition = Vector3.up * KeepGeometry.CoreHeight;
            MeshBuilder core = new MeshBuilder(1);
            KeepGeometry.BuildCore(core, Family);
            Renderer(coreGo.transform, "Core gem", Track(core.ToMesh("Heartshard core")), KeepLook.Crystal(Family, 3f), Vector3.zero, false);
            _core = coreGo.transform;
            GameObject orbit = new GameObject("Orbit");
            orbit.transform.SetParent(_heart.transform, false);
            orbit.transform.localPosition = Vector3.up * KeepGeometry.CoreHeight;
            orbit.transform.localScale = Vector3.one * 1.6f;
            Renderer(orbit.transform, "Ring", _look.Kit.Model("ring", false), KeepTrim(" orbit"), Vector3.zero, false);
            _orbit = orbit.transform;
            GameObject lightGo = new GameObject("Heartshard light");
            lightGo.transform.SetParent(_heart.transform, false);
            lightGo.transform.localPosition = Vector3.up * (KeepGeometry.CoreHeight - 0.5f);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = KeepLook.Glow(Family);
            _light.range = 16f;
            _light.shadows = LightShadows.None;
            _light.bounceIntensity = 0f;
            _hum = lightGo.AddComponent<AudioSource>();
            _hum.clip = CrystalWarSounds.Get(CrystalWarSounds.HumFor(Family));
            _hum.loop = true;
            _hum.spatialBlend = 1f;
            _hum.rolloffMode = AudioRolloffMode.Logarithmic;
            _hum.minDistance = 5f;
            _hum.maxDistance = 70f;
            RecordedSounds.Fit(_hum);
            _hum.dopplerLevel = 0f;
            _hum.playOnAwake = false;
            if (_hum.clip != null) _hum.Play();
            _rubble = new GameObject("Shattered pieces");
            _rubble.transform.SetParent(Root.transform, false);
            MeshBuilder rubble = new MeshBuilder(1);
            KeepGeometry.BuildRubble(rubble, Index * 977 + 13);
            Renderer(_rubble.transform, "Pieces", Track(rubble.ToMesh("Heartshard pieces")), KeepLook.Crystal(Family, 0.5f), Vector3.zero, false);
            _rubble.SetActive(false);
            _scaffold = new GameObject("Rebuilding scaffold");
            _scaffold.transform.SetParent(Root.transform, false);
            MeshBuilder scaffold = new MeshBuilder(1);
            KeepGeometry.BuildScaffold(scaffold);
            Renderer(_scaffold.transform, "Scaffold", Track(scaffold.ToMesh("Keep scaffold")), Mats.DarkMetal, Vector3.zero, false);
            _scaffold.SetActive(false);
        }

        private void BuildWard(float pylonHealth)
        {
            Color glow = KeepLook.Glow(Family);
            _dome = new GameObject("Ward dome");
            _dome.transform.SetParent(Root.transform, false);
            _dome.transform.localPosition = Vector3.up * KeepGeometry.FloorTop;
            _dome.layer = Layers.World;
            MeshBuilder dome = new MeshBuilder(1);
            KeepGeometry.BuildDome(dome);
            Renderer(_dome.transform, "Veil", Track(dome.ToMesh("Ward dome")), KeepLook.Veil(glow, 0.16f), Vector3.zero, false);
            _domeCollider = _dome.AddComponent<SphereCollider>();
            _domeCollider.radius = KeepGeometry.DomeRadius;
            Colliders++;
            MeshBuilder obelisk = new MeshBuilder(3);
            KeepGeometry.BuildPylon(obelisk, Style.Pylon);
            Mesh pylonFrame = Style.Pylon == PylonShape.Obelisk ? null : Track(Sub(obelisk, 2, "pylon frame"));
            Mesh pylonStone = Track(Sub(obelisk, 0, "pylon stone")), pylonCrystal = Track(Sub(obelisk, 1, "pylon crystal"));
            MeshBuilder weak = new MeshBuilder(1);
            KeepGeometry.BuildWeakPoint(weak);
            Mesh weakMesh = Track(weak.ToMesh("Pylon weak point"));
            Material stone = KeepStone(" pylon"), frame = KeepTrim(" pylon");
            Material beam = KeepLook.Veil(glow, 0.45f);
            for (int i = 0; i < Plan.Pylons.Count; i++)
            {
                Vector3 at = Plan.Pylons[i];
                GameObject p = new GameObject("Ward pylon " + (i + 1));
                p.transform.SetParent(Root.transform, false);
                p.transform.localPosition = at;
                // The weak point faces outward, where the player comes from.
                p.transform.localRotation = QMath.AY(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg);
                p.layer = Layers.World;
                Renderer(p.transform, "Base", pylonStone, stone, Vector3.zero, true);
                Renderer(p.transform, "Obelisk", pylonCrystal, KeepLook.Crystal(Family, 1.2f), Vector3.zero, false);
                Renderer(p.transform, "Frame", pylonFrame, frame, Vector3.zero, true);
                GameObject weakGo = new GameObject("Weak point");
                weakGo.transform.SetParent(p.transform, false);
                weakGo.transform.localPosition = new Vector3(0f, KeepGeometry.WeakPointHeight, 0.34f);
                Renderer(weakGo.transform, "Glow", weakMesh, LookMats.On ? Mats.Emissive(Color.Lerp(glow, Color.white, 0.25f), 1.8f) : Mats.Emissive(Color.Lerp(glow, Color.white, 0.55f), 3.2f), Vector3.zero, false);
                Light l = weakGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = glow;
                l.range = 4.5f;
                l.shadows = LightShadows.None;
                BoxCollider box = p.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, KeepGeometry.PylonHeight * 0.5f, 0f);
                box.size = new Vector3(1.4f, KeepGeometry.PylonHeight, 1.4f);
                Colliders++;
                WardPylon pylon = p.AddComponent<WardPylon>();
                pylon.Init(i, pylonHealth, weakGo.transform, l);
                pylon.Keep = this;
                pylon.MayBreak = _war.MayBreakPylon;
                pylon.Broken = _war.OnPylonBroken;
                _pylons.Add(pylon);
                // A beam of light from the pylon's tip to the top of the dome.
                Vector3 tip = at + Vector3.up * KeepGeometry.PylonHeight, top = Vector3.up * (KeepGeometry.FloorTop + KeepGeometry.DomeRadius * 0.92f);
                Vector3 d = top - tip;
                GameObject b = Shapes.MeshObject("Ward beam", Shapes.CylinderMesh, new[] { beam }, Root.transform, false);
                b.transform.localPosition = (tip + top) * 0.5f;
                b.transform.localRotation = QMath.FromTo(Vector3.up, d.normalized);
                b.transform.localScale = new Vector3(0.12f, d.magnitude * 0.5f, 0.12f);
                _beams.Add(b);
            }
            _ring = new GameObject("Shard ring");
            _ring.transform.SetParent(Root.transform, false);
            MeshBuilder ring = new MeshBuilder(1);
            KeepGeometry.BuildRing(ring);
            _ringMaterial = KeepLook.Veil(glow, 0.5f);
            _ringHot = KeepLook.Veil(Color.Lerp(glow, Color.white, 0.4f), 0.9f);
            Renderer(_ring.transform, "Band", Track(ring.ToMesh("Shard ring")), _ringMaterial, Vector3.zero, false);
            _beacon = new GameObject("Beacon");
            _beacon.transform.SetParent(Root.transform, false);
            _beacon.transform.localPosition = Vector3.up * (KeepGeometry.CoreHeight + 1f);
            MeshBuilder beacon = new MeshBuilder(1);
            KeepGeometry.BuildBeacon(beacon, 70f);
            Renderer(_beacon.transform, "Column", Track(beacon.ToMesh("Keep beacon")), KeepLook.Veil(KeepLook.Malik, 0.4f), Vector3.zero, false);
            GameObject bl = new GameObject("Beacon light");
            bl.transform.SetParent(_beacon.transform, false);
            bl.transform.localPosition = Vector3.up * 2f;
            _beaconLight = bl.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.color = KeepLook.Malik;
            _beaconLight.range = 18f;
            _beaconLight.intensity = 2.2f;
            _beaconLight.shadows = LightShadows.None;
            _beacon.SetActive(false);
        }

        private void BuildMarks()
        {
            Interactable heart = Interactable.Create("CW1 / " + Definition.id + " / Heartshard", World(new Vector3(0f, KeepGeometry.FloorTop, -2.6f)), 2.6f,
                "The Heartshard", delegate { _war.UseHeartshard(this); }, Root.transform);
            heart.HeightTolerance = 2.2f;
            heart.Priority = 2;
            heart.Condition = delegate { return _war.HeartshardUsable(this); };
            heart.DynamicPrompt = delegate { return _war.HeartshardPrompt(this); };
            GameObject label = new GameObject("Keep sign");
            label.transform.SetParent(Root.transform, false);
            label.transform.localPosition = new Vector3(0f, KeepGeometry.GateTowerHeight + 1.6f, -KeepGeometry.Half);
            _label = label.AddComponent<TextMesh>();
            _label.font = Mats.UIFont;
            _label.fontSize = 48;
            _label.characterSize = 0.09f;
            _label.anchor = TextAnchor.MiddleCenter;
            _label.alignment = TextAlignment.Center;
            MeshRenderer lr = label.GetComponent<MeshRenderer>();
            if (_label.font != null) lr.sharedMaterial = LookMats.Text(_label.font);
            LookPlate.Letters(_label);
            _blip = Blip.Add(BlipKind.Activity, Root.transform, Origin, SyndicateColour, "H", Definition.title, false);
            BuildGateSigil();
        }

        // ================================================================== state

        /// <summary>Shows what the book says: the ward, the pylons, the Heartshard, ruins, scaffold, beacon and banners.</summary>
        public void Refresh(KeepStatus s)
        {
            if (Root == null || s == null) return;
            _shown = s;
            bool wardUp = s.WardUp;
            bool whole = s.State != SiegeState.Shattered && s.State != SiegeState.Rebuilding;
            bool claimed = s.State == SiegeState.Claimed;
            if (_dome != null) _dome.SetActive(wardUp);
            // The dome's collider only closes once nobody is inside it (see Tick), so a ward that returns never traps the player.
            _domeWanted = wardUp;
            for (int i = 0; i < _pylons.Count; i++)
            {
                bool down = !wardUp || s.PylonDown(i);
                _pylons[i].SetDown(down);
                Transform t = _pylons[i].transform;
                for (int c = 0; c < t.childCount; c++) if (t.GetChild(c).name != "Base") t.GetChild(c).gameObject.SetActive(!down);
                // A broken pylon leaves only its stone base standing, so its collider shrinks to the base.
                BoxCollider col = _pylons[i].GetComponent<BoxCollider>();
                if (col != null)
                {
                    float height = down ? 0.82f : KeepGeometry.PylonHeight;
                    col.center = new Vector3(0f, height * 0.5f, 0f);
                    col.size = new Vector3(down ? 1.6f : 1.4f, height, down ? 1.6f : 1.4f);
                }
                if (i < _beams.Count) _beams[i].SetActive(!down && wardUp);
            }
            if (_heart != null) _heart.SetActive(whole);
            if (_rubble != null) _rubble.SetActive(!whole);
            if (_scaffold != null) _scaffold.SetActive(s.State == SiegeState.Rebuilding);
            if (_beacon != null) _beacon.SetActive(claimed);
            if (_ring != null) _ring.SetActive(whole && !claimed);
            foreach (MeshRenderer b in _banners) if (b != null) b.sharedMaterial = claimed ? _clothMalik : _cloth;
            ShowSigils(claimed);
            if (_blip != null)
            {
                _blip.Color = claimed ? KeepLook.Malik : SyndicateColour;
                _blip.Size = claimed ? 1.35f : 1.1f;
                _blip.Flash = s.Active || s.AttackRunning;
                _blip.Label = Definition.title + " (" + StateWords(s) + ")";
            }
        }

        public static string StateWords(KeepStatus s)
        {
            switch (s.State)
            {
                case SiegeState.Dormant: return "Heartshard keep, ward up";
                case SiegeState.Alerted: return s.Suspended ? "siege paused, ward returns soon" : "under siege: break the pylons";
                case SiegeState.WardDown: return s.Suspended ? "siege paused" : "ward down: stand in the shard ring";
                case SiegeState.Siphoning: return s.SiphonFull ? "siphon full: choose Claim or Shatter" : (s.Suspended ? "siphon paused" : "siphoning");
                case SiegeState.Claimed: return s.AttackRunning ? "under attack: hold it" : "yours: tribute";
                case SiegeState.Shattered: return "shattered";
                default: return "rebuilding";
            }
        }

        /// <summary>Every frame: the core turns, the light and hum breathe, the ring glows when the player stands in it.</summary>
        public void Tick(float dt, Transform viewer, Vector3 player, bool visible)
        {
            if (Root == null) return;
            if (Root.activeSelf != visible) Root.SetActive(visible);
            if (_blip != null) _blip.Visible = visible;
            if (!visible) return;
            if (_domeCollider != null)
            {
                float clear = KeepGeometry.DomeRadius + 0.8f;
                bool inside = (player - Center).sqrMagnitude < clear * clear;
                bool solid = _domeWanted && !inside;
                if (_domeCollider.enabled != solid) _domeCollider.enabled = solid;
            }
            _phase += dt;
            if (_core != null) _core.localRotation = QMath.AY(_phase * 24f) * QMath.AX(Mathf.Sin(_phase * 0.6f) * 12f);
            if (_orbit != null) _orbit.localRotation = QMath.AY(-_phase * 14f) * QMath.AZ(18f);
            bool siphoning = _shown != null && _shown.State == SiegeState.Siphoning && !_shown.SiphonFull;
            float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0.5f;
            if (_light != null)
            {
                float pulse = 0.7f + 0.3f * Mathf.Sin(_phase * (siphoning ? 6f : 1.8f));
                _light.intensity = (1.2f + 1.6f * night) * pulse * (siphoning ? 1.6f : 1f);
                _light.enabled = Settings.Graphics != GraphicsPreset.Low || MathUtil.FlatSqrDistance(player, Origin) < 60f * 60f;
            }
            if (_hum != null)
            {
                _hum.volume = 0.55f * Settings.SfxVolume * RecordedSounds.LevelOf(_hum.clip);
                _hum.pitch = siphoning ? 1.12f : 1f;
            }
            bool inRing = InRing(player);
            if (inRing != _ringLit && _ring != null)
            {
                _ringLit = inRing;
                MeshRenderer r = _ring.GetComponentInChildren<MeshRenderer>();
                if (r != null) r.sharedMaterial = inRing ? _ringHot : _ringMaterial;
            }
            if (_label != null && viewer != null)
            {
                bool near = (viewer.position - _label.transform.position).sqrMagnitude < 70f * 70f;
                if (_label.gameObject.activeSelf != near) _label.gameObject.SetActive(near);
                if (near)
                {
                    _label.text = Definition.title.ToUpperInvariant() + "\n" + (_shown != null ? StateWords(_shown).ToUpperInvariant() : "");
                    _label.color = _shown != null && _shown.State == SiegeState.Claimed ? KeepLook.Malik : SyndicateColour;
                    _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - viewer.position);
                }
            }
        }

        public WardPylon Pylon(int i) { return i >= 0 && i < _pylons.Count ? _pylons[i] : null; }
        public int PylonCount { get { return _pylons.Count; } }

        // ================================================================== helpers

        /// <summary>Owns a mesh this keep made (destroyed with the keep); triangles are counted where they are drawn.</summary>
        private Mesh Track(Mesh m)
        {
            if (m != null) _meshes.Add(m);
            return m;
        }

        private static Mesh Sub(MeshBuilder b, int sub, string name)
        {
            MeshBuilder one = new MeshBuilder(1);
            IReadOnlyList<int> t = b.Triangles(sub);
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 n = b.Normals[t[i]];
                one.Triangle(0, b.Vertices[t[i]], b.Vertices[t[i + 1]], b.Vertices[t[i + 2]], n, b.UVs[t[i]], b.UVs[t[i + 1]], b.UVs[t[i + 2]]);
            }
            return one.ToMesh("Keep " + name);
        }

        private static void Add(Dictionary<Material, List<CombineInstance>> map, Material m, Mesh mesh, Matrix4x4 trs)
        {
            if (m == null || mesh == null || mesh.vertexCount == 0) return;
            List<CombineInstance> list;
            if (!map.TryGetValue(m, out list)) { list = new List<CombineInstance>(); map.Add(m, list); }
            list.Add(new CombineInstance { mesh = mesh, transform = trs });
        }

        private Renderer Emit(Transform parent, Material m, List<CombineInstance> parts, bool shadows)
        {
            GameObject go = new GameObject("Batch " + m.name);
            go.transform.SetParent(parent, false);
            Mesh mesh = new Mesh { name = "Keep batch " + m.name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            OwnedMeshes.Track(go, mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows && Settings.Graphics >= GraphicsPreset.High ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            Triangles += mesh.triangles.Length / 3;
            return r;
        }

        private void Renderer(Transform parent, string name, Mesh mesh, Material m, Vector3 at, bool shadows)
        {
            if (mesh == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows && Settings.Graphics >= GraphicsPreset.High ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            Triangles += mesh.triangles.Length / 3;
        }

        private void Solid(Transform parent, Vector3 center, Vector3 size, string label)
        {
            GameObject c = new GameObject("Solid / " + label);
            c.transform.SetParent(parent, false);
            c.transform.localPosition = center;
            c.layer = Layers.World;
            c.AddComponent<BoxCollider>().size = size;
            Colliders++;
        }

        public void Dispose()
        {
            if (_blip != null) { Blip.Remove(_blip); _blip = null; }
            if (Root != null) { Root.SetActive(false); UnityEngine.Object.Destroy(Root); }
            foreach (Mesh m in _meshes) if (m != null) UnityEngine.Object.Destroy(m);
            _meshes.Clear();
        }
    }
}
