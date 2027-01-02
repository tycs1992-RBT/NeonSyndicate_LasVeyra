using UnityEngine;
using K = NeonSyndicate.BigKit;

namespace NeonSyndicate
{
    /// <summary>Shows each Heartfall effect alone at a place, with a small script for the ones that must be steered.</summary>
    public static partial class HeartFx
    {
        /// <summary>How many numbers DebugShow knows (0 to DebugCount - 1).</summary>
        public const int DebugCount = 24;

        private static int _dbgWhich = -1, _dbgAct;
        private static float _dbgT;
        private static Vector3 _dbgAt, _dbgDir;
        private static Transform _dbgA, _dbgB;
        private static HeartDome _dbgDome;
        private static HeartThread _dbgThread;
        private static HeartFlood _dbgFlood;
        private static HeartWind _dbgWind;
        private static HeartString _dbgString;
        private static HeartBeam _dbgBeam;
        private static HeartDown _dbgDown;

        private static void ResetDebug()
        {
            _dbgWhich = -1;
            _dbgAct = 0;
            _dbgT = 0f;
            _dbgAt = _dbgDir = Vector3.zero;
            _dbgA = _dbgB = null;
            _dbgDome = null;
            _dbgThread = null;
            _dbgFlood = null;
            _dbgWind = null;
            _dbgString = null;
            _dbgBeam = null;
            _dbgDown = null;
        }

        /// <summary>The name of a debug number, for a menu.</summary>
        public static string DebugName(int which)
        {
            switch (which)
            {
                case 0: return "Sky tears";
                case 1: return "Falling shard";
                case 2: return "Shock wall";
                case 3: return "Dome, seals, petals";
                case 4: return "Wave line";
                case 5: return "Anchor song";
                case 6: return "Anchor dies";
                case 7: return "Warden thread";
                case 8: return "Plate bursts";
                case 9: return "Flood";
                case 10: return "Wind column";
                case 11: return "Titan string";
                case 12: return "Heart beam";
                case 13: return "Lances";
                case 14: return "Shard rain";
                case 15: return "Stomp";
                case 16: return "Grasp";
                case 17: return "Recall";
                case 18: return "The heart breaks";
                case 19: return "Down ring";
                case 20: return "Rally edge";
                case 21: return "Joined line";
                case 22: return "Sky: next act";
                default: return "Sky: end";
            }
        }

        /// <summary>
        /// Shows number which (0 to 23, see DebugName) at a place, looking away from the camera. The steered ones (dome,
        /// thread, flood, wind, string, beam, down ring, rally) play a script of about eight seconds and end by themselves.
        /// </summary>
        public static void DebugShow(int which, Vector3 at)
        {
            if (Root == null) return;
            try
            {
                DebugStop();
                Vector3 fwd = Camera.main != null ? Flat(Camera.main.transform.forward) : Vector3.forward, right = Vector3.Cross(Vector3.up, fwd), up = Vector3.up;
                _dbgWhich = which;
                _dbgT = 0f;
                _dbgAt = at;
                _dbgDir = fwd;
                switch (which)
                {
                    case 0: TearSky(at + up * 200f, right, 2f); break;
                    case 1: FallingShard(at - fwd * 300f + up * 160f, at + fwd * 120f, 4f); break;
                    case 2: ShockWall(at + fwd * 60f, 5f, 90f, 3f); break;
                    case 3: _dbgDome = Dome(at + fwd * 40f, 30f); break;
                    case 4: WaveLine(at + fwd * 30f + right * 10f, at + fwd * 6f, 2.5f); break;
                    case 5: AnchorSong(at + fwd * 8f, 25f); break;
                    case 6: AnchorDies(at + fwd * 10f); break;
                    case 7:
                        _dbgA = DebugPoint("Heart debug a", at + fwd * 8f - right * 5f);
                        _dbgB = DebugPoint("Heart debug b", at + fwd * 10f + right * 5f);
                        _dbgThread = Thread(_dbgA, _dbgB, WarFamily.Storm);
                        break;
                    case 8: PlateBursts(at + fwd * 5f + up * 1.5f, -fwd + up * 0.3f); break;
                    case 9: _dbgFlood = Flood(at, 40f); break;
                    case 10: _dbgWind = Wind(at + fwd * 10f, 4f, 24f); break;
                    case 11:
                        _dbgA = DebugPoint("Heart debug a", at + fwd * 22f + up * 14f);
                        _dbgString = String(at + fwd * 8f, _dbgA, Vector3.zero);
                        break;
                    case 12: _dbgBeam = Beam(40f, 4f); break;
                    case 13:
                        for (int i = 0; i < 5; i++) Lance(at + fwd * 30f + up * 18f + right * ((i - 2) * 2f), at + fwd * (6f + 2f * i) + right * ((i - 2) * 5f), 1.2f + 0.15f * i, 1.2f);
                        break;
                    case 14:
                        for (int i = 0; i < 8; i++) RainCircle(at + fwd * (8f + 4f * (i % 3)) + right * ((i - 3.5f) * 4.5f), 2f, 1.8f + 0.1f * i);
                        break;
                    case 15: Stomp(at + fwd * 12f, 9f); break;
                    case 16:
                        _dbgA = DebugPoint("Heart debug a", at + fwd * 12f + up * 6f);
                        Grasp(_dbgA, 2.5f, 1.3f);
                        break;
                    case 17: Recall(at + fwd * 20f, 60f, 2.5f); break;
                    case 18: HeartBreaks(at + fwd * 25f + up * 7f, at + fwd * 25f + up * 14f); break;
                    case 19:
                        _dbgA = DebugPoint("Heart debug a", at + fwd * 5f);
                        _dbgDown = Down(_dbgA, WarFamily.Ember);
                        break;
                    case 20: Rally(true, WarFamily.Ember); break;
                    case 21: Joined(at + fwd * 5f - right * 4f + up * 1.3f, at + fwd * 7f + right * 4f + up * 1.3f, WarFamily.Ember, WarFamily.Void); break;
                    case 22:
                        HeartSky.SetCentre(at + fwd * 40f);
                        _dbgAct = _dbgAct % 6 + 1;
                        HeartSky.Act(_dbgAct, 3f);
                        break;
                    default: HeartSky.End(3f); _dbgAct = 0; break;
                }
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: debug " + which + " failed: " + e.Message); }
        }

        private static Transform DebugPoint(string name, Vector3 at)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.transform.position = at;
            return go.transform;
        }

