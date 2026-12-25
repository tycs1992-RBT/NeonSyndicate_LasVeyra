using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The open hand moves in four families: the palm blast, the shard volley, the crystal clap, the twin beam and the giant
    /// hand. Every picture begins as a hand (an echo palm of crystal light and its hard print) and then speaks its family.
    /// Everything is pooled, drawn from its age alone, and written into the two meshes of the table: no lights, no garbage.
    /// </summary>
    public static partial class HandFx
    {
        private const int ActCap = 24, ShardCap = 112, BeamCap = 3, GrabCap = 2;
        private const int KPalm = 0, KClap = 1, KBurst = 2;

        private struct PAct
        {
            public int Kind, Rarity, Seed;
            public WarFamily F;
            public bool Live, Left, Struck, Great, Calm;
            public Vector3 A, B, X, S;
            public float Age, Life, T, Rad, Half, Wide, G0, G1, G2;
        }

        private struct PShard
        {
            public WarFamily F;
            public bool Live, Calm;
            public int Rarity, Seed;
            public Vector3 A, B;
            public float Age, Delay, Fly;
        }

        private static readonly PAct[] _acts = new PAct[ActCap];
        private static readonly PShard[] _shards = new PShard[ShardCap];
        private static readonly PalmBeam[] _beams = new PalmBeam[BeamCap];
        private static readonly PalmGrab[] _grabs = new PalmGrab[GrabCap];
        private static int _actNext, _shardNext, _palmSeed = 17, _palmLive;

        static partial void ResetPalms()
        {
            _pMesh = null; _qMesh = null; _pRend = null; _qRend = null; _pRoot = null;
            _pOffline = false; _pClock = 0f; _pn = 0; _qn = 0; _pDropped = 0;
            _actNext = 0; _shardNext = 0; _palmSeed = 17; _palmLive = 0;
            for (int i = 0; i < ActCap; i++) _acts[i].Live = false;
            for (int i = 0; i < ShardCap; i++) _shards[i].Live = false;
            for (int i = 0; i < BeamCap; i++) _beams[i] = null;
            for (int i = 0; i < GrabCap; i++) _grabs[i] = null;
            _dbgMove = 0; _dbgAge = 0f; _dbgBeam = null; _dbgGrab = null;
        }

        private static bool PCalm { get { return !_pOffline && BattleFx.Calm; } }

        private static int NewAct()
        {
            for (int k = 0; k < ActCap; k++)
            {
                int i = (_actNext + k) % ActCap;
                if (_acts[i].Live) continue;
                _actNext = (i + 1) % ActCap;
                return i;
            }
            int old = _actNext;
            _actNext = (_actNext + 1) % ActCap;
            return old;
        }

        private static void PalmVoice(HandSound what, WarFamily f, Vector3 at, float volume)
        {
            if (_pOffline) return;
            try { HandSounds.Play(what, f, at, volume); } catch (System.Exception) { }
        }

        private static Quaternion Facing(Vector3 dir, Vector3 up)
        {
            if (dir.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.LookRotation(dir, up);
        }

        // ------------------------------------------------------------------ move 2: the palm blast

        static partial void DrawPalm(Vector3 palm, Vector3 to, bool left, float seconds, bool struck, HandTone tone)
        {
            if (!PalmsReady()) return;
            Vector3 d = to - palm;
            float dist = d.magnitude;
            if (dist < 0.05f) { d = Vector3.forward; dist = 0.05f; } else d /= dist;
            float wide = HandPalmRules.Wide(tone.Crowd);
            seconds = Mathf.Max(0.03f, seconds);
            int i = NewAct();
            _acts[i] = new PAct
            {
                Kind = KPalm, F = tone.Family, Rarity = tone.Rarity, Seed = _palmSeed += 7, Live = true, Left = left, Struck = struck, Calm = PCalm,
                A = palm, B = to, X = d, S = Norm(Vector3.Cross(Vector3.up, d), Vector3.right), Age = 0f, T = seconds, Rad = dist, Wide = wide,
                Life = seconds + (tone.Family == WarFamily.Glass ? HandPalmRules.PaneSeconds + 0.3f : 0.5f)
            };
            if (tone.Family == WarFamily.Glass) _acts[i].G0 = PFloorUnder(to).y;
            if (_pOffline) return;
            HandLight.Throw(HandShape.Palm, left, palm, to, Facing(d, Vector3.up), HandPalmRules.PalmSize * wide, seconds, tone);
            PalmVoice(HandSound.Slap, tone.Family, palm, 0.9f);
        }

        // ------------------------------------------------------------------ move 7: the shard volley

        static partial void DrawVolley(Vector3[] fingers, Vector3[] ends, int count, float seconds, bool left, HandTone tone)
        {
            if (fingers == null || ends == null || fingers.Length == 0 || ends.Length == 0 || count <= 0) return;
            if (!PalmsReady()) return;
            bool calm = PCalm;
            seconds = Mathf.Max(0.03f, seconds);
            int perFinger = Mathf.Max(1, count / fingers.Length);
            for (int n = 0; n < count; n++)
            {
                // With reduced effects every second shard is left out, the first of every finger always stays.
                if (calm && (n / fingers.Length) % 2 == 1) continue;
                int finger = n % fingers.Length, wave = n / fingers.Length;
                int i = _shardNext;
                _shardNext = (_shardNext + 1) % ShardCap;
                _shards[i] = new PShard
                {
                    F = tone.Family, Live = true, Calm = calm, Rarity = tone.Rarity, Seed = _palmSeed += 3,
                    A = fingers[finger], B = ends[ends.Length >= count ? n : n % ends.Length], Age = 0f,
                    Delay = wave * (0.035f * 5f / perFinger), Fly = seconds
                };
            }
            if (_pOffline) return;
            Vector3 mid = fingers[fingers.Length / 2], aim = Norm(ends[0] - mid, Vector3.forward);
            HandLight.Throw(HandShape.Spread, left, mid, mid + aim * 0.7f, Facing(aim, Vector3.up), 0.6f * HandPalmRules.Wide(tone.Crowd), 0.12f, tone);
            PalmVoice(HandSound.Shard, tone.Family, mid, 0.9f);
        }

        // ------------------------------------------------------------------ move 8: the crystal clap

        static partial void DrawClap(Vector3 hands, Vector3 ahead, float radius, float halfAngle, float seconds, bool great, HandTone tone)
        {
            if (!PalmsReady()) return;
            Vector3 x = Norm(new Vector3(ahead.x, 0f, ahead.z), Vector3.forward);
            Vector3 s = Vector3.Cross(Vector3.up, x);
            float wide = HandPalmRules.Wide(tone.Crowd);
            seconds = Mathf.Max(0.05f, seconds);
            int i = NewAct();
            _acts[i] = new PAct
            {
                Kind = KClap, F = tone.Family, Rarity = tone.Rarity, Seed = _palmSeed += 11, Live = true, Great = great, Calm = PCalm,
                A = hands, B = hands + x * radius, X = x, S = s, Age = 0f, T = seconds, Rad = Mathf.Max(0.5f, radius),
                Half = HandPalmRules.HalfAngle(halfAngle), Wide = wide, Life = seconds + 0.9f,
                G0 = PFloorUnder(hands).y, G1 = PFloorUnder(hands + x * (radius * 0.5f)).y, G2 = PFloorUnder(hands + x * radius).y
            };
            if (_pOffline) return;
            float size = HandPalmRules.ClapPalm * (great ? 1f : 0.7f) * wide;
            Vector3 meet = hands + x * 0.8f;
            // They slam together with their backs half turned to the player, so that he sees two hands and not two edges.
            HandLight.Throw(HandShape.Palm, false, meet + s * size, meet + s * (size * 0.34f), Facing(x * 0.8f - s, Vector3.up), size, 0.09f, tone);
            HandLight.Throw(HandShape.Palm, true, meet - s * size, meet - s * (size * 0.34f), Facing(x * 0.8f + s, Vector3.up), size, 0.09f, tone);
            PalmVoice(great ? HandSound.ClapGreat : HandSound.ClapSmall, tone.Family, hands, great ? 1f : 0.8f);
        }

        /// <summary>A last word of a family at a place: what a beam or a giant hand leaves when it ends.</summary>
        private static void PalmBurst(WarFamily f, int rarity, Vector3 at, Vector3 push, float size)
        {
            if (!PalmsReady()) return;
            int i = NewAct();
            _acts[i] = new PAct
            {
                Kind = KBurst, F = f, Rarity = rarity, Seed = _palmSeed += 5, Live = true, Calm = PCalm,
                A = at, X = Norm(push, Vector3.up), Rad = size, Wide = 1f, Age = 0f, T = 0.02f, Life = 0.5f
            };
        }

        // ------------------------------------------------------------------ one frame

        /// <summary>One frame of everything that left an open hand.</summary>
        internal static void StepPalms(float dt)
        {
            if (_pv == null) return;
            if (dt > 0.1f) dt = 0.1f;
            _pClock += dt;
            PBegin();
            int live = 0;
            for (int i = 0; i < ActCap; i++)
            {
                if (!_acts[i].Live) continue;
                _acts[i].Age += dt;
                if (_acts[i].Age >= _acts[i].Life) { _acts[i].Live = false; continue; }
                live++;
                _hard = _acts[i].F == WarFamily.Glass;
                if (_acts[i].Kind == KPalm) DrawPalmAct(ref _acts[i]);
                else if (_acts[i].Kind == KClap) DrawClapAct(ref _acts[i]);
                else DrawBurstAct(ref _acts[i]);
            }
            for (int i = 0; i < ShardCap; i++)
            {
                if (!_shards[i].Live) continue;
                _shards[i].Age += dt;
                if (_shards[i].Age >= HandPalmRules.ShardLife(_shards[i].Delay, _shards[i].Fly)) { _shards[i].Live = false; continue; }
                live++;
                _hard = _shards[i].F == WarFamily.Glass;
                DrawShard(ref _shards[i]);
            }
            for (int i = 0; i < BeamCap; i++) if (_beams[i] != null && _beams[i].Step(dt)) live++;
            for (int i = 0; i < GrabCap; i++) if (_grabs[i] != null && _grabs[i].Step(dt)) live++;
            _palmLive = live;
            _hard = false;
            StepDebugPalms(dt);
            PEnd();
        }

        /// <summary>How many open hand pictures live right now.</summary>
        public static int PalmLive { get { return _palmLive; } }

        static partial void MakeBeam(HandTone tone, ref HandBeam beam)
        {
            if (!PalmsReady()) return;
            int best = 0;
            for (int i = 0; i < BeamCap; i++)
            {
                if (_beams[i] == null) _beams[i] = new PalmBeam();
                if (!_beams[i].Busy) { best = i; break; }
                if (_beams[i].Age > _beams[best].Age) best = i;
            }
            _beams[best].Begin(tone, _palmSeed += 13);
            beam = _beams[best];
        }

        static partial void MakeGrab(HandTone tone, ref GiantHand hand)
        {
            if (!PalmsReady()) return;
            int best = 0;
            for (int i = 0; i < GrabCap; i++)
            {
                if (_grabs[i] == null) _grabs[i] = new PalmGrab();
                if (!_grabs[i].Busy) { best = i; break; }
                if (_grabs[i].Age > _grabs[best].Age) best = i;
            }
            _grabs[best].Begin(tone, _palmSeed += 19);
            hand = _grabs[best];
        }

        // ------------------------------------------------------------------ debug

        private static int _dbgMove;
        private static float _dbgAge;
        private static HandBeam _dbgBeam;
        private static GiantHand _dbgGrab;
        private static Vector3 _dbgAt, _dbgAhead;
        private static readonly Vector3[] _dbgFingers = new Vector3[5], _dbgEnds = new Vector3[25];

        /// <summary>
        /// Shows an open hand move (2 palm, 7 volley, 8 clap, 9 beam for three seconds, 10 giant hand) in front of the player with
        /// invented targets. False when the move is not one of these or there is no player.
        /// </summary>
        internal static bool DebugPalms(int move, HandTone tone)
        {
            if (move != 2 && move != 7 && move != 8 && move != 9 && move != 10) return false;
            if (Game.Player == null) return false;
            Transform t = Game.Player.transform;
            Vector3 ahead = Norm(new Vector3(t.forward.x, 0f, t.forward.z), Vector3.forward), side = Vector3.Cross(Vector3.up, ahead);
            Vector3 chest = t.position + Vector3.up * 1.3f + ahead * 0.5f;
            _dbgAt = chest; _dbgAhead = ahead;
            if (move == 2) { Palm(chest + side * 0.2f, chest + ahead * 14f, false, 14f / 45f, true, tone); return true; }
            if (move == 7)
            {
                for (int k = 0; k < 5; k++) _dbgFingers[k] = chest + side * ((k - 2) * 0.05f) + Vector3.up * (0.08f - Mathf.Abs(k - 2) * 0.02f);
                for (int n = 0; n < 25; n++)
                {
                    float a = ((n % 5) - 2) * 0.16f;
                    _dbgEnds[n] = PFloorUnder(chest + (ahead * Mathf.Cos(a) + side * Mathf.Sin(a)) * (7f + (n / 5) * 0.7f)) + Vector3.up * (0.5f + 0.25f * (n % 3));
                }
                Volley(_dbgFingers, _dbgEnds, 25, 0.22f, false, tone);
                return true;
            }
            if (move == 8) { Clap(chest, ahead, 9f, 55f, 0.35f, true, tone); return true; }
            if (_dbgBeam != null) { _dbgBeam.Off(false); _dbgBeam = null; }
            if (_dbgGrab != null) { _dbgGrab.Drop(); _dbgGrab = null; }
            _dbgMove = move; _dbgAge = 0f;
            if (move == 9) _dbgBeam = Beam(tone);
            else
            {
                _dbgGrab = Grab(tone);
                PalmGrab pg = _dbgGrab as PalmGrab;
                if (pg != null) pg.ReachAt(chest, chest + ahead * 3.5f, 1.8f, 0.26f);
            }
            return true;
        }

        private static void StepDebugPalms(float dt)
        {
            if (_dbgMove == 0) return;
            _dbgAge += dt;
            Vector3 side = Vector3.Cross(Vector3.up, _dbgAhead);
            if (_dbgMove == 9 && _dbgBeam != null)
            {
                if (_dbgAge < 3f) _dbgBeam.Set(_dbgAt + side * 0.22f, _dbgAt - side * 0.22f, _dbgAt + _dbgAhead * 11f, true, Mathf.Clamp01(_dbgAge / 2f));
                else { _dbgBeam.Off(true); _dbgBeam = null; _dbgMove = 0; }
            }
            else if (_dbgMove == 10 && _dbgGrab != null)
            {
                Vector3 hold = _dbgAt + _dbgAhead * 3.5f + Vector3.up * (0.2f + Mathf.Clamp01((_dbgAge - 0.3f) * 2f) * 1.2f);
                if (_dbgAge < 1.3f) { if (_dbgAge >= 0.3f) _dbgGrab.Hold(hold, Facing(-_dbgAhead, Vector3.up)); }
                else { _dbgGrab.Throw(_dbgAhead * 16f + Vector3.up * 4f); _dbgGrab = null; _dbgMove = 0; }
            }
            else _dbgMove = 0;
        }
    }
}
