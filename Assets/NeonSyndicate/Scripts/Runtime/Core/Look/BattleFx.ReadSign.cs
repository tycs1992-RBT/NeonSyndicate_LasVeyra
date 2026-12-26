using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plates on the forearms of an enemy that knows a hand move, one on each arm; he holds them up before him while he waits
    /// for that move. They grow at once, Block lets them flash and the blow slide off, Flash only shows them, Break lets them
    /// burst in big pieces, Drop lets them melt away quietly. They never say a word: the picture on them is the move, a bright one
    /// is the move he waits for, a dull one means that he has just used it up.
    /// </summary>
    public sealed class ReadSign
    {
        internal enum Phase { Free, Stand, Drop, Fly }

        internal Transform T;
        internal MeshFilter SlabF, RimF, SignF, SlideF;
        internal MeshRenderer SlabR, RimR, SignR, SlideR;
        internal Mesh SlabFly, RimFly;
        internal CharacterBase Who;
        internal NpcController Man;
        internal Transform Bone, Hand;
        internal WarFamily Family;
        internal Phase State;
        internal float Born, HitAt, GoneAt, Side, Dull, Lift, SlideTo;
        /// <summary>The plate on his other arm. Only the first one of a pair has it and moves the arms.</summary>
        internal ReadSign Twin;
        internal bool Second;
        /// <summary>Where the plate sat on his body when it broke, seen from his chest.</summary>
        internal Vector3 Off;

        /// <summary>False while the move he knows would go through (he has just blocked one).</summary>
        public bool Ready = true;

        public void Block(Vector3 toHim) { BattleFx.ReadBlock(this, toHim); }
        public void Flash()
        {
            HitAt = Time.time;
            if (Twin != null) Twin.HitAt = Time.time;
        }
        public void Break(Vector3 way) { BattleFx.ReadBreak(this, way); }
        public void Drop()
        {
            if (State != Phase.Stand) return;
            State = Phase.Drop;
            GoneAt = Time.time;
            if (Twin != null) Twin.Drop();
        }
    }

    public static partial class BattleFx
    {
        private const int ReadCap = 2 * ReadRules.MostPlates + 8;
        private const float ReadGrow = 0.26f, ReadFade = 0.22f, ReadFlies = 0.6f, ReadHit = 0.34f;

        private static readonly ReadSign[] _reads = new ReadSign[ReadCap];
        /// <summary>For each family: dull, the rim, the picture on it, and everything while it rings.</summary>
        private static readonly Material[] _readLight = new Material[Families * 4];
        private static readonly List<Vector3> _flyPoints = new List<Vector3>(128), _flyNormals = new List<Vector3>(128);

        /// <summary>The light in the chest of somebody who stands open.</summary>
        private sealed class OpenChest
        {
            public CharacterBase Who;
            public CaughtLook Look;
            public float From, Until;
        }

        private static readonly OpenChest[] _chests = new OpenChest[6];
        private static ReadSignShapes.Faces _slabFaces, _rimFaces;

        private static void ResetReads()
        {
            for (int i = 0; i < ReadCap; i++) _reads[i] = null;
            for (int i = 0; i < _readLight.Length; i++) _readLight[i] = null;
            for (int i = 0; i < _chests.Length; i++) _chests[i] = null;
            _slabFaces = _rimFaces = null;
        }

        private static Mesh ReadMesh(ReadSignShapes.Faces f) { return Bake(f.Points, f.Normals, f.Tris); }

        private static Mesh ReadSlab() { return Kept("read slab", () => ReadMesh(ReadSignShapes.Slab())); }

        private static Mesh ReadRim() { return Kept("read rim", () => ReadMesh(ReadSignShapes.Rim())); }

        private static Mesh ReadPicture(ReadShape shape) { return Kept("read sign " + shape, () => ReadMesh(ReadSignShapes.Sign(shape))); }

        /// <summary>His colour in four strengths: 0 dull, 1 the rim, 2 the picture, 3 ringing. Laid over the picture, so it stays a colour by day.</summary>
        private static Material ReadLight(WarFamily f, int strength)
        {
            int i = ((int)f & 3) * 4 + strength;
            if (_readLight[i] == null)
            {
                Color c = ReadSignShapes.Paint(BattleFxFamilyRules.SignLight(f), BattleFxFamilyRules.SignHot(f), f, strength);
                _readLight[i] = PowerFx.Laid(LightMat("Read sign " + strength + " " + f, new Color(c.r, c.g, c.b, 1f), null));
            }
            return _readLight[i];
        }

        /// <summary>Plates grow on both forearms of this enemy: the picture of the move in the player's family colour. Null when there is no room.</summary>
        internal static ReadSign Read(CharacterBase who, bool rightArm, ReadShape shape, WarFamily mine)
        {
            ReadSign s = OneRead(who, rightArm, shape, mine);
            // A creature has no forearms: it wears one plate before its chest.
            if (s == null || who.Rig == null) return s;
            s.Twin = OneRead(who, !rightArm, shape, mine);
            if (s.Twin != null) s.Twin.Second = true;
            return s;
        }

        private static ReadSign OneRead(CharacterBase who, bool rightArm, ReadShape shape, WarFamily mine)
        {
            if (Root == null || who == null) return null;
            ReadSign s = null;
            for (int i = 0; i < ReadCap && s == null; i++)
            {
                if (_reads[i] == null || _reads[i].T == null) _reads[i] = MakeRead();
                if (_reads[i].State == ReadSign.Phase.Free) s = _reads[i];
            }
            if (s == null) return null;
            HumanoidRig rig = who.Rig;
            s.Who = who;
            s.Man = who as NpcController;
            s.Twin = null;
            s.Second = false;
            s.Lift = 0f;
            s.Bone = rig == null ? null : rightArm ? rig.ForearmR : rig.ForearmL;
            s.Hand = rig == null ? null : rightArm ? rig.HandR : rig.HandL;
            s.Side = rightArm ? 1f : -1f;
            s.Family = mine;
            s.State = ReadSign.Phase.Stand;
            s.Ready = true;
            s.Dull = 0f;
            s.Born = Time.time;
            s.HitAt = -9f;
            s.GoneAt = float.MaxValue;
            s.SlabF.sharedMesh = ReadSlab();
            s.RimF.sharedMesh = ReadRim();
            s.SignF.sharedMesh = ReadPicture(shape);
            s.SignR.enabled = true;
            s.SlideR.enabled = false;
            s.SlideF.sharedMesh = SlideMesh(mine);
            Paint(s.SlabR, Stone(WarFamily.Void));
            s.T.gameObject.SetActive(true);
            PlaceRead(s, Camera.main);
            Inward(mine, s.T.position, 0.7f, Calm ? 5 : 10, 0.06f);
            return s;
        }

        private static ReadSign MakeRead()
        {
            GameObject go = new GameObject("Read plate");
            go.transform.SetParent(_root, false);
            ReadSign s = new ReadSign { T = go.transform };
            s.SlabR = Part("Slab", s.T, null, Stone(WarFamily.Void));
            s.SlabF = s.SlabR.GetComponent<MeshFilter>();
            s.RimR = Part("Rim", s.T, null, null);
            s.RimF = s.RimR.GetComponent<MeshFilter>();
            s.SignR = Part("Sign", s.T, null, null);
            s.SignF = s.SignR.GetComponent<MeshFilter>();
            s.SlideR = Part("Slide", _root, null, BallMat);
            s.SlideF = s.SlideR.GetComponent<MeshFilter>();
            s.SlideR.sortingOrder = 4;
            s.SlideR.enabled = false;
            go.SetActive(false);
            return s;
        }

        private static void StepReads(float dt)
        {
            for (int i = 0; i < ReadCap; i++)
            {
                ReadSign s = _reads[i];
                if (s == null || s.State == ReadSign.Phase.Free) continue;
                if (s.State == ReadSign.Phase.Fly) FlyRead(s);
                else s.Dull = Mathf.MoveTowards(s.Dull, s.Ready ? 0f : 1f, dt * 5f);
            }
        }

        /// <summary>
        /// After the pose of every body: whoever knows the move holds both forearms up before his chest, as long as his arms have
        /// nothing else to do, and the plates sit on them. The runner of the lifted arms calls it once a frame.
        /// </summary>
        internal static void HoldReads()
        {
            Camera cam = Camera.main;
            float now = Time.time, dt = GameTime.Paused ? 0f : Time.deltaTime;
            for (int i = 0; i < ReadCap; i++)
            {
                ReadSign s = _reads[i];
                if (s == null || s.Second || (s.State != ReadSign.Phase.Stand && s.State != ReadSign.Phase.Drop)) continue;
                if (s.Twin != null) s.Twin.Ready = s.Ready;
                if (s.Man != null && s.Man.Rig != null && s.Man.Anim != null)
                {
                    bool up = s.State == ReadSign.Phase.Stand && s.Man.ArmsFree;
                    // A body that falls belongs to the fall at once.
                    s.Lift = s.Man.IsRagdolled || s.Man.IsDead ? 0f : Mathf.MoveTowards(s.Lift, up ? 1f : 0f, dt / (up ? 0.16f : 0.12f));
                    // A body that keeps the pose of the last frame keeps its lifted arms with it.
                    if (dt > 0f && s.Lift > 0.001f && s.Man.Anim.RestFrame != Time.frameCount)
                        ArmWeapons.GuardArms(s.Man.Rig, s.Man.transform.rotation, Mathf.SmoothStep(0f, 1f, s.Lift), s.SlideTo * 0.20f * Kick(now - s.HitAt));
                }
                if (s.Twin != null && s.Twin.State != ReadSign.Phase.Free) PlaceRead(s.Twin, cam);
                PlaceRead(s, cam);
            }
            for (int i = 0; i < _chests.Length; i++)
            {
                OpenChest c = _chests[i];
                if (c == null || c.Look == null) continue;
                if (now >= c.Until || c.Who == null || c.Who.IsDead || cam == null)
                {
                    c.Look.Off();
                    c.Look = null;
                    c.Who = null;
                    continue;
                }
                Vector3 chest = c.Who.ChestPosition, to = cam.transform.position - chest;
                // It beats like a heart and goes out in the last moment.
                c.Look.Size = 1.15f * (1f + 0.22f * Mathf.Max(0f, Mathf.Sin((now - c.From) * 11f))) * Mathf.Clamp01((c.Until - now) / 0.2f + 0.05f);
                c.Look.Place(chest + to.normalized * (0.28f + 0.5f * Mathf.Max(0f, c.Who.BodyRadius - 0.4f)), now - c.From, 0f);
            }
        }

        /// <summary>How strongly a plate still shakes so long after a blow on it: 1 at once, 0 after a third of a second.</summary>
        private static float Kick(float since) { return since >= 0f && since < ReadHit ? 1f - since / ReadHit : 0f; }

        /// <summary>The plate sits on the forearm between the elbow and the fist, and shows its face to the camera round that arm.</summary>
        private static void PlaceRead(ReadSign s, Camera cam)
        {
            if (s.T == null) return;
            float now = Time.time, age = now - s.Born, gone = s.State == ReadSign.Phase.Drop ? (now - s.GoneAt) / ReadFade : 0f;
            if (s.Who == null || gone >= 1f || cam == null)
            {
                FreeRead(s);
                return;
            }
            Vector3 elbow = s.Bone != null ? s.Bone.position : s.Who.ChestPosition, fist = s.Hand != null ? s.Hand.position : elbow + Vector3.up * 0.25f, arm = fist - elbow, eye = cam.transform.position;
            float wide = Mathf.Max(0f, s.Who.BodyRadius - 0.4f), scale = s.Who.Rig != null ? s.Who.Rig.Scale : 1f;
            arm = arm.sqrMagnitude < 1e-6f ? Vector3.up : arm.normalized;
            // Along the arm, but the picture never lies on its side when the arm hangs or points away.
            Vector3 up = ((arm.y < 0f ? -arm : arm) + Vector3.up * 0.7f).normalized, at = Vector3.Lerp(elbow, fist, 0.66f), face = eye - at;
            float far = face.magnitude;
            face -= up * Vector3.Dot(face, up);
            face = face.sqrMagnitude < 1e-6f ? s.Who.transform.forward : face.normalized;
            at += face * (0.11f * scale + 0.6f * wide + (s.Bone == null ? s.Who.BodyRadius : 0f));
            float hit = now - s.HitAt, kick = Kick(hit), grow = Mathf.Clamp01(age / ReadGrow), dull = s.Dull * (1f - kick);
            // Out of the arm with a small swing past its size, then still. Used up it is smaller.
            float size = grow < 1f ? Mathf.Sin(grow * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f) : 1f;
            size *= Mathf.Lerp(0.54f, 0.80f, Mathf.InverseLerp(5f, 16f, far)) * scale * (1f + 0.28f * kick) * (1f - 0.15f * dull) * (1f - gone) * (Calm ? 0.9f : 1f) * (1f + Mathf.Min(1.6f, wide));
            Quaternion turn = Quaternion.LookRotation(-face, up);
            s.T.SetPositionAndRotation(at + face * (0.10f * kick), turn * Quaternion.Euler(0f, s.Side * 9f, s.Side * 7f * dull + kick * 11f * Mathf.Sin(hit * 60f)));
            s.T.localScale = Vector3.one * Mathf.Max(0.001f, size);
            bool rings = kick > 0.35f, low = dull > 0.5f;
            Paint(s.RimR, ReadLight(s.Family, rings ? 3 : low ? 0 : 1));
            Paint(s.SignR, ReadLight(s.Family, rings ? 3 : low ? 0 : 2));
            if (s.Second || s.SlideTo == 0f) return;
            // The blow slides off: a blade of light that runs over the plate and away to the side.
            bool slides = hit < ReadHit;
            if (s.SlideR.enabled != slides) s.SlideR.enabled = slides;
            if (!slides) { s.SlideTo = 0f; return; }
            float t = hit / ReadHit, run = 1f - (1f - t) * (1f - t);
            Vector3 ahead = cam.transform.forward, way = (s.Who.transform.right * s.SlideTo + Vector3.up * 0.28f + s.Who.transform.forward * -0.35f).normalized;
            way = (way - ahead * Vector3.Dot(way, ahead)).normalized;
            s.SlideR.transform.SetPositionAndRotation(s.Who.ChestPosition - ahead * 0.55f + way * Mathf.Lerp(-0.35f, 1.25f, run), Quaternion.LookRotation(ahead, Vector3.Cross(ahead, way)));
            s.SlideR.transform.localScale = new Vector3(Mathf.Lerp(0.7f, 1.7f, run) * (1f - 0.5f * t), 0.30f * (1f - t) + 0.02f, 1f);
        }

        /// <summary>A blade of light one metre long that points along x: white at its head, his colour behind it.</summary>
        private static Mesh SlideMesh(WarFamily f)
        {
            return Kept("read slide " + f, () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<Color> k = new List<Color>();
                List<int> t = new List<int>();
                Vector3 tail = new Vector3(-0.6f, 0f, 0f), head = new Vector3(0.4f, 0f, 0f), top = new Vector3(0.14f, 0.5f, 0f), low = new Vector3(0.14f, -0.5f, 0f);
                FaceOn(p, k, t, tail, top, head, low, Shade(f, 1, 1f, 0f), Shade(f, 1, 1.3f, 1f), Shade(f, 3, 1.2f, 1f), Shade(f, 1, 1.3f, 1f));
                FaceOn(p, k, t, tail * 0.7f, top * 0.42f, head * 0.94f, low * 0.42f, Shade(f, 3, 1f, 0f), Shade(f, 3, 1.1f, 1f), new Color(1.1f, 1.1f, 1.1f, 1f), Shade(f, 3, 1.1f, 1f));
                return Painted(p, k, t);
            });
        }

        private static void Paint(MeshRenderer r, Material m) { if (r.sharedMaterial != m) r.sharedMaterial = m; }

        /// <summary>The broken plate: its eight pieces burst on his arm, stay there for a moment, and tumble away.</summary>
        private static void FlyRead(ReadSign s)
        {
            float t = Time.time - s.GoneAt;
            // As long as they hang together they go with the arm they sat on.
            if (t < ReadSignShapes.BurstHolds && s.Who != null && s.T != null) s.T.position = s.Who.ChestPosition + s.Off;
            if (t >= ReadFlies || s.T == null)
            {
                FreeRead(s);
                return;
            }
            Fly(_slabFaces, ReadSignShapes.SlabPiece, t, s.SlabFly);
            Fly(_rimFaces, ReadSignShapes.RimPiece, t, s.RimFly);
        }

        private static void Fly(ReadSignShapes.Faces f, int piece, float t, Mesh m)
        {
            if (f == null || m == null) return;
            ReadSignShapes.Fly(f, piece, t, ReadFlies, _flyPoints, _flyNormals);
            m.SetVertices(_flyPoints);
            m.SetNormals(_flyNormals);
        }

        private static Mesh FlyMesh(ReadSignShapes.Faces f)
        {
            Mesh m = ReadMesh(f);
            m.MarkDynamic();
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            return m;
        }

        private static void FreeRead(ReadSign s)
        {
            s.State = ReadSign.Phase.Free;
            s.Who = null;
            s.Man = null;
            s.Bone = null;
            s.Hand = null;
            s.Twin = null;
            s.SlideTo = 0f;
            if (s.SlideR != null) s.SlideR.enabled = false;
            if (s.T != null) s.T.gameObject.SetActive(false);
        }

        internal static void ReadBlock(ReadSign s, Vector3 toHim)
        {
            if (s == null || s.State != ReadSign.Phase.Stand || Root == null) return;
            s.Flash();
            // To the side of the arm that takes it, his left or his right.
            s.SlideTo = s.Side;
            Vector3 at = s.T.position, way = toHim.sqrMagnitude < 1e-4f ? -s.T.forward : toHim.normalized;
            Ring(s.Family, at, way, 0.25f, 1.05f, 0.09f, 0.26f, false);
            Ring(s.Family, at, way, 0.15f, 0.75f, 0.07f, 0.34f, false);
            Vector3 off = s.Who != null ? s.Who.transform.right * s.Side + Vector3.up * 0.3f : way;
            Shards(s.Family, at, off, 9f, 0.22f, 0.08f, 0.35f, Calm ? 4 : 8);
            Motes(s.Family, at, off, 11f, 0.25f, 0.06f, 0.3f, Calm ? 6 : 14);
            Glint(at + way * 0.3f, s.Family, 3f, 5f, 0.14f);
        }

        internal static void ReadBreak(ReadSign s, Vector3 way)
        {
            if (s == null || s.State == ReadSign.Phase.Free || s.State == ReadSign.Phase.Fly || Root == null) return;
            Vector3 at = s.T.position, on = way.sqrMagnitude < 1e-4f ? s.T.forward : way.normalized;
            if (s.Twin != null && s.Twin.State != ReadSign.Phase.Free)
            {
                at = (at + s.Twin.T.position) * 0.5f;
                Shatters(s.Twin);
            }
            s.Twin = null;
            Shatters(s);
            // One very short flash as wide as both arms, in the violet of the plates, so that it never hides the pieces for long, and
            // splinters of the dark stone that stay near.
            Camera cam = Camera.main;
            Vector3 eye = cam != null ? (cam.transform.position - at).normalized : -on;
            LinkSign.Flash(at + eye * 0.25f, WarFamily.Void, 1.05f, 0.09f);
            Shards(WarFamily.Void, at, on + Vector3.up * 0.7f, 3.2f, 0.9f, 0.11f, 0.45f, Calm ? 4 : 9);
            Glint(at + eye * 0.5f, WarFamily.Void, 3f, 3.5f, 0.14f);
        }

        /// <summary>One plate comes apart where it sits, in its own colours: the dark stone, and its edges as bright as when it rings.</summary>
        private static void Shatters(ReadSign s)
        {
            if (_slabFaces == null) _slabFaces = ReadSignShapes.Slab();
            if (_rimFaces == null) _rimFaces = ReadSignShapes.Rim();
            if (s.SlabFly == null) s.SlabFly = FlyMesh(_slabFaces);
            if (s.RimFly == null) s.RimFly = FlyMesh(_rimFaces);
            s.State = ReadSign.Phase.Fly;
            s.GoneAt = Time.time;
            s.SlabF.sharedMesh = s.SlabFly;
            s.RimF.sharedMesh = s.RimFly;
            s.SignR.enabled = false;
            s.SlideR.enabled = false;
            Paint(s.SlabR, Stone(WarFamily.Void));
            Paint(s.RimR, ReadLight(s.Family, 3));
            s.Off = s.Who != null ? s.T.position - s.Who.ChestPosition : Vector3.zero;
            s.T.localScale = Vector3.one * Mathf.Max(0.58f, s.T.localScale.x * 1.15f) * (Calm ? 0.85f : 1f);
            FlyRead(s);
        }

        /// <summary>His plate broke: a light in the player's colour burns in his chest for so long, there it hurts him more.</summary>
        internal static void ChestLight(CharacterBase who, WarFamily mine, float seconds)
        {
            if (Root == null || who == null) return;
            int best = 0;
            for (int i = 0; i < _chests.Length; i++)
            {
                if (_chests[i] == null) _chests[i] = new OpenChest();
                if (_chests[i].Look == null || _chests[i].Who == who) { best = i; break; }
                if (_chests[i].Until < _chests[best].Until) best = i;
            }
            OpenChest c = _chests[best];
            if (c.Look != null) c.Look.Off();
            c.Who = who;
            c.From = Time.time;
            c.Until = Time.time + seconds;
            c.Look = Ball(mine, 1.15f);
        }
    }
}
