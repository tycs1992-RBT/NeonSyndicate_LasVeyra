using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing hall. The shell and the door are kit parts; all twelve Artifacts, their moving parts, the eight leaves of
    /// the eye, the worn ring and the crystals of the floor are one skinned mesh (a bone each), so a full hall stays near
    /// twenty draw calls. It only moves while the player is near.
    /// </summary>
    public sealed partial class ReliquaryView : MonoBehaviour
    {
        private const float WakeRange = 45f, EyeShut = 12.5f, EyeOpen = 112f;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EyeId = Shader.PropertyToID("_LookEye");

        private readonly List<Object> _made = new List<Object>();
        private readonly Material[] _glow = new Material[4];
        private readonly Color[] _glowBase = new Color[4];
        private readonly Transform[] _body = new Transform[ReliquaryLayout.Count], _part = new Transform[ReliquaryLayout.Count], _leaf = new Transform[8];
        private readonly Light[] _lights = new Light[4];
        private readonly float[] _power = new float[4];
        private Transform _ring, _spark;
        private Mesh _ghosts, _lines, _told, _paint;
        private Renderer _ghostsR, _linesR, _toldR, _paintR, _sparkR, _beamR;
        private int _owned, _worn = -1, _newest = -1;
        private float _eye = EyeShut;
        private bool _shown;

        private T Keep<T>(T thing) where T : Object
        {
            if (thing != null) _made.Add(thing);
            return thing;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _made.Count; i++) if (_made[i] != null) Destroy(_made[i]);
            _made.Clear();
        }

        /// <summary>Builds everything once.</summary>
        internal void Make()
        {
            for (int f = 0; f < 4; f++)
            {
                Material shared = ArtifactLook.Crystal(f);
                _glow[f] = shared != null ? Keep(new Material(shared)) : null;
                _glowBase[f] = ArtifactLook.Glow(f);
            }
            MakeShell();
            MakeSolids();
            MakeLights();
            MakeShown();
            MakeLight();
        }

        private static Material Or(Material look, Material plain) { return look != null ? look : plain; }

        private void MakeShell()
        {
            LookPart hall = LookKit.Get("relic_hall");
            if (hall != null && hall.Levels.Length > 0)
            {
                string[] slots = hall.Slots[0];
                Material[] mats = new Material[slots.Length];
                for (int i = 0; i < slots.Length; i++)
                {
                    switch (slots[i])
                    {
                        case "floor": mats[i] = Or(LookKit.Surface("relic_hall", "stone", "dark"), Mats.Concrete); break;
                        case "dark": mats[i] = Or(LookKit.Surface("relic_hall", "slate", "dark"), Mats.DarkMetal); break;
                        case "gild": mats[i] = Or(LookKit.Surface("relic_hall", "gild", "pale"), Mats.Chrome); break;
                        case "iron": mats[i] = Or(LookKit.Surface("relic_hall", "iron", "pale"), Mats.DarkMetal); break;
                        default: mats[i] = Or(LookKit.Surface("relic_hall", "stone", "pale"), Mats.Concrete); break;
                    }
                }
                Shapes.MeshObject("Shell", hall.Levels[0], mats, transform, true);
            }
            else Log.Warn("Reliquary: the hall part is missing, only its solids stand.");
            LookPart door = LookKit.Get("reliquary_door");
            if (door != null && door.Levels.Length > 0)
            {
                int level = Mathf.Min(1, door.Levels.Length - 1);
                Material stone = Or(LookKit.Surface("reliquary_door", "stone", "pale"), Mats.Concrete);
                Material[] mats = new Material[door.Slots[level].Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = stone;
                GameObject d = Shapes.MeshObject("Door", door.Levels[level], mats, transform, true);
                d.transform.localPosition = new Vector3(0f, 0f, ReliquaryLayout.DoorZ);
                d.transform.localScale = Vector3.one * ReliquaryLayout.DoorScale;
            }
        }

        private void MakeSolids()
        {
            GameObject holder = new GameObject("Solids");
            holder.transform.SetParent(transform, false);
            List<ReliquarySolid> solids = ReliquaryLayout.Solids();
            for (int i = 0; i < solids.Count; i++)
            {
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(holder.transform, false);
                go.transform.localPosition = solids[i].At;
                go.transform.localRotation = Quaternion.Euler(0f, -solids[i].Yaw, 0f) * Quaternion.Euler(0f, 0f, solids[i].Tilt);
                go.AddComponent<BoxCollider>().size = solids[i].Size;
            }
        }

        /// <summary>Four lights, shadows from the lamp in the middle only.</summary>
        private void MakeLights()
        {
            _lights[0] = HearthLook.Lamp(transform, new Vector3(0f, ReliquaryLayout.LampHeight, 0f), new Color(1f, 0.86f, 0.62f), 17f, 2.4f);
            _lights[1] = HearthLook.Lamp(transform, new Vector3(0f, 7.5f, 0f), new Color(0.55f, 0.65f, 0.9f), 13f, 0.9f);
            _lights[2] = HearthLook.Lamp(transform, new Vector3(0f, 3.2f, -10.9f), new Color(1f, 0.80f, 0.55f), 9f, 1.3f);
            _lights[3] = HearthLook.Lamp(transform, new Vector3(0f, 12.5f, 0f), new Color(0.9f, 0.8f, 1f), 30f, 2.2f);
            if (_lights[0] != null) _lights[0].shadows = LightShadows.Soft;
            for (int i = 0; i < 4; i++) _power[i] = _lights[i] != null ? _lights[i].intensity : 0f;
            if (_lights[3] != null) _lights[3].enabled = false;
        }

        /// <summary>Shows what is owned, worn and newest. Cheap: bones are moved, three small meshes are made again.</summary>
        internal void Show(int owned, int worn, int newest)
        {
            _owned = owned & 0xFFF;
            _worn = worn >= 0 && worn < ReliquaryLayout.Count && (_owned >> worn & 1) != 0 ? worn : -1;
            _newest = newest >= 0 && newest < ReliquaryLayout.Count && (_owned >> newest & 1) != 0 ? newest : -1;
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                if (_body[i] == null) continue;
                bool has = (_owned >> i & 1) != 0;
                _body[i].localScale = has ? Vector3.one : Vector3.zero;
                _body[i].localPosition = ReliquaryLayout.PlinthAt(i) + Vector3.up * (ReliquaryLayout.ArtifactHeight + (i == _worn ? ReliquaryLayout.WornLift : 0f));
            }
            if (_ring != null)
            {
                _ring.localScale = _worn >= 0 ? Vector3.one : Vector3.zero;
                if (_worn >= 0) _ring.localPosition = ReliquaryLayout.PlinthAt(_worn) + Vector3.up * 1.30f;
            }
            ShowEmpty();
            ShowLight();
            bool full = _owned == 0xFFF;
            if (_beamR != null) _beamR.enabled = full;
            if (_lights[3] != null) _lights[3].enabled = full;
            if (_sparkR != null) _sparkR.enabled = _newest >= 0;
            if (_spark != null && _newest >= 0) _spark.localPosition = ReliquaryLayout.PlinthAt(_newest) + Vector3.up * (ReliquaryLayout.ArtifactHeight + 0.36f + (_newest == _worn ? ReliquaryLayout.WornLift : 0f));
            Move(true);
        }

        private void Update()
        {
            Transform who = Game.Player != null ? Game.Player.transform : Game.Cam != null ? Game.Cam.transform : null;
            if (who != null && (who.position - transform.position).sqrMagnitude > WakeRange * WakeRange) return;
            Move(false);
        }

        /// <summary>One step of the slow life of the hall: turning, the moving parts, the breath of the crystals, the eye.</summary>
        private void Move(bool atOnce)
        {
            float t = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                if (_body[i] == null || (_owned >> i & 1) == 0) continue;
                ArtifactRow row = ArtifactTable.Rows[i];
                _body[i].localRotation = Quaternion.Euler(0f, t * 14f + i * 40f, 0f);
                if (_part[i] == null) continue;
                float v = ArtifactTable.Motion(row, t);
                if (row.Move == ArtifactMove.Beat) _part[i].localScale = Vector3.one * v;
                else _part[i].localRotation = Quaternion.AngleAxis(v, row.Axis);
            }
            if (_ring != null && _worn >= 0) _ring.localRotation = Quaternion.Euler(0f, -t * 20f, 0f);
            float want = _owned == 0xFFF ? EyeOpen : EyeShut;
            // The first showing after the build is set at once; later the leaves swing in about three seconds.
            if (atOnce && !_shown) { _eye = want; _shown = true; }
            else if (!atOnce) _eye = Mathf.MoveTowards(_eye, want, dt * 34f);
            for (int j = 0; j < _leaf.Length; j++)
            {
                if (_leaf[j] == null) continue;
                Vector3 hinge = ReliquaryLayout.Polar(ReliquaryLayout.HingeRadius, 22.5f + 45f * j, 0f);
                _leaf[j].localRotation = Quaternion.LookRotation(-hinge.normalized, Vector3.up) * Quaternion.AngleAxis(-_eye, Vector3.right);
            }
            // At night the eye of the camera opens: the hall's own light goes down with it, so colours stay colours.
            float eye = Mathf.Max(1f, Shader.GetGlobalFloat(EyeId)), dim = Mathf.Pow(eye, -0.45f);
            for (int f = 0; f < 4; f++) if (_glow[f] != null && _glow[f].HasProperty(EmissionId)) _glow[f].SetColor(EmissionId, _glowBase[f] * (1f + 0.25f * Mathf.Sin(t * 1.1f + f * 1.6f)));
            for (int i = 0; i < 4; i++) if (_lights[i] != null) _lights[i].intensity = _power[i] * dim;
            if (_spark != null && _newest >= 0)
            {
                _spark.localRotation = Quaternion.Euler(0f, t * 90f, 0f);
                _spark.localScale = Vector3.one * (0.8f + 0.3f * Mathf.Sin(t * 5f));
            }
        }
    }
}
