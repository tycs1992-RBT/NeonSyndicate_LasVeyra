using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The chest a won breach folds into, the mark on the map, and the debug stage.</summary>
    public static partial class BreachLook
    {
        /// <summary>The closed chest of grown crystal, its rarity as the light in it. It grows out of the ground in half a second.</summary>
        public static GameObject Chest(Vector3 at, int rarity)
        {
            rarity = Mathf.Clamp(rarity, 0, Rarities - 1);
            try
            {
                Warm();
                if (Ready)
                {
                    GameObject go = new GameObject("Breach chest");
                    go.transform.position = at + Vector3.up * (BreachShapes.ChestY * 0.5f);
                    go.transform.rotation = Quaternion.Euler(0f, (_count++ * 67) % 360, 0f);
                    go.AddComponent<BreachChest>().Build(rarity);
                    return go;
                }
            }
            catch (System.Exception e)
            {
                Log.Exception("Breach chest", e);
            }
            GameObject plain = Shapes.MeshObject("Breach chest", Shapes.CubeMesh, new[] { Mats.Emissive(GearSystem.RarityColor((Rarity)rarity), 0.6f) }, null, true);
            plain.transform.position = at + Vector3.up * 0.4f;
            plain.transform.localScale = new Vector3(BreachShapes.ChestX, BreachShapes.ChestY, BreachShapes.ChestZ);
            return plain;
        }

        /// <summary>The chest opens with a beam in the colour of its rarity; it stays open and sinks when it is destroyed.</summary>
        public static void OpenChest(GameObject chest, int rarity)
        {
            if (chest == null) return;
            BreachChest c = chest.GetComponent<BreachChest>();
            if (c != null) c.Open(Mathf.Clamp(rarity, 0, Rarities - 1));
        }

        /// <summary>The gauntlet that was in the chest turns in the air over it for a few seconds (form = its number).</summary>
        public static void ShowPrize(GameObject chest, int form)
        {
            BreachChest c = chest != null ? chest.GetComponent<BreachChest>() : null;
            if (c != null) c.Show(form);
        }

        /// <summary>The colours of a chest: dark grown stone, the rarity as the light in its heart, its crest and its veins.</summary>
        internal static void PaintRarity(Material m, int rarity)
        {
            Color c = GearSystem.RarityColor((Rarity)rarity);
            m.SetColor(TintId, c);
            m.SetColor(HotId, Color.Lerp(c, Color.white, 0.55f));
            // Dark slate, so even a pale rarity reads on pale stone by day.
            Set(m, new Color(0.02f, 0.022f, 0.03f), Color.Lerp(new Color(0.08f, 0.085f, 0.10f), c, 0.12f), new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, 0f), new Color(0.01f, 0.01f, 0.02f), 0f, 0.15f, 0.5f);
        }

        // ------------------------------------------------------------------ the mark on the map

        /// <summary>The picture of the map mark, white: tint it yourself (for marks that are drawn as a mesh).</summary>
        public static Texture2D IconTexture
        {
            get
            {
                if (_icon == null) _icon = Picture("Breach icon", true);
                return _icon;
            }
        }

        /// <summary>The whole sign in one picture: a white torn diamond on black, so one tint colours it (for the small map).</summary>
        public static Texture2D SignTexture
        {
            get
            {
                if (_sign == null) _sign = Picture("Breach sign", true, true);
                return _sign;
            }
        }

        /// <summary>The whole diamond behind the map mark, white: tint it dark and draw it a little larger.</summary>
        public static Texture2D IconBackTexture
        {
            get
            {
                if (_iconBack == null) _iconBack = Picture("Breach icon back", false);
                return _iconBack;
            }
        }

        private static Texture2D _sign;

        private static Texture2D Picture(string name, bool torn, bool both = false)
        {
            const int size = 64;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.name = name;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float a = torn ? BreachShapes.IconTorn(u, v) : BreachShapes.IconBack(u, v);
                    byte ink = (byte)Mathf.Clamp(a * 255f, 0f, 255f);
                    px[y * size + x] = both ? new Color32(ink, ink, ink, (byte)Mathf.Clamp(BreachShapes.IconBack(u, v) * 255f, 0f, 255f)) : new Color32(255, 255, 255, ink);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>The mark on the map: a torn diamond in the family's colour with one to five pips.</summary>
        public static void Icon(Rect r, WarFamily f, int tier)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            tier = BreachShapes.Tier(tier);
            Color c = BattleFx.Tint(f), ink = new Color(0.02f, 0.02f, 0.05f, 0.95f);
            // The diamond takes the upper four fifths, the pips the strip below it.
            float high = r.height * 0.8f, wide = Mathf.Min(r.width, high);
            Rect body = new Rect(r.x + (r.width - wide) * 0.5f, r.y, wide, high);
            UIKit.Tex(body, IconBackTexture, ink);
            float inset = wide * 0.06f;
            UIKit.Tex(new Rect(body.x + inset, body.y + inset, body.width - inset * 2f, body.height - inset * 2f), IconTexture, new Color(c.r, c.g, c.b, 1f));
            float pip = Mathf.Min(r.height * 0.2f, r.width / 5f), x = r.x + (r.width - pip * tier) * 0.5f, y = r.yMax - pip;
            for (int i = 0; i < tier; i++)
            {
                Rect p = new Rect(x + pip * i, y, pip, pip);
                UIKit.Tex(p, IconBackTexture, ink);
                UIKit.Tex(new Rect(p.x + pip * 0.2f, p.y + pip * 0.2f, pip * 0.6f, pip * 0.6f), IconBackTexture, new Color(c.r, c.g, c.b, 1f));
            }
        }

        // ------------------------------------------------------------------ the debug stage

        /// <summary>Shows the tear of this tier with its pillar, the waves one after the other and the chest in front of the camera.</summary>
        public static void DebugStage(int tier)
        {
            tier = BreachShapes.Tier(tier);
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null) cam = Camera.main;
            if (cam == null)
            {
                Log.Warn("Breach look: no camera to show the stage to.");
                return;
            }
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            Vector3 at = cam.transform.position + forward * 16f;
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out hit, 90f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            else at.y = cam.transform.position.y - 1.6f;
            GameObject go = new GameObject("Breach debug stage");
            // Each call shows the next family, so four calls show all four shapes.
            go.AddComponent<BreachDebugStage>().Begin(at, (WarFamily)(_debug++ & 3), tier, forward);
        }
    }

    /// <summary>
    /// The chest of a breach. It grows when it appears; when it opens its blades spring apart and fall (in the shader)
    /// and a beam in the colour of its rarity stands over it. It only runs while something moves.
    /// </summary>
    public sealed class BreachChest : MonoBehaviour
    {
        private const float ShownFor = 5.2f;
        private Material _mat, _beamMat;
        private Transform _show;
        private float _grow, _time = -1f, _shown;

        /// <summary>True once it has been opened.</summary>
        public bool Opened { get { return _time >= 0f; } }

        internal void Build(int rarity)
        {
            _mat = BreachLook.Make("Breach chest", 1, WarFamily.Glass, true);
            BreachLook.PaintRarity(_mat, rarity);
            _mat.SetFloat(BreachLook.GravId, 9.8f);
            _mat.SetFloat(BreachLook.FloorId, -BreachShapes.ChestY * 0.5f + 0.07f);
            _mat.SetFloat(BreachLook.BurstId, 0f);
            _mat.SetFloat(BreachLook.GrowId, 0f);
            BreachLook.Part(gameObject, BreachLook.ChestMesh(rarity), _mat);
        }

        internal void Open(int rarity)
        {
            if (_time >= 0f || _mat == null) return;
            _time = 0f;
            enabled = true;
            BreachLook.PaintRarity(_mat, rarity);
            _beamMat = BreachLook.Make("Breach chest beam", 4, WarFamily.Glass, false);
            BreachLook.PaintRarity(_beamMat, rarity);
            _beamMat.SetFloat(BreachLook.WideId, 0.004f);
            _beamMat.SetFloat(BreachLook.SpeedId, 0.8f);
            _beamMat.SetFloat(BreachLook.FadeId, 0f);
            GameObject beam = new GameObject("Beam");
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            BreachLook.Part(beam, BreachLook.Beam(), _beamMat);
            BreachSounds.Play(BreachSounds.Clip.Chest, WarFamily.Ember, transform.position, 0.9f);
        }

        internal void Show(int form)
        {
            if (_show != null || form < 0 || form >= GauntletRules.Forms) return;
            try
            {
                Transform root = new GameObject("Prize on show").transform;
                root.SetParent(transform, false);
                root.localPosition = new Vector3(0f, 1.75f, 0f);
                Transform arm = new GameObject(GauntletRules.Names[form]).transform;
                arm.SetParent(root, false);
                arm.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.down);
                Transform hand = new GameObject("Hand").transform;
                hand.SetParent(arm, false);
                hand.localPosition = new Vector3(0f, -LookArmRules.ArmLength, 0f);
                Transform stand = new GameObject("Stand").transform;
                stand.SetParent(root, false);
                stand.localPosition = new Vector3(0f, 0.12f, 0.34f);
                new LookArmShape((ArmKind)form, arm, hand, stand, LookArmRules.MadeFor, false).Pose(1f, 1f, 0f, 0f);
                root.localScale = Vector3.one * 0.001f;
                _show = root;
                _shown = 0f;
                enabled = true;
            }
            catch (System.Exception e)
            {
                Log.Exception("Prize on show", e);
            }
        }

        private void TurnPrize(float dt)
        {
            if (_show == null) return;
            _shown += dt;
            float come = Mathf.Clamp01(_shown / 0.45f), go = Mathf.Clamp01((_shown - ShownFor + 0.5f) / 0.5f);
            _show.localScale = Vector3.one * Mathf.Max(0.001f, 1.25f * (1f - (1f - come) * (1f - come)) * (1f - go));
            _show.localPosition = new Vector3(0f, Mathf.Lerp(0.7f, 1.75f, come) + 0.05f * Mathf.Sin(_shown * 2.2f), 0f);
            _show.localRotation = Quaternion.Euler(0f, _shown * 70f, 0f);
            if (_shown < ShownFor) return;
            Destroy(_show.gameObject);
            _show = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_mat == null || dt <= 0f) return;
            TurnPrize(dt);
            float calm = BattleFx.Calm ? 0.5f : 1f;
            _mat.SetFloat(BreachLook.CalmId, calm);
            if (_grow < 1f)
            {
                _grow = Mathf.Min(1f, _grow + dt * 2.2f);
                _mat.SetFloat(BreachLook.GrowId, _grow * 1.2f);
            }
            if (_time >= 0f)
            {
                _time += dt * calm;
                _mat.SetFloat(BreachLook.BurstId, _time);
                _mat.SetFloat(BreachLook.LightId, 1f + Mathf.Clamp01(1f - _time) * 0.8f);
                if (_beamMat != null)
                {
                    // The beam steps back while the prize turns in it.
                    _beamMat.SetFloat(BreachLook.FadeId, Mathf.Clamp01(_time / 0.3f) * (_show != null ? Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(_shown / 0.4f)) : 1f));
                    _beamMat.SetFloat(BreachLook.CalmId, calm);
                }
            }
            // Asleep again when it has grown and, once open, when the blades have long landed.
            if (_grow >= 1f && (_time < 0f || _time > 3f) && _show == null) enabled = false;
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
            if (_beamMat != null) Destroy(_beamMat);
        }
    }

    /// <summary>Plays a whole breach in front of the camera, look only: tear and pillar, the quiet, every wave, the boss moment, the fold, the chest.</summary>
    public sealed class BreachDebugStage : MonoBehaviour
    {
        private Vector3 _at;
        private WarFamily _family;
        private int _tier, _waves, _step, _wave;
        private float _clock, _next;
        private GameObject _tear, _pillar, _chest;

        internal void Begin(Vector3 at, WarFamily f, int tier, Vector3 forward)
        {
            _at = at;
            _family = f;
            _tier = tier;
            _waves = BreachShapes.DebugWaves(tier);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            _tear = BreachLook.Tear(at, f, tier);
            // The pillar hides nearer than 75 m, so it stands well behind the tear and to the side.
            _pillar = BreachLook.Pillar(at + forward * 110f + right * 45f, f, tier);
            _next = 1.5f;
            Log.Info("Breach debug stage: " + f + " tier " + tier + ", " + _waves + " waves.");
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            if (_clock < _next) return;
            switch (_step)
            {
                case 0:
                    BreachLook.Stage(_tear, 0, _waves);
                    _next = _clock + 2f;
                    _step = 1;
                    break;
                case 1:
                    _wave++;
                    BreachLook.Stage(_tear, _wave, _waves);
                    BreachLook.Pour(_tear, true);
                    _next = _clock + 1.1f;
                    _step = 2;
                    break;
                case 2:
                    BreachLook.Pour(_tear, false);
                    _next = _clock + 0.5f;
                    _step = _wave < _waves ? 1 : 3;
                    break;
                case 3:
                    BreachLook.Open(_tear);
                    _next = _clock + 3f;
                    _step = 4;
                    break;
                case 4:
                    BreachLook.Fold(_tear, true);
                    _next = _clock + BreachShapes.FoldSeconds + 0.05f;
                    _step = 5;
                    break;
                case 5:
                    _chest = BreachLook.Chest(_at, _tier);
                    _next = _clock + 1f;
                    _step = 6;
                    break;
                case 6:
                    BreachLook.OpenChest(_chest, _tier);
                    _next = _clock + 3.5f;
                    _step = 7;
                    break;
                default:
                    Destroy(gameObject);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (_tear != null) Destroy(_tear);
            if (_pillar != null) Destroy(_pillar);
            if (_chest != null) Destroy(_chest);
        }
    }
}