        private static void DebugStop()
        {
            if (_dbgDome != null) _dbgDome.End();
            if (_dbgThread != null) _dbgThread.End();
            if (_dbgFlood != null) _dbgFlood.End();
            if (_dbgWind != null) _dbgWind.End();
            if (_dbgString != null) _dbgString.End();
            if (_dbgBeam != null) _dbgBeam.End();
            if (_dbgDown != null) _dbgDown.Gone();
            if (_dbgWhich == 20) Rally(false, WarFamily.Ember);
            if (_dbgA != null) Object.Destroy(_dbgA.gameObject, 1f);
            if (_dbgB != null) Object.Destroy(_dbgB.gameObject, 1f);
            _dbgA = _dbgB = null;
            _dbgDome = null;
            _dbgThread = null;
            _dbgFlood = null;
            _dbgWind = null;
            _dbgString = null;
            _dbgBeam = null;
            _dbgDown = null;
            _dbgWhich = -1;
        }

        /// <summary>The scripts of the steered debug shows.</summary>
        private static void StepDebug(float dt)
        {
            if (_dbgWhich < 0) return;
            float was = _dbgT, t = _dbgT += dt;
            Vector3 right = Vector3.Cross(Vector3.up, _dbgDir);
            switch (_dbgWhich)
            {
                case 3:
                    if (_dbgDome == null) break;
                    if (was < 1f && t >= 1f) _dbgDome.Struck(_dbgDome.SealPoint(0));
                    if (was < 1.5f && t >= 1.5f) _dbgDome.Lance(_dbgDome.SealPoint(1), _dbgAt, 1f);
                    for (int i = 0; i < 3; i++) if (was < 2.5f + i && t >= 2.5f + i) _dbgDome.Seam(i, false);
                    if (was < 5.5f && t >= 5.5f) _dbgDome.Open();
                    break;
                case 7:
                    if (_dbgThread == null || _dbgA == null) break;
                    _dbgA.position += right * (Mathf.Sin(t * 1.3f) * dt * 2f);
                    _dbgThread.Power = 0.5f + 0.5f * Mathf.Sin(t * 0.8f);
                    _dbgThread.Healing = t > 1f && t < 3f;
                    _dbgThread.Sweeping = t > 2.2f && t < 3f;
                    if (was < 3.5f && t >= 3.5f) _dbgThread.Cut(_dbgThread.Knot);
                    if (was < 5.5f && t >= 5.5f) _dbgThread.Mend();
                    break;
                case 9:
                    if (_dbgFlood == null) break;
                    _dbgFlood.Warn = Mathf.Clamp01(t / 2.5f);
                    _dbgFlood.Level = t < 2.5f ? 0f : t < 6.5f ? Mathf.Clamp01((t - 2.5f) / 0.8f) : Mathf.Clamp01(1f - (t - 6.5f) / 1f);
                    break;
                case 10:
                    if (_dbgWind != null) _dbgWind.Power = Mathf.Clamp01(t / 1.5f);
                    break;
                case 11:
                    if (_dbgString == null) break;
                    if (t > 2f && t < 4f) _dbgString.StrainAt(Vector3.Lerp(_dbgAt + _dbgDir * 8f, _dbgString.Top, 0.3f), (t - 2f) / 2f);
                    if (was < 4f && t >= 4f) _dbgString.Cut();
                    break;
                case 12:
                    if (_dbgBeam == null) break;
                    float turn = t < 2f ? -45f : -45f + Mathf.Min(90f, (t - 2f) * 30f);
                    Vector3 from = _dbgAt + _dbgDir * 4f + Vector3.up * 7f, aim = Quaternion.AngleAxis(turn, Vector3.up) * _dbgDir;
                    _dbgBeam.Aim(from, (aim * 24f - Vector3.up * 7f).normalized);
                    _dbgBeam.Warn = Mathf.Clamp01(t / 2f);
                    _dbgBeam.Fire = t >= 2f && t < 5f;
                    break;
                case 16:
                    if (_dbgA != null) _dbgA.position += right * (Mathf.Cos(t * 2f) * dt * 2f);
                    break;
                case 19:
                    if (_dbgDown == null) break;
                    _dbgDown.Left = Mathf.Clamp01(1f - t / 6f);
                    if (was < 6f && t >= 6f) { _dbgDown.Rise(); _dbgDown = null; }
                    break;
                default: break;
            }
            if (t > 8.5f) DebugStop();
        }
    }
}
