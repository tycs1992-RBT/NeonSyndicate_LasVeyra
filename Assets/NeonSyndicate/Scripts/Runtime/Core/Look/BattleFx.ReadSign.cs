using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plate on the forearm of an enemy that knows a hand move. It grows at once, Block lets it ring, Flash only shows it,
    /// Break lets it crack and fly apart in its own pieces, Drop lets it melt away quietly. It never says a word: the picture on
    /// it is the move, a bright one is the move he waits for, a dull one means that he has just used it up.
    /// </summary>
    public sealed class ReadSign
    {
        internal enum Phase { Free, Stand, Drop, Fly }

        internal Transform T;
        internal MeshFilter SlabF, RimF, SignF;
        internal MeshRenderer RimR, SignR;
        internal Mesh SlabFly, RimFly;
        internal CharacterBase Who;
        internal Transform Bone;
        internal WarFamily Family;
        internal Phase State;
        internal float Born, HitAt, GoneAt, Side, Dull;

        /// <summary>False while the move he knows would go through (he has just blocked one).</summary>
        public bool Ready = true;

        public void Block(Vector3 toHim) { BattleFx.ReadBlock(this, toHim); }
        public void Flash() { HitAt = Time.time; }
        public void Break(Vector3 way) { BattleFx.ReadBreak(this, way); }
        public void Drop()
        {
            if (State != Phase.Stand) return;
            State = Phase.Drop;
            GoneAt = Time.time;
        }
    }

    public static partial class BattleFx
    {
        private const int ReadCap = ReadRules.MostPlates + 6;
        private const float ReadGrow = 0.26f, ReadFade = 0.22f, ReadFlies = 0.6f;

        private static readonly ReadSign[] _reads = new ReadSign[ReadCap];
        /// <summary>For each family: dull, the rim, the picture on it, and everything while it rings.</summary>
        private static readonly Material[] _readLight = new Material[Families * 4];
        private static readonly List<Vector3> _flyPoints = new List<Vector3>(128), _flyNormals = new List<Vector3>(128);
        private static ReadSignShapes.Faces _slabFaces, _rimFaces;

        private static void ResetReads()
        {
            for (int i = 0; i < ReadCap; i++) _reads[i] = null;
            for (int i = 0; i < _readLight.Length; i++) _readLight[i] = null;
            _slabFaces = _rimFaces = null;
        }

        private static Mesh ReadMesh(ReadSignShapes.Faces f) { return Bake(f.Points, f.Normals, f.Tris); }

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

        /// <summary>A plate grows on the arm of this enemy: the picture of the move in the player's family colour. Null when there is no room.</summary>
        internal static ReadSign Read(CharacterBase who, bool rightArm, ReadShape shape, WarFamily mine)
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
            s.Bone = rig == null ? null : rightArm ? rig.ForearmR : rig.ForearmL;
            s.Side = rightArm ? 1f : -1f;
            s.Family = mine;
            s.State = ReadSign.Phase.Stand;
            s.Ready = true;
            s.Dull = 0f;
            s.Born = Time.time;
            s.HitAt = -9f;
            s.GoneAt = float.MaxValue;
            s.SlabF.sharedMesh = Kept("read slab", () => ReadMesh(ReadSignShapes.Slab()));
            s.RimF.sharedMesh = Kept("read rim", () => ReadMesh(ReadSignShapes.Rim()));
            s.SignF.sharedMesh = Kept("read sign " + shape, () => ReadMesh(ReadSignShapes.Sign(shape)));
            s.SignR.enabled = true;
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
            s.SlabF = Part("Slab", s.T, null, Stone(WarFamily.Void)).GetComponent<MeshFilter>();
            s.RimR = Part("Rim", s.T, null, null);
            s.RimF = s.RimR.GetComponent<MeshFilter>();
            s.SignR = Part("Sign", s.T, null, null);
            s.SignF = s.SignR.GetComponent<MeshFilter>();
            go.SetActive(false);
            return s;
        }

        private static void StepReads(float dt)
        {
            Camera cam = null;
            for (int i = 0; i < ReadCap; i++)
            {
                if (_reads[i] == null || _reads[i].State == ReadSign.Phase.Free) continue;
                if (cam == null) cam = Camera.main;
                if (_reads[i].State == ReadSign.Phase.Fly) FlyRead(_reads[i]);
                else
                {
                    _reads[i].Dull = Mathf.MoveTowards(_reads[i].Dull, _reads[i].Ready ? 0f : 1f, dt * 5f);
                    PlaceRead(_reads[i], cam);
                }
            }
        }

        /// <summary>The plate stands before his forearm, turned to the camera, a hand's breadth out from the body so that nothing hides it.</summary>
        private static void PlaceRead(ReadSign s, Camera cam)
        {
            if (s.T == null) return;
            float now = Time.time, age = now - s.Born, gone = s.State == ReadSign.Phase.Drop ? (now - s.GoneAt) / ReadFade : 0f;
            if (s.Who == null || gone >= 1f || cam == null)
            {
                FreeRead(s);
                return;
            }
            Vector3 chest = s.Who.ChestPosition, at = s.Bone != null ? s.Bone.position : chest, eye = cam.transform.position;
            Vector3 flat = new Vector3(eye.x - chest.x, 0f, eye.z - chest.z);
            float far = flat.magnitude, wide = Mathf.Max(0f, s.Who.BodyRadius - 0.4f);
            flat = far < 0.01f ? s.Who.transform.forward : flat / far;
            // Held up at the height of the chest: a hanging arm would carry it down to the hip. A big body wears it farther out.
            at = new Vector3(Mathf.Lerp(chest.x, at.x, 0.8f), Mathf.Clamp(at.y, chest.y - 0.12f, chest.y + 0.35f + wide), Mathf.Lerp(chest.z, at.z, 0.8f)) + flat * (0.34f + wide);
            float hit = now - s.HitAt, kick = hit < 0.32f ? 1f - hit / 0.32f : 0f, grow = Mathf.Clamp01(age / ReadGrow), dull = s.Dull * (1f - kick);
            // Out of the arm with a small swing past its size, then still. Used up it hangs lower and smaller.
            float size = grow < 1f ? Mathf.Sin(grow * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f) : 1f;
            size *= Mathf.Lerp(0.50f, 0.78f, Mathf.InverseLerp(4f, 16f, far)) * (1f + 0.35f * kick) * (1f - 0.18f * dull) * (1f - gone) * (Calm ? 0.85f : 1f) * (1f + Mathf.Min(1.6f, wide));
            Quaternion turn = Quaternion.LookRotation((at - eye).normalized, Vector3.up);
            s.T.SetPositionAndRotation(at + flat * (0.12f * kick) + Vector3.down * (0.12f * dull),
                turn * Quaternion.Euler(0f, s.Side * 10f * (1f - grow), Mathf.Sin(now * 2.1f + s.Born) * 2.5f + s.Side * 16f * dull + kick * 14f * Mathf.Sin(hit * 60f)));
            s.T.localScale = Vector3.one * Mathf.Max(0.001f, size);
            bool rings = kick > 0.35f, low = dull > 0.5f;
            Paint(s.RimR, ReadLight(s.Family, rings ? 3 : low ? 0 : 1));
            Paint(s.SignR, ReadLight(s.Family, rings ? 3 : low ? 0 : 2));
        }

        private static void Paint(MeshRenderer r, Material m) { if (r.sharedMaterial != m) r.sharedMaterial = m; }

        /// <summary>The broken plate: its eight pieces tumble away from the blow and shrink.</summary>
        private static void FlyRead(ReadSign s)
        {
            float t = Time.time - s.GoneAt;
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
            s.Bone = null;
            if (s.T != null) s.T.gameObject.SetActive(false);
        }

        internal static void ReadBlock(ReadSign s, Vector3 toHim)
        {
            if (s == null || s.State != ReadSign.Phase.Stand || Root == null) return;
            s.HitAt = Time.time;
            Vector3 at = s.T.position, way = toHim.sqrMagnitude < 1e-4f ? -s.T.forward : toHim.normalized;
            Ring(s.Family, at, way, 0.25f, 1.05f, 0.09f, 0.26f, false);
            Ring(s.Family, at, way, 0.15f, 0.75f, 0.07f, 0.34f, false);
            Motes(s.Family, at, way, 6f, 0.9f, 0.05f, 0.25f, Calm ? 4 : 9);
            Glint(at + way * 0.3f, s.Family, 3f, 5f, 0.14f);
        }

        internal static void ReadBreak(ReadSign s, Vector3 way)
        {
            if (s == null || s.State == ReadSign.Phase.Free || s.State == ReadSign.Phase.Fly || Root == null) return;
            Vector3 at = s.T.position, on = way.sqrMagnitude < 1e-4f ? s.T.forward : way.normalized;
            if (_slabFaces == null) _slabFaces = ReadSignShapes.Slab();
            if (_rimFaces == null) _rimFaces = ReadSignShapes.Rim();
            if (s.SlabFly == null) s.SlabFly = FlyMesh(_slabFaces);
            if (s.RimFly == null) s.RimFly = FlyMesh(_rimFaces);
            s.State = ReadSign.Phase.Fly;
            s.GoneAt = Time.time;
            s.SlabF.sharedMesh = s.SlabFly;
            s.RimF.sharedMesh = s.RimFly;
            s.SignR.enabled = false;
            Paint(s.RimR, ReadLight(s.Family, 3));
            FlyRead(s);
            Shards(WarFamily.Void, at, on + Vector3.up * 0.5f, 6f, 0.9f, 0.11f, 0.7f, Calm ? 3 : 6);
            Shards(s.Family, at, on + Vector3.up * 0.6f, 7.5f, 0.9f, 0.11f, 0.7f, Calm ? 5 : 12);
            Ring(s.Family, at, -on, 0.3f, 1.5f, 0.11f, 0.32f, false);
            Motes(s.Family, at, on + Vector3.up, 6f, 1f, 0.06f, 0.5f, Calm ? 5 : 12);
            Glint(at, s.Family, 4f, 6f, 0.18f);
        }
    }
}
