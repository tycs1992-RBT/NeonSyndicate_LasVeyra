using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The bones of the Titan, in the order of the files titan_(bone).bytes.</summary>
    public enum TitanBone { Pelvis, Spine, Chest, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Heart, Count }

    /// <summary>What the Titan can do. The blow of every attack lands at 0.62 of its time.</summary>
    public enum TitanMove { Stand, Rise, TidePulse, CrownLances, GraspL, GraspR, BackhandL, BackhandR, LowBackhandL, LowBackhandR, Footfall, HeartBeam, ShardRain, FallToHands, OnHands, PushUp, KneeDown, Kneel, RecallPull, RecallSlam, Roar, Flinch, Fall }

    /// <summary>
    /// The body of Ombral the Heartbound: 17 rigid pieces of dark heart crystal on a small skeleton, nine armour parts on top,
    /// posed by TitanPose. It has no colliders, deals no damage and makes no sound: the fight asks it for Point and Size.
    /// Files: Resources/Look/Kit/titan_*.bytes (tools/look/blender/heartfall/titan_parts.py). 45 draw calls with all armour on.
    /// </summary>
    public sealed class TitanBody : MonoBehaviour
    {
        private const int BoneCount = (int)TitanBone.Count, PartCount = (int)TitanPart.Count, Plates = 9, MostSlabs = 72;
        private const float BlendSeconds = 0.35f, Gravity = 22f;
        /// <summary>The head with its crown is drawn larger than it was modelled, so it reads from 40 m.</summary>
        private const float HeadSize = 1.3f;

        private static readonly string[] BoneFile =
        {
            "pelvis", "spine", "chest", "head", "upperarm_l", "upperarm_r", "forearm_l", "forearm_r", "hand_l", "hand_r",
            "thigh_l", "thigh_r", "shin_l", "shin_r", "foot_l", "foot_r", "heart"
        };
        private static readonly string[] PlateFile = { "crown_l", "crown_r", "shoulder_l", "shoulder_r", "forearm_l", "forearm_r", "chest", "knee_l", "knee_r" };
        /// <summary>The bone that carries each part (the nine plates, then the heart).</summary>
        private static readonly TitanBone[] PartBone =
        {
            TitanBone.Head, TitanBone.Head, TitanBone.UpperArmL, TitanBone.UpperArmR, TitanBone.ForearmL, TitanBone.ForearmR,
            TitanBone.Chest, TitanBone.ShinL, TitanBone.ShinR, TitanBone.Heart
        };
        /// <summary>The middle of each part, measured from its bone in the stand.</summary>
        private static readonly Vector3[] PartAt =
        {
            new Vector3(-1.5f, 2.2f, -0.35f), new Vector3(1.5f, 2.2f, -0.35f), new Vector3(-0.4f, 0.9f, 0f), new Vector3(0.4f, 0.9f, 0f),
            new Vector3(-0.5f, -3.4f, 1.3f), new Vector3(0.5f, -3.4f, 1.3f), new Vector3(0f, 1.1f, 2.4f), new Vector3(0f, 0.2f, 1.6f), new Vector3(0f, 0.2f, 1.6f),
            Vector3.zero
        };
        private static readonly float[] PartSize = { 2.0f, 2.0f, 2.9f, 2.9f, 3.4f, 3.4f, 3.0f, 1.9f, 1.9f, 1.3f };
        /// <summary>The order in which the light leaves the bones in the fall: the head first, the feet last (0 to 1).</summary>
        private static readonly float[] DarkOrder = { 0.55f, 0.45f, 0.2f, 0f, 0.15f, 0.15f, 0.4f, 0.4f, 0.6f, 0.6f, 0.7f, 0.7f, 0.85f, 0.85f, 1f, 1f, 0.3f };

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor"),
            HeartColorId = Shader.PropertyToID("_HeartColor"), HotColorId = Shader.PropertyToID("_HotColor");

        /// <summary>Set before Do to play a move the other way round (KneeDown kneels on the right knee; mirrored it is the left).</summary>
        public bool Mirror;

        private readonly Transform[] _bone = new Transform[BoneCount];
        private readonly MeshRenderer[] _boneRend = new MeshRenderer[BoneCount];
        private readonly GameObject[] _plate = new GameObject[Plates];
        private readonly MeshRenderer[] _plateRend = new MeshRenderer[Plates];
        private readonly Vector3[] _pos = new Vector3[BoneCount];
        private readonly Quaternion[] _rot = new Quaternion[BoneCount];
        private readonly Vector3[] _scatter = new Vector3[BoneCount];
        private readonly float[] _from = new float[TitanPose.KeySize], _to = new float[TitanPose.KeySize], _key = new float[TitanPose.KeySize], _solve = new float[TitanPose.KeySize];
        private readonly bool[] _broken = new bool[PartCount];
        private readonly float[] _flash = new float[PartCount];
        private readonly bool[] _flashed = new bool[PartCount];

        private readonly Transform[] _slab = new Transform[MostSlabs];
        private readonly Vector3[] _slabVel = new Vector3[MostSlabs], _slabSpin = new Vector3[MostSlabs];
        private readonly float[] _slabAge = new float[MostSlabs];
        private readonly Mesh[] _slabMesh = new Mesh[4];
        private readonly Material[][] _slabMats = new Material[4][];

        private Material _crystal, _raw, _rawHot, _heart, _bronze;
        private bool _ownCrystal, _ownRaw, _ownHeart, _ownBronze;
        private int _marked = -1;
        private readonly Material[][] _calm = new Material[BoneCount][], _hot = new Material[BoneCount][];
        private MaterialPropertyBlock _block;
        private Light _light;
        private TitanMove _move = TitanMove.Stand;
        private bool _mirrored;
        private float _seconds = 1f, _time = 1f, _blend = BlendSeconds, _clock;
        private float _gazeYaw, _gazePitch, _wantYaw, _wantPitch;
        private float _stepWant, _strideWant, _step, _stride, _stepPhase;
        private int _phase = 1;
        private Color _glow = new Color(0.35f, 0.86f, 0.9f), _glowWant = new Color(0.35f, 0.86f, 0.9f);
        private float _beat, _dark, _high = 18f;
        private int _seed = 1;

        /// <summary>The running move and how far it is (0 to 1).</summary>
        public TitanMove Now { get { return _move; } }
        public float T { get { return Mathf.Clamp01(_time / _seconds); } }
        /// <summary>Height of the crown now (world), for the camera.</summary>
        public float High { get { return _high; } }

        /// <summary>Builds the Titan with its feet at a place, looking along a yaw. Null when the files are missing.</summary>
        public static TitanBody Make(Transform parent, Vector3 feet, float yaw)
        {
            LookPart[] bones = new LookPart[BoneCount];
            for (int i = 0; i < BoneCount; i++)
            {
                bones[i] = LookKit.Get("titan_" + BoneFile[i]);
                if (bones[i] == null || bones[i].Levels == null || bones[i].Levels.Length == 0 || bones[i].Levels[0] == null) return null;
            }
            GameObject root = new GameObject("Ombral the Heartbound");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = feet;
            root.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
            TitanBody t = root.AddComponent<TitanBody>();
            t.Build(bones);
            return t;
        }

        private void Build(LookPart[] bones)
        {
            _block = new MaterialPropertyBlock();
            _crystal = LookMats.Crystal("Titan heart crystal", new Color(0.17f, 0.11f, 0.27f), new Color(0.03f, 0.02f, 0.055f), _glow * 0.3f, 0.5f);
            _ownCrystal = _crystal != null;
            if (_crystal != null)
            {
                _crystal.SetFloat("_Kit", 1f);
                _crystal.SetFloat("_Deep", 0.6f);
                _crystal.SetVector("_Heart", new Vector4(0.3f, 0.5f, 1f, 0.5f));
            }
            else _crystal = Mats.Solid(new Color(0.18f, 0.118f, 0.275f), 0.8f);
            // Seams, wounds and the heart are plain light (no lit crystal): they must read at 40 m in the night of the last act.
            _raw = new Material(Mats.Emissive(Color.white, 1f));
            _raw.name = "Titan seam light";
            _rawHot = new Material(_raw);
            _rawHot.name = "Titan seam light, marked";
            _heart = new Material(_raw);
            _heart.name = "Titan heart light";
            _ownRaw = true;
            _ownHeart = true;
            // Old bronze that keeps its colour at night: little metal (a mirror of a black sky is black), a warm light tint.
            _bronze = LookMats.Make("Titan old bronze", new LookRow { Map = "MetalPlate2", Tile = 0.5f, Desat = 0.3f, Tint = new Color(1.5f, 0.98f, 0.5f), Metal = 0.3f, Smooth = 0.75f, SmoothAdd = 0.03f, Grime = 0.35f, Moss = 0f, Dust = 0.2f, Snow = 0f, Wet = 0.2f });
            _ownBronze = _bronze != null;
            if (_bronze != null)
            {
                if (_bronze.HasProperty("_Kit")) _bronze.SetFloat("_Kit", 1f);
                _bronze.enableInstancing = true;
            }

            for (int i = 0; i < BoneCount; i++)
            {
                _calm[i] = Skin(bones[i].Slots[0]);
                _hot[i] = Skin(bones[i].Slots[0]);
                for (int m = 0; m < _hot[i].Length; m++) if (_hot[i][m] == _raw) _hot[i][m] = _rawHot;
                GameObject go = Shapes.MeshObject("titan " + BoneFile[i], bones[i].Levels[0], _calm[i], transform, i != (int)TitanBone.Heart);
                _bone[i] = go.transform;
                _boneRend[i] = go.GetComponent<MeshRenderer>();
            }
            for (int i = 0; i < Plates; i++)
            {
                LookPart part = LookKit.Get("titan_plate_" + PlateFile[i]);
                if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) { _broken[i] = true; continue; }
                _plate[i] = Shapes.MeshObject("titan plate " + PlateFile[i], part.Levels[0], Skin(part.Slots[0]), _bone[(int)PartBone[i]], true);
                _plateRend[i] = _plate[i].GetComponent<MeshRenderer>();
            }
            for (int i = 0; i < 4; i++)
            {
                LookPart part = LookKit.Get("titan_slab_" + (i + 1));
                if (part == null || part.Levels == null || part.Levels.Length == 0) continue;
                _slabMesh[i] = part.Levels[0];
                _slabMats[i] = Skin(part.Slots[0]);
            }
            GameObject lamp = new GameObject("titan heart light");
            lamp.transform.SetParent(_bone[(int)TitanBone.Heart], false);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.range = 36f;
            _light.intensity = 4f;
            _light.color = _glow;

            TitanPose.Sample((int)TitanMove.Stand, 1f, _key);
            System.Array.Copy(_key, _from, _key.Length);
            Pose(0f);
            Colour();
        }

        private Material[] Skin(string[] slots)
        {
            Material[] m = new Material[slots.Length];
            for (int i = 0; i < m.Length; i++)
            {
                Material one;
                switch (slots[i])
                {
                    case "crystal": one = _crystal; break;
                    case "raw": one = _raw; break;
                    case "lamp": one = _heart; break;
                    case "rock":
                        one = LookKit.Surface("titan", "rock", "dark");
                        if (one == null) one = Mats.Solid(new Color(0.07f, 0.063f, 0.094f), 0.9f);
                        break;
                    case "gild":
                        one = _bronze != null ? _bronze : LookKit.Surface("titan", "gild", "pale");
                        if (one == null) one = Mats.Solid(new Color(0.47f, 0.33f, 0.17f), 0.7f);
                        break;
                    default:
                        one = LookKit.Surface("titan", "stone", "pale");
                        if (one == null) one = Mats.Solid(new Color(0.84f, 0.80f, 0.72f), 0.3f);
                        break;
                }
                m[i] = one;
            }
            return m;
        }

        /// <summary>The transform of a bone (all bones are children of the Titan itself, none of another bone).</summary>
        public Transform Bone(TitanBone b)
        {
            int i = (int)b;
            return i >= 0 && i < BoneCount ? _bone[i] : transform;
        }

        /// <summary>Plays a move once over that many seconds, blending out of whatever it did (0.35 s). The last pose is held.</summary>
        public void Do(TitanMove move, float seconds)
        {
            System.Array.Copy(_key, _from, _key.Length);
            _move = move;
            _mirrored = Mirror;
            _seconds = Mathf.Max(0.05f, seconds);
            _time = 0f;
            _blend = 0f;
            if (move != TitanMove.Fall) { _dark = 0f; for (int i = 0; i < BoneCount; i++) _scatter[i] = Vector3.zero; }
        }

        /// <summary>Head and chest turn to a point of the world, at most 50 degrees, slowly.</summary>
        public void Gaze(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point) - _pos[(int)TitanBone.Head];
            float flat = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            _wantYaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.01f, local.z)) * Mathf.Rad2Deg, -50f, 50f);
            if (local.z < 0f) _wantYaw = local.x < 0f ? -50f : 50f;
            _wantPitch = Mathf.Clamp(-Mathf.Atan2(local.y, Mathf.Max(0.01f, flat)) * Mathf.Rad2Deg, -30f, 40f);
        }

        /// <summary>Slow heavy steps while it moves or turns (call it every frame it does; the caller moves the Titan itself).</summary>
        public void Step(float metresPerSecond, float turnPerSecond)
        {
            float go = Mathf.Abs(metresPerSecond);
            _stepWant = Mathf.Clamp01(Mathf.Max(go / 2.5f, Mathf.Abs(turnPerSecond) / 20f));
            _strideWant = Mathf.Clamp(metresPerSecond * 0.75f, -1.6f, 1.6f);
        }

        /// <summary>The colour of cracks, heart and seams: 1 cold cyan, 2 white gold, 3 violet that beats to gold.</summary>
        public void Phase(int phase)
        {
            _phase = Mathf.Clamp(phase, 1, 3);
        }

        /// <summary>Heart and cracks swell (0 to 1). Called every frame by the fight.</summary>
        public void Beat(float power)
        {
            _beat = Mathf.Clamp01(power);
        }

        /// <summary>That part flashes.</summary>
        public void Hit(TitanPart part, float power)
        {
            int p = (int)part;
            if (p < 0 || p >= PartCount) return;
            _flash[p] = Mathf.Max(_flash[p], Mathf.Clamp01(power));
        }

        /// <summary>The armour of a part flies off in slabs, lies twelve seconds and sinks away. The raw crystal under it shows.</summary>
        public void Break(TitanPart part)
        {
            int p = (int)part;
            if (p < 0 || p >= Plates || _broken[p]) return;
            _broken[p] = true;
            Vector3 at = Point(part);
            if (_plate[p] != null) _plate[p].SetActive(false);
            _flash[p] = 1f;
            Vector3 mid = transform.TransformPoint(_pos[(int)TitanBone.Chest]);
            Vector3 away = at - mid;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            away.Normalize();
            int n = 5 + (p + _seed) % 4;
            float size = PartSize[p];
            for (int i = 0; i < n; i++)
            {
                int free = -1;
                for (int s = 0; s < MostSlabs; s++) if (_slab[s] == null) { free = s; break; }
                int kind = i % 4;
                if (free < 0 || _slabMesh[kind] == null) break;
                GameObject go = Shapes.MeshObject("titan slab", _slabMesh[kind], _slabMats[kind], transform.parent, true);
                Vector3 off = new Vector3(Rand() - 0.5f, Rand() - 0.5f, Rand() - 0.5f) * size * 0.7f;
                go.transform.position = at + off;
                go.transform.rotation = Quaternion.AngleAxis(Rand() * 360f, new Vector3(Rand() - 0.5f, Rand() - 0.5f, Rand() + 0.1f));
                float big = Mathf.Lerp(0.8f, 1.5f, Rand()) * Mathf.Clamp(size / 2.6f, 0.7f, 1.25f);
                go.transform.localScale = new Vector3(big, big, big);
                _slab[free] = go.transform;
                _slabVel[free] = away * (4f + 7f * Rand()) + Vector3.up * (3f + 6f * Rand()) + off * 1.5f;
                _slabSpin[free] = new Vector3(Rand() - 0.5f, Rand() - 0.5f, Rand() - 0.5f) * 260f;
                _slabAge[free] = 0f;
            }
        }

        public bool Broken(TitanPart part)
        {
            int p = (int)part;
            return p >= 0 && p < PartCount && _broken[p];
        }

        /// <summary>The middle of a part in the world (Heart: the heart).</summary>
        public Vector3 Point(TitanPart part)
        {
            int p = Mathf.Clamp((int)part, 0, PartCount - 1);
            return _bone[(int)PartBone[p]].TransformPoint(PartAt[p]);
        }

        /// <summary>Metres: the radius of a ball that covers the part.</summary>
        public float Size(TitanPart part)
        {
            return PartSize[Mathf.Clamp((int)part, 0, PartCount - 1)];
        }

        /// <summary>The middle of a palm in the world.</summary>
        public Vector3 Palm(bool left) { return _bone[(int)(left ? TitanBone.HandL : TitanBone.HandR)].TransformPoint(TitanPose.PalmAt); }

        /// <summary>The middle of a sole in the world.</summary>
        public Vector3 Sole(bool left) { return _bone[(int)(left ? TitanBone.FootL : TitanBone.FootR)].TransformPoint(TitanPose.SoleAt); }

        /// <summary>Where the slit of the chest plate is: the Heart Beam starts here.</summary>
        public Vector3 ChestSlit { get { return _bone[(int)TitanBone.Chest].TransformPoint(TitanPose.SlitAt); } }

        private float Rand()
        {
            _seed = _seed * 1103515245 + 12345;
            return ((_seed >> 8) & 0xffff) / 65535f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Pose(dt);
            Colour();
            Flashes(dt);
            Slabs(dt);
        }

        private void Pose(float dt)
        {
            _clock += dt;
            _time += dt;
            _blend += dt;
            float t = T;
            TitanPose.Sample((int)_move, t, _to);
            if (_mirrored) TitanPose.Mirror(_to);
            TitanPose.Blend(_from, _to, QMath.Smooth01(_blend / BlendSeconds), _key);
            System.Array.Copy(_key, _solve, _key.Length);

            _gazeYaw = Mathf.MoveTowards(_gazeYaw, _wantYaw, 28f * dt);
            _gazePitch = Mathf.MoveTowards(_gazePitch, _wantPitch, 22f * dt);
            _step = Mathf.MoveTowards(_step, _stepWant, 1.6f * dt);
            _stride = Mathf.MoveTowards(_stride, _strideWant, 2.4f * dt);
            _stepWant = 0f;
            _strideWant = 0f;
            if (_step > 0.001f) _stepPhase = Mathf.Repeat(_stepPhase + 2.1f * dt, Mathf.PI * 2f);
            bool upright = _move != TitanMove.Fall;
            TitanPose.Overlay(_solve, upright ? _clock : 0f, upright ? _gazeYaw : 0f, upright ? _gazePitch : 0f, _stepPhase, _step, _stride * _step);
            TitanPose.Solve(_solve, _pos, _rot);

            if (_move == TitanMove.Fall) Falling(t);
            float swell = 1f + 0.12f * _beat + 0.1f * _flash[(int)TitanPart.Heart];
            for (int i = 0; i < BoneCount; i++)
            {
                _bone[i].localPosition = _pos[i] + _scatter[i];
                _bone[i].localRotation = _rot[i];
            }
            _bone[(int)TitanBone.Heart].localScale = new Vector3(swell, swell, swell);
            _bone[(int)TitanBone.Head].localScale = new Vector3(HeadSize, HeadSize, HeadSize);
            if (_move == TitanMove.Fall && t >= 1f) Dissolve(dt);
            Transform head = _bone[(int)TitanBone.Head];
            Vector3 tip = TitanPose.HornTipR;
            float a = head.TransformPoint(tip).y, b = head.TransformPoint(new Vector3(-tip.x, tip.y, tip.z)).y;
            float c = _bone[(int)TitanBone.Chest].TransformPoint(new Vector3(0f, 5.9f, -2.7f)).y;
            _high = Mathf.Max(a, Mathf.Max(b, c));
        }

        private float _dissolve;

        /// <summary>
        /// When it has come apart, limb after limb turns to light and is gone, and the slabs sink: the ground is free for what it
        /// leaves behind. Its chest and its heart go last.
        /// </summary>
        private void Dissolve(float dt)
        {
            if (_dissolve <= 0f)
                for (int s = 0; s < MostSlabs; s++)
                    if (_slab[s] != null) { _slabVel[s] = Vector3.zero; _slabAge[s] = Mathf.Max(_slabAge[s], 14f); }
            float before = _dissolve;
            _dissolve += dt;
            for (int i = 0; i < BoneCount; i++)
            {
                bool core = i == (int)TitanBone.Chest || i == (int)TitanBone.Heart;
                float from = core ? 1.05f : 0.06f * ((i * 7) % BoneCount), u = Mathf.Clamp01((_dissolve - from) / 0.8f);
                if (u <= 0f) continue;
                if (before <= from) HeartFx.LimbToLight(_bone[i].position, core ? 2f : 1f);
                float left = Mathf.Max(0.001f, 1f - u * u);
                // Head and heart get their size anew in every frame, the others keep what they had.
                if (i == (int)TitanBone.Head || i == (int)TitanBone.Heart) _bone[i].localScale *= left;
                else _bone[i].localScale = new Vector3(left, left, left);
                _bone[i].localPosition += Vector3.up * (1.6f * u);
                if (u >= 1f && _boneRend[i] != null) _boneRend[i].enabled = false;
            }
        }

        /// <summary>The fall: the horns drop first, the light leaves from the head down, and on the ground the body comes apart.</summary>
        private void Falling(float t)
        {
            _dark = Mathf.Clamp01((t - 0.12f) / 0.5f);
            if (t > 0.12f) Break(TitanPart.CrownL);
            if (t > 0.16f) Break(TitanPart.CrownR);
            if (t < 0.86f) return;
            for (int p = 0; p < Plates; p++) Break((TitanPart)p);
            float apart = QMath.Smooth01((t - 0.86f) / 0.14f);
            for (int i = 0; i < BoneCount; i++)
            {
                Vector3 rest = TitanPose.Rest(i);
                float side = rest.x > 0.1f ? 1f : rest.x < -0.1f ? -1f : 0f;
                _scatter[i] = new Vector3(side * 0.9f + 0.3f * Mathf.Sin(i * 2.3f), -0.25f * (i % 3), 0.6f * Mathf.Sin(i * 1.7f) + rest.y * 0.06f) * apart;
            }
        }

        private void Colour()
        {
            float dt = Time.deltaTime;
            switch (_phase)
            {
                case 1: _glowWant = new Color(0.27f, 0.80f, 0.95f); break;
                case 2: _glowWant = new Color(1f, 0.76f, 0.38f); break;
                default: _glowWant = Color.Lerp(new Color(0.66f, 0.36f, 1f), new Color(1f, 0.68f, 0.28f), _beat); break;
            }
            _glow = Color.Lerp(_glow, _glowWant, QMath.Damp(3f, dt));
            Color lin = _glow.linear;
            float b = _beat;
            if (_ownCrystal)
            {
                _crystal.SetColor(EmissionId, lin * (0.30f + 0.30f * b));
                _crystal.SetColor(HeartColorId, lin * (1.0f + 1.8f * b));
                _crystal.SetColor(HotColorId, lin * (1.6f + 2.6f * b));
            }
            float alive = 1f - _dark, pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 4.2f);
            // Bright enough to bloom, dark enough to keep their colour: above about three they turn white in the grade.
            Glow(_raw, lin * ((1.0f + 0.7f * b) * alive));
            Glow(_rawHot, Color.Lerp(lin, Color.white, 0.06f) * ((1.7f + 1.5f * pulse + 0.6f * b) * alive));
            Glow(_heart, Color.Lerp(lin, Color.white, 0.08f) * ((_phase == 3 ? 3.6f + 2f * pulse : 2.4f) + 1.4f * b) * alive);
            if (_light != null)
            {
                _light.color = _glow;
                _light.intensity = (4f + 4f * b + (_phase == 3 ? 3f : 0f)) * alive;
            }
            Mark();
            if (_dark <= 0f && !_darkened) return;
            // The light leaves bone by bone; blocks are used only in the fall.
            _darkened = _dark > 0f;
            for (int i = 0; i < BoneCount; i++)
            {
                if (_boneRend[i] == null) continue;
                if (!_darkened) { _boneRend[i].SetPropertyBlock(null); continue; }
                float left = 1f - Mathf.Clamp01(_dark * 2.2f - DarkOrder[i] * 1.2f);
                _block.Clear();
                _block.SetColor(EmissionId, lin * 0.10f * left);
                _block.SetColor(HeartColorId, lin * 0.7f * left);
                _block.SetColor(HotColorId, lin * 1.2f * left);
                _boneRend[i].SetPropertyBlock(_block);
            }
        }

        private bool _darkened;

        private void Glow(Material m, Color light)
        {
            if (m == null) return;
            m.SetColor(EmissionId, light);
            m.SetColor(BaseColorId, new Color(light.r * 0.08f, light.g * 0.08f, light.b * 0.08f, 1f));
        }

        /// <summary>
        /// What can be broken now burns brighter and beats: in phase 1 the crown and the shoulders (while they stand), in
        /// phase 2 the chest, in phase 3 only the heart. The seams of those bones change to the marked light.
        /// </summary>
        private void Mark()
        {
            int mask = 0;
            if (_phase == 1)
            {
                if (!_broken[(int)TitanPart.CrownL] || !_broken[(int)TitanPart.CrownR]) mask |= 1 << (int)TitanBone.Head;
                if (!_broken[(int)TitanPart.ShoulderL]) mask |= 1 << (int)TitanBone.UpperArmL;
                if (!_broken[(int)TitanPart.ShoulderR]) mask |= 1 << (int)TitanBone.UpperArmR;
            }
            else if (_phase == 2 && !_broken[(int)TitanPart.Chest]) mask |= 1 << (int)TitanBone.Chest;
            if (mask == _marked) return;
            _marked = mask;
            for (int i = 0; i < BoneCount; i++)
                if (_boneRend[i] != null) _boneRend[i].sharedMaterials = (mask & (1 << i)) != 0 ? _hot[i] : _calm[i];
        }

        /// <summary>A struck part jumps a little and lights up for a moment.</summary>
        private void Flashes(float dt)
        {
            for (int p = 0; p < PartCount; p++)
            {
                if (_flash[p] <= 0f && !_flashed[p]) continue;
                _flash[p] = Mathf.MoveTowards(_flash[p], 0f, dt * 4f);
                bool plate = p < Plates && !_broken[p] && _plate[p] != null;
                MeshRenderer r = plate ? _plateRend[p] : null;
                if (plate)
                {
                    float k = 1f + 0.05f * _flash[p];
                    _plate[p].transform.localScale = new Vector3(k, k, k);
                }
                if (r != null)
                {
                    if (_flash[p] > 0f)
                    {
                        _block.Clear();
                        _block.SetColor(EmissionId, _glow.linear * (2.5f * _flash[p]));
                        r.SetPropertyBlock(_block);
                    }
                    else r.SetPropertyBlock(null);
                }
                _flashed[p] = _flash[p] > 0f;
            }
        }

        /// <summary>Loose slabs: thrown, fall, lie twelve seconds, sink and are gone.</summary>
        private void Slabs(float dt)
        {
            float ground = transform.position.y + 0.2f;
            for (int s = 0; s < MostSlabs; s++)
            {
                Transform t = _slab[s];
                if (t == null) continue;
                _slabAge[s] += dt;
                Vector3 p = t.position;
                if (_slabAge[s] > 14f)
                {
                    p.y -= 0.7f * dt;
                    t.position = p;
                    if (_slabAge[s] > 16.5f) { Destroy(t.gameObject); _slab[s] = null; }
                    continue;
                }
                Vector3 v = _slabVel[s];
                if (v.sqrMagnitude <= 0f) continue;
                v.y -= Gravity * dt;
                p += v * dt;
                t.Rotate(_slabSpin[s] * dt, Space.Self);
                if (p.y <= ground && v.y < 0f)
                {
                    p.y = ground;
                    if (v.y > -4f)
                    {
                        v = Vector3.zero;
                        // It comes to rest lying flat.
                        Vector3 f = t.forward;
                        f.y = 0f;
                        t.rotation = Quaternion.AngleAxis(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, Vector3.up);
                        _slabAge[s] = Mathf.Max(_slabAge[s], 2f);
                    }
                    else
                    {
                        v = new Vector3(v.x * 0.45f, -v.y * 0.28f, v.z * 0.45f);
                        _slabSpin[s] *= 0.5f;
                    }
                }
                _slabVel[s] = v;
                t.position = p;
            }
        }

        private void OnDestroy()
        {
            for (int s = 0; s < MostSlabs; s++) if (_slab[s] != null) Destroy(_slab[s].gameObject);
            if (_ownCrystal && _crystal != null) Destroy(_crystal);
            if (_ownRaw && _raw != null) Destroy(_raw);
            if (_rawHot != null) Destroy(_rawHot);
            if (_ownBronze && _bronze != null) Destroy(_bronze);
            if (_ownHeart && _heart != null) Destroy(_heart);
        }
    }
}
