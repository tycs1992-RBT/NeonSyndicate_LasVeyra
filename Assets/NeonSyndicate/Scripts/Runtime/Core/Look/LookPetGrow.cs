using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, sprint F4: what makes the three pets feel alive from the outside, without touching their bones or their
    /// pose solver. Every pet body gets a small helper (LookPetDress) that shows the crystal its heart has grown (level 1
    /// to 5), turns the head toward the hero or an enemy now and then, lays a soft shadow under the body, and lets small
    /// arcs jump between Skein's wing tips. Nothing here is saved.
    /// </summary>
    public static class LookPetGrow
    {
        /// <summary>The most the head turns away from its pose, in degrees.</summary>
        public const float MostTurn = 26f;

        private static LookPetGrowRunner _runner;
        private static Material _shadow;
        private static Mesh _quad;
        private static bool _warned;
        private static readonly List<CompanionController> RowPets = new List<CompanionController>();

        public static void ResetStatics()
        {
            _runner = null;
            _shadow = null;
            _quad = null;
            _warned = false;
            RowPets.Clear();
        }

        /// <summary>Called when a pet body is given its material: makes sure the watcher runs that dresses new pet bodies.</summary>
        internal static void Wake()
        {
            if (_runner != null || !Application.isPlaying) return;
            try
            {
                GameObject go = new GameObject("Look pets");
                go.hideFlags = HideFlags.DontSave;
                _runner = go.AddComponent<LookPetGrowRunner>();
            }
            catch (Exception e)
            {
                if (!_warned) Log.Exception("Look pets", e);
                _warned = true;
            }
        }

        /// <summary>The helper of a pet body (made when it has none). Null for a body that is no sculpted pet.</summary>
        public static LookPetDress Dress(CompanionController pet)
        {
            if (pet == null || pet.Rig == null || pet.Rig.Renderer == null) return null;
            Mesh mesh = pet.Rig.Renderer.sharedMesh;
            if (mesh == null || mesh.name == null || !mesh.name.StartsWith("Look ", StringComparison.Ordinal)) return null;
            LookPetDress d = pet.GetComponent<LookPetDress>();
            if (d == null)
            {
                d = pet.gameObject.AddComponent<LookPetDress>();
                d.Begin(pet);
            }
            return d;
        }

        /// <summary>The heart level (1 to 5) a pet body shows: the level of the heart the active pet wears, 1 for every other body.</summary>
        public static int LevelOf(CompanionController pet)
        {
            BondSystem bonds = Game.Bonds;
            if (bonds == null || pet == null) return 1;
            CompanionRecord r = bonds.Active;
            if (r == null || r.Uid != pet.Uid) return 1;
            return Mathf.Clamp(BondSystem.HeartLevelOf(BondSystem.HeartOf(r)), 1, 5);
        }

        /// <summary>How many crystal steps a level shows beyond the plain body (pure, tested): 0 at level 1, 4 at level 5.</summary>
        public static int Steps(int level) { return Mathf.Clamp(level, 1, 5) - 1; }

        /// <summary>
        /// How far the head may turn toward a point (pure, tested): the angle in degrees, 0 when the point is behind the head
        /// (over 100 degrees off) or too near to aim at, never more than MostTurn, scaled by the weight of the glance (0 to 1).
        /// </summary>
        public static float Turn(float angleOff, float distance, float weight)
        {
            if (distance < 0.35f || angleOff > 100f || angleOff <= 0f) return 0f;
            return Mathf.Min(angleOff, MostTurn) * Mathf.Clamp01(weight);
        }

        /// <summary>How dark the shadow under a body is (pure, tested): full on the ground, gone three metres up.</summary>
        public static float ShadowShare(float height) { return 0.42f * Mathf.Clamp01(1f - Mathf.Max(0f, height) / 3f); }

        internal static Material ShadowMat
        {
            get
            {
                if (_shadow == null) _shadow = Mats.SpriteMat("Pet contact shadow", Color.white, Tex.SoftDot());
                return _shadow;
            }
        }

        /// <summary>A flat square that looks up, one metre wide, with the colour in its corners.</summary>
        internal static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh { name = "Pet shadow" };
                _quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
                _quad.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
                _quad.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                _quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                return _quad;
            }
        }

        /// <summary>The debug row behind LookBeast.DebugRow: Glint, Hob and Skein before the camera with heart levels 1, 3 and 5.</summary>
        internal static void Row()
        {
            if (RowPets.Count > 0)
            {
                for (int i = 0; i < RowPets.Count; i++) if (RowPets[i] != null) UnityEngine.Object.Destroy(RowPets[i].gameObject);
                RowPets.Clear();
                return;
            }
            Camera cam = Game.Cam != null ? Game.Cam.Cam : Camera.main;
            if (cam == null) return;
            Vector3 ahead = cam.transform.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            ahead.Normalize();
            Vector3 side = new Vector3(ahead.z, 0f, -ahead.x);
            string[] kinds = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer };
            int[] levels = { 1, 3, 5 };
            float yaw = Mathf.Atan2(-ahead.x, -ahead.z) * Mathf.Rad2Deg + 35f;
            for (int i = 0; i < kinds.Length; i++)
            {
                try
                {
                    CompanionProfile profile = CompanionArchetypes.Get(kinds[i]);
                    CreatureBody body = CompanionBodyFactory.BuildNow(kinds[i], 7 + i, 1, "", CompanionLooks.DetailFor(kinds[i], GraphicsPreset.High));
                    if (profile == null || body == null) continue;
                    Vector3 at = cam.transform.position + ahead * 3.2f + side * ((i - 1) * 1.9f);
                    RaycastHit hit;
                    if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at = hit.point;
                    CompanionController pet = CompanionController.Create(body, profile, at, yaw, null);
                    if (pet == null) continue;
                    pet.Mode = CompanionMode.Wait;
                    pet.Uid = -900 - i;
                    LookPetDress d = Dress(pet);
                    if (d != null) d.Forced = levels[i];
                    RowPets.Add(pet);
                }
                catch (Exception e) { Log.Exception("Look pets row " + kinds[i], e); }
            }
        }
    }

    /// <summary>Finds new pet bodies twice a second and gives each its helper.</summary>
    public sealed class LookPetGrowRunner : MonoBehaviour
    {
        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            if (!LookMats.On) return;
            CompanionController[] pets = FindObjectsByType<CompanionController>(FindObjectsSortMode.None);
            for (int i = 0; i < pets.Length; i++) if (pets[i] != null && pets[i].GetComponent<LookPetDress>() == null) LookPetGrow.Dress(pets[i]);
        }
    }

    /// <summary>
    /// One pet body's helper. It runs late in the frame, after the pose solver has set the bones, so the small turn of the
    /// head lies on top of the pose and never builds up.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public sealed class LookPetDress : MonoBehaviour
    {
        /// <summary>Debug: a heart level to show whatever the heart says (0: follow the heart).</summary>
        public int Forced;
        /// <summary>The level shown now (0 until the first look).</summary>
        public int Level { get; private set; }

        private CompanionController _pet;
        private Transform _head, _tipL, _tipR, _shadow;
        private MeshRenderer _shadowPaint;
        private MaterialPropertyBlock _block;
        private Quaternion _set;
        private bool _hasSet, _storm, _broken;
        private float _levelClock, _glance, _glanceLeft, _nextGlance, _nextArc, _shade = -1f;
        private Vector3 _lookAt;
        private static readonly int ColorId = Shader.PropertyToID("_Color"), BaseColorId = Shader.PropertyToID("_BaseColor");

        internal void Begin(CompanionController pet)
        {
            _pet = pet;
            CreatureRig rig = pet.Rig;
            IList<string> names = rig.Body != null && rig.Body.Skeleton != null ? rig.Body.Skeleton.Names : null;
            if (names != null && rig.Bones != null)
            {
                _head = Bone(rig, names, "Head");
                _tipL = Bone(rig, names, "WingFinger1.L");
                _tipR = Bone(rig, names, "WingFinger1.R");
            }
            _storm = pet.Archetype == BondIds.StormSkimmer;
            if (_storm) LookPetArcs.Home(rig.MouthPoint != null ? rig.MouthPoint : _head);
            _nextGlance = Time.time + UnityEngine.Random.Range(1.5f, 4f);
            _nextArc = Time.time + UnityEngine.Random.Range(1f, 3f);
        }

        private static Transform Bone(CreatureRig rig, IList<string> names, string name)
        {
            int i = names.IndexOf(name);
            return i >= 0 && i < rig.Bones.Length ? rig.Bones[i] : null;
        }

        private void LateUpdate()
        {
            if (_broken || _pet == null || _pet.Rig == null) return;
            try
            {
                bool shown = !_pet.Hidden && _pet.Rig.Renderer != null && _pet.Rig.Renderer.enabled;
                Grow();
                Shadow(shown);
                if (!shown) return;
                Glance();
                if (_storm && _tipL != null && _tipR != null && Time.time >= _nextArc)
                {
                    _nextArc = Time.time + UnityEngine.Random.Range(2.5f, 5f);
                    if (!BattleFx.Calm) LookPetArcs.Between(_tipL, _tipR, UnityEngine.Random.Range(0.25f, 0.4f), 0.5f);
                }
            }
            catch (Exception e)
            {
                _broken = true;
                Log.Exception("Look pet dress", e);
            }
        }

        /// <summary>The crystal of the heart: one visible step for each level, with a short glow when it grows.</summary>
        private void Grow()
        {
            _levelClock -= Time.unscaledDeltaTime;
            if (_levelClock > 0f) return;
            _levelClock = 0.5f;
            // Skein tells the arcs where his mouth is, again and again: another Skein at home may have left meanwhile.
            if (_storm && !_pet.Hidden && LookPetGrow.LevelOf(_pet) > 0 && Game.Bonds != null && Game.Bonds.Active != null && Game.Bonds.Active.Uid == _pet.Uid) LookPetArcs.Home(_pet.Rig.MouthPoint != null ? _pet.Rig.MouthPoint : _head);
            int want = Forced > 0 ? Mathf.Clamp(Forced, 1, 5) : LookPetGrow.LevelOf(_pet);
            if (want == Level || _pet.Rig.Renderer == null) return;
            bool grew = Level > 0 && want > Level;
            if (!LookBeast.Grow(_pet.Rig.Renderer.sharedMesh, want)) { Level = want; return; }
            Level = want;
            if (grew) _pet.Glow(1.6f);
        }

        /// <summary>Now and then the pet looks at the hero, in a fight at the nearest enemy: a small turn of the head bone on top of the pose.</summary>
        private void Glance()
        {
            if (_head == null) return;
            float dt = Time.deltaTime;
            PlayerController pl = Game.Player;
            if (_glanceLeft <= 0f && Time.time >= _nextGlance && pl != null)
            {
                _glanceLeft = UnityEngine.Random.Range(1.2f, 2.4f);
                _nextGlance = Time.time + _glanceLeft + UnityEngine.Random.Range(2.5f, 6f);
                CharacterBase foe = CombatDirector.InCombat ? LootCombat.NearestFoe(_head.position, 14f, pl.gameObject, null, null) : null;
                _lookAt = foe != null ? foe.ChestPosition : pl.ChestPosition + Vector3.up * 0.45f;
            }
            _glanceLeft -= dt;
            _glance = Mathf.MoveTowards(_glance, _glanceLeft > 0f ? 1f : 0f, dt * 3.5f);
            if (_glance <= 0.001f) { _hasSet = false; return; }
            // The pose solver writes the head every frame it runs. When it did not run, our own turn is still there: leave it.
            if (_hasSet && _head.localRotation == _set) return;
            Vector3 to = _lookAt - _head.position;
            float far = to.magnitude;
            Vector3 nose = _head.rotation * Vector3.forward;
            float off = far > 0.001f ? Vector3.Angle(nose, to) : 0f;
            float turn = LookPetGrow.Turn(off, far, _glance * _glance * (3f - 2f * _glance));
            if (turn <= 0f) { _hasSet = false; return; }
            _head.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(nose, to), turn) * _head.rotation;
            _set = _head.localRotation;
            _hasSet = true;
        }

        /// <summary>A soft dark spot on the ground under the body; it fades as the pet rises.</summary>
        private void Shadow(bool shown)
        {
            if (!shown)
            {
                if (_shadow != null && _shadow.gameObject.activeSelf) _shadow.gameObject.SetActive(false);
                return;
            }
            Vector3 from = _pet.ChestPosition;
            RaycastHit hit;
            bool ground = Physics.Raycast(from + Vector3.up * 0.1f, Vector3.down, out hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == null;
            float share = ground ? LookPetGrow.ShadowShare(hit.distance - 0.1f - (from.y - transform.position.y)) : 0f;
            if (share <= 0.01f)
            {
                if (_shadow != null && _shadow.gameObject.activeSelf) _shadow.gameObject.SetActive(false);
                return;
            }
            if (_shadow == null)
            {
                Material paint = LookPetGrow.ShadowMat;
                if (paint == null) { _broken = true; return; }
                GameObject go = new GameObject("Pet contact shadow");
                go.hideFlags = HideFlags.DontSave;
                go.AddComponent<MeshFilter>().sharedMesh = LookPetGrow.Quad;
                _shadowPaint = go.AddComponent<MeshRenderer>();
                _shadowPaint.sharedMaterial = paint;
                _shadowPaint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _shadowPaint.receiveShadows = false;
                _shadow = go.transform;
                _block = new MaterialPropertyBlock();
            }
            if (!_shadow.gameObject.activeSelf) _shadow.gameObject.SetActive(true);
            float wide = Mathf.Clamp((_pet.Profile != null ? _pet.Profile.BodyRadius : 0.3f) * 2.8f, 0.5f, 2.4f) * (1f + 0.25f * (1f - share / 0.42f));
            _shadow.SetPositionAndRotation(hit.point + hit.normal * 0.025f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            _shadow.localScale = new Vector3(wide, 1f, wide * 1.35f);
            if (Mathf.Abs(share - _shade) < 0.01f) return;
            _shade = share;
            Color c = new Color(0f, 0f, 0f, share);
            _block.SetColor(ColorId, c);
            _block.SetColor(BaseColorId, c);
            _shadowPaint.SetPropertyBlock(_block);
        }

        private void OnDisable()
        {
            if (_shadow != null) _shadow.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_shadow != null) Destroy(_shadow.gameObject);
            if (_storm) LookPetArcs.Home(null);
        }
    }
}
