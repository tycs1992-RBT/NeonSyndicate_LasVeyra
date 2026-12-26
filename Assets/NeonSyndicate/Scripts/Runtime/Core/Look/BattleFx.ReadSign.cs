using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plate on the forearm of an enemy that knows a hand move. It grows at once, Block lets it ring, Flash only shows it,
    /// Break lets it crack and fly apart, Drop lets it melt away quietly. It never says a word: the picture on it is the move.
    /// </summary>
    public sealed class ReadSign
    {
        internal enum Phase { Free, Stand, Drop }

        internal Transform T;
        internal MeshFilter Sign;
        internal MeshRenderer SlabR, RimR, SignR;
        internal NpcController Who;
        internal Transform Bone;
        internal WarFamily Family;
        internal Phase State;
        internal float Born, HitAt, GoneAt, Side;
        internal int Stamp;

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
        private const int ReadCap = ReadRules.MostPlates + 4;
        private const float ReadGrow = 0.26f, ReadFade = 0.22f;

        private static readonly ReadSign[] _reads = new ReadSign[ReadCap];
        private static readonly Material[] _readLight = new Material[Families], _readHot = new Material[Families];

        private static void ResetReads()
        {
            for (int i = 0; i < ReadCap; i++) _reads[i] = null;
            for (int i = 0; i < Families; i++) { _readLight[i] = null; _readHot[i] = null; }
        }

        private static Mesh ReadMesh(ReadSignShapes.Faces f) { return Bake(f.Points, f.Normals, f.Tris); }

        private static Material ReadLight(WarFamily f, bool hot)
        {
            Material[] list = hot ? _readHot : _readLight;
            int i = (int)f & 3;
            if (list[i] == null)
            {
                Color c = hot ? BattleFxFamilyRules.SignHot(f) : BattleFxFamilyRules.SignLight(f);
                float b = hot ? 2.2f : 1.7f;
                list[i] = PowerFx.Laid(LightMat("Read sign " + (hot ? "hot " : "") + f, new Color(c.r * b, c.g * b, c.b * b, 1f), null));
            }
            return list[i];
        }

        /// <summary>A plate grows on the arm of this enemy: the picture of the move in the player's family colour. Null when there is no room.</summary>
        internal static ReadSign Read(NpcController n, ReadShape shape, WarFamily mine)
        {
            if (Root == null || n == null) return null;
            ReadSign s = null;
            for (int i = 0; i < ReadCap && s == null; i++)
            {
                if (_reads[i] == null || _reads[i].T == null) _reads[i] = MakeRead();
                if (_reads[i].State == ReadSign.Phase.Free) s = _reads[i];
            }
            if (s == null) return null;
            HumanoidRig rig = n.Rig;
            // The warder wears a pane on his left arm, the others hold theirs up in front.
            bool right = n.CrewKind == CrewKind.Warder;
            s.Who = n;
            s.Bone = rig == null ? null : right ? rig.ForearmR : rig.ForearmL;
            s.Side = right ? 1f : -1f;
            s.Family = mine;
            s.State = ReadSign.Phase.Stand;
            s.Born = Time.time;
            s.HitAt = -9f;
            s.GoneAt = float.MaxValue;
            s.Sign.sharedMesh = Kept("read sign " + shape, () => ReadMesh(ReadSignShapes.Sign(shape)));
            s.RimR.sharedMaterial = ReadLight(mine, false);
            s.SignR.sharedMaterial = ReadLight(mine, true);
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
            s.SlabR = Part("Slab", s.T, Kept("read slab", () => ReadMesh(ReadSignShapes.Slab())), Stone(WarFamily.Void));
            s.RimR = Part("Rim", s.T, Kept("read rim", () => ReadMesh(ReadSignShapes.Rim())), null);
            s.SignR = Part("Sign", s.T, null, null);
            s.Sign = s.SignR.GetComponent<MeshFilter>();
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
                PlaceRead(_reads[i], cam);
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
            float far = flat.magnitude;
            flat = far < 0.01f ? s.Who.transform.forward : flat / far;
            // Held up at the height of the chest: a hanging arm would carry it down to the hip.
            at = new Vector3(Mathf.Lerp(chest.x, at.x, 0.8f), Mathf.Clamp(at.y, chest.y - 0.12f, chest.y + 0.35f), Mathf.Lerp(chest.z, at.z, 0.8f)) + flat * 0.34f;
            float hit = now - s.HitAt, kick = hit < 0.32f ? 1f - hit / 0.32f : 0f, grow = Mathf.Clamp01(age / ReadGrow);
            // Out of the arm with a small swing past its size, then still.
            float size = grow < 1f ? Mathf.Sin(grow * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f) : 1f;
            size *= Mathf.Lerp(0.50f, 0.78f, Mathf.InverseLerp(4f, 16f, far)) * (1f + 0.35f * kick) * (1f - gone) * (Calm ? 0.85f : 1f);
            Quaternion turn = Quaternion.LookRotation((at - eye).normalized, Vector3.up);
            s.T.SetPositionAndRotation(at + flat * (0.12f * kick), turn * Quaternion.Euler(0f, s.Side * 10f * (1f - grow), Mathf.Sin(now * 2.1f + s.Born) * 2.5f + kick * 14f * Mathf.Sin(hit * 60f)));
            s.T.localScale = Vector3.one * Mathf.Max(0.001f, size);
            Material rim = ReadLight(s.Family, kick > 0.35f);
            if (s.RimR.sharedMaterial != rim) s.RimR.sharedMaterial = rim;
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
            Ring(s.Family, at, way, 0.25f, 1.15f, 0.12f, 0.26f, true);
            Ring(s.Family, at, way, 0.15f, 0.75f, 0.07f, 0.34f, false);
            Motes(s.Family, at, way, 6f, 0.9f, 0.05f, 0.25f, Calm ? 4 : 9);
            Glint(at + way * 0.3f, s.Family, 3f, 5f, 0.14f);
        }

        internal static void ReadBreak(ReadSign s, Vector3 way)
        {
            if (s == null || s.State == ReadSign.Phase.Free || Root == null) return;
            Vector3 at = s.T.position, on = way.sqrMagnitude < 1e-4f ? s.T.forward : way.normalized;
            Shards(WarFamily.Void, at, on + Vector3.up * 0.5f, 6f, 0.9f, 0.13f, 0.8f, Calm ? 5 : 9);
            Shards(s.Family, at, on + Vector3.up * 0.6f, 7.5f, 0.9f, 0.13f, 0.8f, Calm ? 7 : 14);
            Ring(s.Family, at, -on, 0.3f, 1.6f, 0.14f, 0.32f, true);
            Motes(s.Family, at, on + Vector3.up, 6f, 1f, 0.06f, 0.5f, Calm ? 5 : 12);
            Glint(at, s.Family, 4f, 6f, 0.18f);
            FreeRead(s);
        }
    }
}
