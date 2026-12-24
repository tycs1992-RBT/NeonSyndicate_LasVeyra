using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The cheap side of breaking crystal bodies, made for hordes: every loose piece, every crystal that grows out of a
    /// body, every stump and every crystal on its way to the gauntlet is one small shape of its family (12 triangles),
    /// and all of one family are drawn together in a single instanced call. Nothing here makes objects in a fight.
    /// </summary>
    public static partial class BattleFx
    {
        private const int PieceCap = 1023, SproutCap = 192, FallCap = 64, QuickCap = 24, BreakLog = 32;

        /// <summary>The sound of a body that has turned to stone, and of a crystal that reaches the gauntlet.</summary>
        private const BattleSounds.Clip ShatterTurnClip = BattleSounds.Clip.Turn, ShatterChimeClip = BattleSounds.Clip.WardHit;

        private struct Shard
        {
            public Vector3 Pos, Vel, Axis, Scale;
            public Quaternion Rot;
            public float Angle, Spin, Age, Life, Floor, Seed;
            public byte Family;
            public bool Down;
        }

        private struct Sprout
        {
            public Vector3 Pos, Scale;
            public Quaternion Rot;
            public float T, Grow, End, Sink;
            public byte Family;
        }

        /// <summary>A body that stands as stone for a moment and then breaks, with or without a real body behind it.</summary>
        private struct Fall
        {
            public bool On, Stump, Gems, Sound;
            public WarFamily Family;
            public ShatterTier Tier;
            public Vector3 Feet, Mid, Blow;
            public float Height, Size, Left;
            public int Quick;
        }

        /// <summary>The parts of one real body whose surfaces were swapped for stone, so they can be given back.</summary>
        private sealed class QuickBody
        {
            public bool Busy;
            public CharacterBase Who;
            public BattleShatterMark Mark;
            public readonly List<Renderer> Parts = new List<Renderer>(12);
            public readonly List<int> Counts = new List<int>(12);
            public readonly List<Material> Own = new List<Material>(24);
        }

        private static readonly Shard[] _sqShard = new Shard[ShatterRules.ShardCap];
        private static readonly Sprout[] _sqSprout = new Sprout[SproutCap];
        private static readonly Fall[] _sqFall = new Fall[FallCap];
        private static readonly QuickBody[] _sqQuick = new QuickBody[QuickCap];
        private static readonly Matrix4x4[][] _sqM = new Matrix4x4[Families][];
        private static readonly Vector4[][] _sqInst = new Vector4[Families][];
        private static readonly MaterialPropertyBlock[] _sqBlock = new MaterialPropertyBlock[Families];
        private static readonly NpcController[] _sqRow = new NpcController[Families];
        private static float _sqRowClock = -1f;
        private static int _sqRowDone;
        private static bool _sqRowFrozen;
        private static readonly int[] _sqCount = new int[Families];
        private static readonly Mesh[] _sqMesh = new Mesh[Families];
        private static readonly Material[] _sqMat = new Material[Families], _sqStone = new Material[Families];
        private static readonly List<Material> _sqMats = new List<Material>(8), _sqFill = new List<Material>(8);
        private static readonly float[] _sqBroke = new float[BreakLog], _sqVoice = new float[ShatterRules.VoiceCap];
        private static int _sqShardTop, _sqShardNext, _sqSproutTop, _sqSproutNext, _sqFalls, _sqBrokeNext, _sqDrawn, _sqAlive;
        private static int _sqDebugLeft, _sqDebugDone;
        private static float _sqDebugClock, _sqDebugEvery;
        private static WarFamily _sqDebugFamily;
        private static Vector3 _sqDebugBase, _sqDebugRight, _sqDebugAhead;

        private static void ResetShatterQuick()
        {
            _sqShardTop = 0;
            _sqShardNext = 0;
            _sqSproutTop = 0;
            _sqSproutNext = 0;
            _sqFalls = 0;
            _sqBrokeNext = 0;
            _sqDrawn = 0;
            _sqAlive = 0;
            _sqDebugLeft = 0;
            _sqDebugDone = 0;
            _sqDebugClock = 0f;
            System.Array.Clear(_sqShard, 0, _sqShard.Length);
            System.Array.Clear(_sqSprout, 0, _sqSprout.Length);
            System.Array.Clear(_sqFall, 0, _sqFall.Length);
            for (int i = 0; i < QuickCap; i++) _sqQuick[i] = null;
            for (int i = 0; i < Families; i++) { _sqMesh[i] = null; _sqMat[i] = null; _sqStone[i] = null; _sqCount[i] = 0; _sqBlock[i] = null; _sqRow[i] = null; }
            _sqRowClock = -1f;
            _sqRowDone = 0;
            _sqRowFrozen = false;
            for (int i = 0; i < _sqBroke.Length; i++) _sqBroke[i] = -100f;
            for (int i = 0; i < _sqVoice.Length; i++) _sqVoice[i] = -100f;
            _sqMats.Clear();
            _sqFill.Clear();
        }

        // ------------------------------------------------------------------ what the tiers need to know

        /// <summary>The stone of a family, looked up once (the look-up itself makes a string).</summary>
        private static Material ShatterStone(WarFamily f)
        {
            int i = (int)f & 3;
            if (_sqStone[i] == null) _sqStone[i] = BodyStone(f);
            return _sqStone[i];
        }

        /// <summary>The same stone for the pieces that are drawn many at once.</summary>
        private static Material ShatterMat(WarFamily f)
        {
            int i = (int)f & 3;
            if (_sqMat[i] == null) _sqMat[i] = ManyStone(f);
            return _sqMat[i];
        }

        private static void NoteBreak()
        {
            _sqBroke[_sqBrokeNext] = Time.time;
            _sqBrokeNext = (_sqBrokeNext + 1) % BreakLog;
        }

        private static int BrokenLastSecond()
        {
            float now = Time.time;
            // After a reload the clock starts again; moments from before would never grow old.
            for (int i = 0; i < _sqBroke.Length; i++) if (_sqBroke[i] > now) _sqBroke[i] = -100f;
            return ShatterRules.Recent(_sqBroke, now, 1f);
        }

        private static int FullBusy()
        {
            int n = 0;
            for (int i = 0; i < _shatters.Count; i++) if (_shatters[i].Busy) n++;
            for (int i = 0; i < _sqFalls; i++) if (_sqFall[i].On && _sqFall[i].Tier == ShatterTier.Full) n++;
            return n;
        }

        private static Vector3 BlowOr(Vector3 blow, Vector3 at)
        {
            if (blow.x * blow.x + blow.z * blow.z > 0.0001f) return ShatterRules.Flat(blow);
            Vector3 from = at - Game.PlayerPosition;
            if (from.x * from.x + from.z * from.z > 0.01f) return ShatterRules.Flat(from);
            return Vector3.forward;
        }

        /// <summary>The shatter sound, at most four within a tenth of a second.</summary>
        private static void ShatterVoice(WarFamily f, Vector3 at, float volume)
        {
            if (!ShatterRules.Allow(_sqVoice, Time.unscaledTime, ShatterRules.VoiceWindow)) return;
            BattleSounds.FamilyPlay(FamilySound.Shatter, f, at, volume);
        }

        // ------------------------------------------------------------------ loose pieces

        /// <summary>One loose piece of a family leaves a body. Mid is the middle of the body, blow the way of the last hit.</summary>
        internal static void Piece(WarFamily f, Vector3 at, Vector3 mid, Vector3 blow, float size, float floor)
        {
            Piece(f, at, mid, blow, size, floor, 1f);
        }

        /// <summary>The same with its size as a share of a usual piece (crumbs beside the cut pieces, Void grit).</summary>
        internal static void Piece(WarFamily f, Vector3 at, Vector3 mid, Vector3 blow, float size, float floor, float small)
        {
            int slot = _sqShardNext;
            _sqShardNext = (slot + 1) % ShatterRules.ShardCap;
            if (slot >= _sqShardTop) _sqShardTop = slot + 1;
            float a = Random.value, b = Random.value, r = Random.value, s = Mathf.Lerp(1f, size, 0.6f) * small;
            Vector3 away = at - mid;
            Vector3 vel = ShatterRules.Launch(f, away, blow, size, a, b);
            Shard p = new Shard();
            p.Family = (byte)((int)f & 3);
            p.Pos = at;
            p.Vel = vel;
            p.Age = 0f;
            p.Angle = 0f;
            p.Seed = Random.value * 9f;
            p.Floor = floor + 0.03f;
            p.Life = BattleFxMath.ShardSeconds * Random.Range(0.8f, 1.12f);
            switch (f)
            {
                case WarFamily.Ember:
                    {
                        float len = (0.20f + 0.16f * r) * s;
                        p.Scale = new Vector3(len * 0.9f, len, len * 0.8f);
                        p.Rot = Random.rotationUniform;
                        p.Axis = Random.onUnitSphere;
                        p.Spin = Random.Range(260f, 640f);
                        break;
                    }
                case WarFamily.Storm:
                    {
                        float len = (0.34f + 0.26f * r) * s;
                        p.Scale = new Vector3(len, len, len);
                        p.Rot = Quaternion.FromToRotation(Vector3.up, vel.sqrMagnitude > 0.01f ? vel.normalized : Vector3.up);
                        p.Axis = Vector3.up;
                        p.Spin = 0f;
                        break;
                    }
                case WarFamily.Void:
                    {
                        float len = (0.16f + 0.12f * r) * s;
                        p.Scale = new Vector3(len * 1.2f, len, len * 1.15f);
                        p.Rot = Quaternion.AngleAxis(Random.value * 360f, Vector3.up) * Quaternion.AngleAxis(Random.Range(-14f, 14f), Vector3.right);
                        p.Axis = Random.onUnitSphere;
                        p.Spin = Random.Range(20f, 90f);
                        break;
                    }
                default:
                    {
                        // A pane stands upright with its face to the outside and tips over the way it is pushed.
                        float len = (0.26f + 0.20f * r) * s;
                        Vector3 fall = ShatterRules.Flat(new Vector3(vel.x, 0f, vel.z).sqrMagnitude > 0.01f ? vel : away);
                        p.Scale = new Vector3(len, len, len);
                        p.Rot = Quaternion.LookRotation(fall, Vector3.up) * Quaternion.AngleAxis(Random.Range(-30f, 30f), Vector3.forward);
                        p.Axis = new Vector3(fall.z, 0f, -fall.x);
                        p.Spin = Random.Range(120f, 220f);
                        p.Life *= 1.25f;
                        p.Floor = floor + 0.02f;
                        break;
                    }
            }
            _sqShard[slot] = p;
        }

        /// <summary>Loose pieces out of the space a body stands in, for a body that was not copied.</summary>
        private static void PiecesFromSpace(WarFamily f, Vector3 feet, Vector3 mid, Vector3 blow, float height, float size, int count)
        {
            PiecesFromSpace(f, feet, mid, blow, height, size, count, 1f);
        }

        private static void PiecesFromSpace(WarFamily f, Vector3 feet, Vector3 mid, Vector3 blow, float height, float size, int count, float small)
        {
            float wide = 0.2f * Mathf.Lerp(1f, size, 0.5f);
            for (int i = 0; i < count; i++)
            {
                float turn = Random.value * Mathf.PI * 2f, up = height * (0.12f + 0.85f * ((i + Random.value) / count));
                Vector3 at = new Vector3(feet.x + Mathf.Cos(turn) * wide, feet.y + up, feet.z + Mathf.Sin(turn) * wide);
                Piece(f, at, mid, blow, size, feet.y, small);
            }
        }

        // ------------------------------------------------------------------ crystals that grow out of a body

        /// <summary>
        /// A crystal of a family grows out of a point along a direction, after a wait, and is gone at an age (when the
        /// body breaks). The same shape as the loose pieces, so it costs no draw call of its own.
        /// </summary>
        internal static void Grow(WarFamily f, Vector3 at, Vector3 dir, float length, float wait, float end)
        {
            int slot = _sqSproutNext;
            _sqSproutNext = (slot + 1) % SproutCap;
            if (slot >= _sqSproutTop) _sqSproutTop = slot + 1;
            Sprout s = new Sprout();
            s.Family = (byte)((int)f & 3);
            s.Pos = at;
            s.T = -wait;
            s.Grow = 0.11f;
            s.End = end;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.up;
            s.Rot = Quaternion.FromToRotation(Vector3.up, dir.normalized) * Quaternion.AngleAxis(Random.value * 360f, Vector3.up);
            s.Scale = CrystalScale(f, length, out s.Sink);
            _sqSprout[slot] = s;
        }

        /// <summary>The size of a standing crystal of a length, and the share of it that sits below its foot.</summary>
        private static Vector3 CrystalScale(WarFamily f, float length, out float sink)
        {
            switch (f)
            {
                case WarFamily.Ember:
                    sink = 0.28f;
                    return new Vector3(Mathf.Clamp(length * 0.85f, 0.10f, 0.95f), length, Mathf.Clamp(length * 0.75f, 0.09f, 0.85f));
                case WarFamily.Storm:
                    sink = 0.12f;
                    return new Vector3(Mathf.Clamp(length, 0.2f, 1.3f), length, Mathf.Clamp(length, 0.2f, 1.3f));
                case WarFamily.Void:
                    sink = 0.2f;
                    return new Vector3(Mathf.Clamp(length * 1.05f, 0.1f, 0.8f), length, Mathf.Clamp(length * 0.95f, 0.1f, 0.7f));
                default:
                    sink = 0.15f;
                    return new Vector3(Mathf.Clamp(length * 0.6f, 0.1f, 0.8f), length, Mathf.Clamp(length * 3f, 0.6f, 3.5f));
            }
        }

        /// <summary>A stand-in body of crystal: what a body without a drawn shape of its own turns into before it breaks.</summary>
        private static void GrowStandIn(WarFamily f, Vector3 feet, float height, float size, float end)
        {
            int n = Calm ? 3 : f == WarFamily.Storm ? 7 : f == WarFamily.Glass ? 4 : 5;
            float wide = 0.13f * Mathf.Lerp(1f, size, 0.6f), start = Random.value * 6.28f;
            for (int i = 0; i < n; i++)
            {
                float turn = start + i * 2.4f;
                Vector3 side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                if (f == WarFamily.Void)
                {
                    // Blocks, one on the other.
                    float each = height / n;
                    Grow(f, feet + Vector3.up * (each * i) + side * (0.05f * size), Vector3.up + side * 0.08f, each * 1.25f, 0.015f * i, end);
                    _sqSprout[(_sqSproutNext + SproutCap - 1) % SproutCap].Scale = new Vector3(0.78f * size, each * 1.25f, 0.70f * size);
                    continue;
                }
                float h = i == 0 ? height : height * Random.Range(0.45f, 0.82f);
                Vector3 lean = Vector3.up + side * (i == 0 ? 0.03f : f == WarFamily.Storm ? 0.45f : 0.22f);
                // A part of every crystal sits below its foot; it is made longer by that much, so it stands as tall as the body.
                Grow(f, feet + side * (i == 0 ? 0f : wide), lean, h * (f == WarFamily.Ember ? 1.38f : 1.15f), 0.012f * i, end);
            }
        }

        // ------------------------------------------------------------------ quick bodies and bodies without a shape

        /// <summary>
        /// The same for a body that has no drawn shape the effect could turn to stone (a swarm): a crystal the height of
        /// the body shoots up where it stands, and breaks the way its family breaks. Feet is the point on the ground.
        /// </summary>
        public static void ShatterAt(Vector3 feet, float height, WarFamily f, float size, Vector3 hitDir, ShatterTier tier)
        {
            if (Root == null) return;
            size = Mathf.Clamp(size, 0.4f, 3f);
            height = Mathf.Clamp(height, 0.3f, 5f);
            int crowd = BrokenLastSecond();
            if (tier == ShatterTier.Auto)
                tier = ShatterRules.Tier(ShatterRules.RankOf(size), MathUtil.FlatDistance(feet, Game.PlayerPosition), FullBusy(), crowd, Calm);
            NoteBreak();
            Vector3 mid = feet + Vector3.up * (height * 0.6f);
            StartFall(f, tier, feet, mid, BlowOr(hitDir, feet), height, size, -1, true, true, true);
        }

        /// <summary>Turns the real body to stone for a blink without copying it. False when every place is taken.</summary>
        private static bool QuickBegin(CharacterBase who, BattleShatterMark mark, WarFamily f, out int index)
        {
            index = -1;
            for (int i = 0; i < QuickCap && index < 0; i++) if (_sqQuick[i] == null || !_sqQuick[i].Busy) index = i;
            if (index < 0) return false;
            QuickBody q = _sqQuick[index];
            if (q == null)
            {
                q = new QuickBody();
                _sqQuick[index] = q;
            }
            Material stone = ShatterStone(f);
            q.Busy = true;
            q.Who = who;
            q.Mark = mark;
            q.Parts.Clear();
            q.Counts.Clear();
            q.Own.Clear();
            who.GetComponentsInChildren<Renderer>(false, _found);
            for (int i = 0; i < _found.Count; i++)
            {
                Renderer r = _found[i];
                if (!Drawn(r)) continue;
                r.GetSharedMaterials(_sqMats);
                q.Parts.Add(r);
                q.Counts.Add(_sqMats.Count);
                for (int m = 0; m < _sqMats.Count; m++) q.Own.Add(_sqMats[m]);
                if (stone == null) continue;
                _sqFill.Clear();
                for (int m = 0; m < Mathf.Max(1, _sqMats.Count); m++) _sqFill.Add(stone);
                r.SetSharedMaterials(_sqFill);
            }
            _found.Clear();
            _sqMats.Clear();
            _sqFill.Clear();
            return true;
        }

        /// <summary>Gives the body its own surfaces back and hides it: from here on only pieces are left of it.</summary>
        private static void QuickEnd(int index)
        {
            QuickBody q = index >= 0 && index < QuickCap ? _sqQuick[index] : null;
            if (q == null || !q.Busy) return;
            // A body that went home in the meantime is somebody else by now: it gets its surfaces back and stays shown.
            bool hide = q.Who != null && q.Mark != null && q.Who.gameObject.activeInHierarchy;
            int at = 0;
            for (int i = 0; i < q.Parts.Count; i++)
            {
                Renderer r = q.Parts[i];
                int n = q.Counts[i];
                if (r != null)
                {
                    _sqFill.Clear();
                    for (int m = 0; m < n; m++) _sqFill.Add(q.Own[at + m]);
                    r.SetSharedMaterials(_sqFill);
                    if (hide) q.Mark.Hide(r);
                }
                at += n;
            }
            _sqFill.Clear();
            q.Parts.Clear();
            q.Counts.Clear();
            q.Own.Clear();
            q.Who = null;
            q.Mark = null;
            q.Busy = false;
        }

        private static void StartFall(WarFamily f, ShatterTier tier, Vector3 feet, Vector3 mid, Vector3 blow, float height, float size, int quick,
            bool stump, bool gems, bool sound)
        {
            Fall fall = new Fall();
            fall.On = true;
            fall.Family = f;
            fall.Tier = tier;
            fall.Feet = feet;
            fall.Mid = mid;
            fall.Blow = blow;
            fall.Height = height;
            fall.Size = size;
            fall.Quick = quick;
            fall.Stump = stump;
            fall.Gems = gems;
            fall.Sound = sound;
            fall.Left = ShatterRules.BreakSeconds(tier);
            if (fall.Left <= 0f || _sqFalls >= FallCap)
            {
                EndFall(ref fall);
                return;
            }
            if (quick < 0) GrowStandIn(f, feet, height, size, fall.Left);
            else if (!Calm)
            {
                // The body itself is stone already; two crystals break out of its shoulders so the outline changes too.
                Vector3 side = new Vector3(blow.z, 0f, -blow.x);
                Grow(f, mid + side * (0.16f * size), Vector3.up * 0.8f + side, 0.36f * size, 0f, fall.Left);
                Grow(f, mid - side * (0.16f * size), Vector3.up * 0.8f - side, 0.30f * size, 0.03f, fall.Left);
            }
            _sqFall[_sqFalls++] = fall;
        }

        private static void EndFall(ref Fall fall)
        {
            if (fall.Quick >= 0) QuickEnd(fall.Quick);
            PiecesFromSpace(fall.Family, fall.Feet, fall.Mid, fall.Blow, fall.Height, fall.Size, ShatterRules.Shards(fall.Tier, Calm));
            Aftermath(fall.Family, fall.Tier, fall.Feet, fall.Mid, fall.Blow, fall.Size, fall.Stump, fall.Gems, fall.Sound);
            fall.On = false;
        }

        /// <summary>
        /// What every break has in common once the pieces are loose: the light and dust of the family, the sound, the
        /// stump on the ground and the crystals that fly to the gauntlet.
        /// </summary>
        internal static void Aftermath(WarFamily f, ShatterTier tier, Vector3 feet, Vector3 mid, Vector3 blow, float size, bool stump, bool gems, bool sound)
        {
            bool full = tier == ShatterTier.Full;
            int dust = full ? 14 : tier == ShatterTier.Quick ? 5 : 2;
            float s = Calm ? size * 0.7f : size;
            switch (f)
            {
                case WarFamily.Ember:
                    Motes(f, mid, Vector3.up + blow * 0.3f, 4.5f, 0.9f, 0.07f * s, 0.9f, dust);
                    break;
                case WarFamily.Storm:
                    Motes(f, mid, blow * 0.6f, 9f, 1.0f, 0.05f * s, 0.24f, dust);
                    if (full) Ring(f, mid, Vector3.up, 0.3f * s, 2.2f * s, 0.07f * s, 0.22f, true);
                    break;
                case WarFamily.Void:
                    Inward(f, mid, 1.2f * s, Calm ? (dust + 1) / 2 : dust, 0.07f * s);
                    break;
                default:
                    Motes(f, mid, blow * 0.5f - Vector3.up * 0.3f, 1.6f, 1.0f, 0.045f * s, 0.7f, dust);
                    break;
            }
            if (full) Glint(mid, f, 4.5f, 6f + 2f * s, 0.2f);
            if (sound) ShatterVoice(f, mid, tier == ShatterTier.Pop ? 0.55f : 0.9f);
            if (stump) Stump(f, feet + blow * 0.12f, size, full && !Calm);
            if (gems) Gems(f, tier, mid, feet, blow);
        }

        // ------------------------------------------------------------------ every frame

        private static void Put(int family, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            Put(family, pos, rot, scale, 1f, 0f);
        }

        /// <summary>Puts one shape down for this frame. Heat is its light (1 lit, 0 gone out), seed makes its cracks its own.</summary>
        private static void Put(int family, Vector3 pos, Quaternion rot, Vector3 scale, float heat, float seed)
        {
            Matrix4x4 m = Matrix4x4.TRS(pos, rot, scale);
            PutWhole(family, ref m, heat, 0f, seed);
        }

        /// <summary>The same from a finished matrix. With topDown the light leaves the shape from its tip to its root (a stump).</summary>
        private static void PutWhole(int family, ref Matrix4x4 m, float heat, float topDown, float seed)
        {
            int n = _sqCount[family];
            if (n >= PieceCap) return;
            Matrix4x4[] list = _sqM[family];
            if (list == null)
            {
                list = new Matrix4x4[PieceCap];
                _sqM[family] = list;
                _sqInst[family] = new Vector4[PieceCap];
            }
            list[n] = m;
            _sqInst[family][n] = new Vector4(heat, topDown, seed, 0f);
            _sqCount[family] = n + 1;
        }

        /// <summary>One frame of the cheap side: bodies that wait to break, growing crystals, loose pieces, then the drawing.</summary>
        private static void StepShatterQuick(float dt)
        {
            for (int i = 0; i < Families; i++) _sqCount[i] = 0;
            StepShatterDebug(dt);
            for (int i = _sqFalls - 1; i >= 0; i--)
            {
                _sqFall[i].Left -= dt;
                if (_sqFall[i].Left > 0f) continue;
                Fall fall = _sqFall[i];
                _sqFall[i] = _sqFall[--_sqFalls];
                _sqFall[_sqFalls] = new Fall();
                EndFall(ref fall);
            }

            int top = 0;
            for (int i = 0; i < _sqSproutTop; i++)
            {
                if (_sqSprout[i].End <= 0f) continue;
                _sqSprout[i].T += dt;
                _sqSprout[i].End -= dt;
                if (_sqSprout[i].End <= 0f) continue;
                top = i + 1;
                float t = _sqSprout[i].T;
                if (t <= 0f) continue;
                float g = BattleFxMath.Rise(t, _sqSprout[i].Grow);
                Vector3 scale = _sqSprout[i].Scale * g;
                Quaternion rot = _sqSprout[i].Rot;
                Put(_sqSprout[i].Family, _sqSprout[i].Pos + rot * new Vector3(0f, scale.y * (0.5f - _sqSprout[i].Sink), 0f), rot, scale);
            }
            _sqSproutTop = top;
            if (top == 0) _sqSproutNext = 0;

            top = 0;
            int alive = 0;
            for (int i = 0; i < _sqShardTop; i++)
            {
                if (_sqShard[i].Life <= 0f) continue;
                float age = _sqShard[i].Age + dt, life = _sqShard[i].Life;
                if (age >= life) { _sqShard[i].Life = 0f; continue; }
                _sqShard[i].Age = age;
                top = i + 1;
                alive++;
                WarFamily f = (WarFamily)_sqShard[i].Family;
                bool down = ShatterRules.Fly(f, ref _sqShard[i].Pos, ref _sqShard[i].Vel, _sqShard[i].Floor, dt);
                if (f == WarFamily.Glass)
                {
                    // A pane tips over until it lies flat, faster the further it has gone.
                    float a = _sqShard[i].Angle;
                    if (a < 90f)
                    {
                        _sqShard[i].Spin += 520f * dt;
                        _sqShard[i].Angle = Mathf.Min(90f, a + _sqShard[i].Spin * dt);
                    }
                }
                else if (!down) _sqShard[i].Angle += _sqShard[i].Spin * dt;
                else if (f == WarFamily.Ember && _sqShard[i].Vel.sqrMagnitude > 0.01f) _sqShard[i].Angle += _sqShard[i].Spin * 0.4f * dt;
                _sqShard[i].Down = down;
                float k = Mathf.Clamp01((life - age) / 0.22f);
                Quaternion rot = Quaternion.AngleAxis(_sqShard[i].Angle, _sqShard[i].Axis) * _sqShard[i].Rot;
                Put(_sqShard[i].Family, _sqShard[i].Pos, rot, _sqShard[i].Scale * k, f == WarFamily.Ember ? ShatterRules.Cool(age, life) : 1f, _sqShard[i].Seed);
            }
            _sqShardTop = top;
            _sqAlive = alive;
            if (top == 0) _sqShardNext = 0;
        }

        /// <summary>Draws everything that was put down this frame: one call for each family that has anything to show.</summary>
        private static void DrawShatter()
        {
            int drawn = 0;
            for (int i = 0; i < Families; i++)
            {
                int n = _sqCount[i];
                if (n <= 0) continue;
                WarFamily f = (WarFamily)i;
                Material mat = ShatterMat(f);
                Mesh mesh = ShatterMesh(f);
                if (mat == null || mesh == null) continue;
                MaterialPropertyBlock block = _sqBlock[i];
                if (block == null)
                {
                    block = new MaterialPropertyBlock();
                    _sqBlock[i] = block;
                }
                // Heat and seed of every shape, always the whole list (the first call fixes its length).
                block.SetVectorArray(IdStoneInst, _sqInst[i]);
                Graphics.DrawMeshInstanced(mesh, 0, mat, _sqM[i], n, block, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
                drawn++;
            }
            _sqDrawn = drawn;
        }

        // ------------------------------------------------------------------ for pictures and for measuring

        /// <summary>
        /// Breaks that many stand-ins in front of the camera within two seconds, in rows of ten. The tier is chosen by
        /// the rules, as in a fight, so fifty show Full, Quick and Pop together. For measuring the cost of a horde.
        /// </summary>
        public static void DebugShatter(int count, WarFamily f)
        {
            if (Root == null || count <= 0) return;
            DebugFrame();
            _sqDebugLeft = Mathf.Min(count, 400);
            _sqDebugDone = 0;
            _sqDebugFamily = f;
            _sqDebugEvery = 1.9f / _sqDebugLeft;
            _sqDebugClock = 0f;
        }

        private static readonly int[] RowCrew = { 0, 4, 2, 5 };

        /// <summary>
        /// Four real crew fighters, one of each family (Ember, Storm, Void, Glass from left to right), three metres in
        /// front of the player and 1.4 m apart, facing the player. They stand still, are frozen in their pose after
        /// 0.4 s, and break one after the other: fighter i starts to turn at 0.6 + 0.6 i seconds after this call, is
        /// all stone 0.22 s later, breaks at 0.34 s and leaves its stump. For pictures of turn, hold, break and stump.
        /// Where a fighter cannot be made, a stand-in crystal breaks in its place.
        /// </summary>
        public static void DebugShatterRow()
        {
            if (Root == null) return;
            DebugRowClear();
            Transform t = Game.Player != null ? Game.Player.transform : Game.Cam != null ? Game.Cam.transform : null;
            Vector3 from = t != null ? t.position : Vector3.zero;
            _sqDebugAhead = t != null ? ShatterRules.Flat(t.forward) : Vector3.forward;
            _sqDebugRight = new Vector3(_sqDebugAhead.z, 0f, -_sqDebugAhead.x);
            _sqDebugBase = from + _sqDebugAhead * 3f;
            System.Random rand = new System.Random(1717);
            float yaw = MathUtil.YawOf(-_sqDebugAhead);
            for (int i = 0; i < Families; i++)
            {
                Vector3 normal, at = Ground(_sqDebugBase + _sqDebugRight * ((i - 1.5f) * 1.4f) + Vector3.up * 0.5f, out normal);
                try
                {
                    GangDef g = Gangs.Get(RowCrew[i]);
                    Appearance look = g != null ? Gangs.Look(g, rand) : Appearance.Random(rand);
                    NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
                    if (n == null) continue;
                    _sqRow[i] = n;
                    n.Persistent = true;
                    n.DropsLoot = false;
                    n.CashDrop = 0;
                    n.FightAs(i == 1 ? CrewKind.Caster : i == 2 ? CrewKind.Warder : CrewKind.Striker, (WarFamily)i, 1);
                    n.DisplayName = "Shatter row " + (WarFamily)i;
                }
                catch (System.Exception e) { Log.Warn("Battle effects: a fighter for the shatter row could not be made (" + e.Message + ")."); }
            }
            _sqRowClock = 0f;
            _sqRowDone = 0;
            _sqRowFrozen = false;
        }

        private static void DebugRowClear()
        {
            for (int i = 0; i < Families; i++)
            {
                if (_sqRow[i] != null) Object.Destroy(_sqRow[i].gameObject);
                _sqRow[i] = null;
            }
            _sqRowClock = -1f;
        }

        private static void StepShatterRow(float dt)
        {
            if (_sqRowClock < 0f) return;
            _sqRowClock += dt;
            if (!_sqRowFrozen && _sqRowClock >= 0.4f)
            {
                // They hold whatever pose they are in from here on, and do nothing else.
                _sqRowFrozen = true;
                for (int i = 0; i < Families; i++)
                {
                    NpcController n = _sqRow[i];
                    if (n == null) continue;
                    if (n.Anim != null) n.Anim.Frozen = true;
                    n.enabled = false;
                }
            }
            while (_sqRowDone < Families && _sqRowClock >= 0.6f + 0.6f * _sqRowDone)
            {
                int i = _sqRowDone++;
                NpcController n = _sqRow[i];
                Vector3 normal, feet = Ground(_sqDebugBase + _sqDebugRight * ((i - 1.5f) * 1.4f) + Vector3.up * 0.5f, out normal);
                if (n != null)
                {
                    Vector3 chest = n.ChestPosition;
                    Shatter(n, (WarFamily)i, 1.2f, chest - _sqDebugAhead * 0.2f + _sqDebugRight * 0.12f, _sqDebugAhead, ShatterTier.Full);
                    // The fighter itself is only a prop: it goes when its stump has sunk.
                    Object.Destroy(n.gameObject, ShatterRules.StumpSeconds + ShatterRules.StumpSinkSeconds + 3f);
                    _sqRow[i] = null;
                }
                else ShatterAt(feet, 1.8f, (WarFamily)i, 1.2f, _sqDebugAhead, ShatterTier.Full);
            }
            if (_sqRowDone >= Families) _sqRowClock = -1f;
        }

        /// <summary>What the shatter pool holds and draws right now, for the debug page.</summary>
        public static string DebugShatterCounts()
        {
            int pieces = 0;
            for (int i = 0; i < Families; i++) pieces += _sqCount[i];
            return "Shatter: " + _cutAlive + " cut pieces (" + _cutTris + " triangles) in " + _cutDrawn + " draw calls, " + _sqAlive + " loose pieces, "
                + pieces + " small shapes (" + pieces * ShatterRules.ShardTriangles + " triangles) in " + _sqDrawn + " draw calls, " + FullBusy() + " full, " + _sqFalls + " waiting, " + StumpsAlive() + " stumps, " + BrokenLastSecond() + " broke in the last second";
        }

        private static void DebugFrame()
        {
            Transform t = Game.Cam != null ? Game.Cam.transform : Game.Player != null ? Game.Player.transform : null;
            Vector3 from = t != null ? t.position : Vector3.zero;
            _sqDebugAhead = t != null ? ShatterRules.Flat(t.forward) : Vector3.forward;
            _sqDebugRight = new Vector3(_sqDebugAhead.z, 0f, -_sqDebugAhead.x);
            if (Game.Player != null) from.y = Game.Player.transform.position.y;
            _sqDebugBase = from + _sqDebugAhead * 7f;
        }

        private static void StepShatterDebug(float dt)
        {
            StepShatterRow(dt);
            if (_sqDebugLeft <= 0) return;
            _sqDebugClock += dt;
            while (_sqDebugLeft > 0 && _sqDebugClock >= 0f)
            {
                _sqDebugClock -= _sqDebugEvery;
                int k = _sqDebugDone++;
                _sqDebugLeft--;
                Vector3 normal, at = _sqDebugBase + _sqDebugRight * ((k % 10 - 4.5f) * 1.3f) + _sqDebugAhead * (k / 10 * 1.6f);
                at = Ground(at, out normal);
                ShatterAt(at, 1.8f, _sqDebugFamily, 1f, _sqDebugAhead, ShatterTier.Auto);
            }
        }
    }
}
