using UnityEngine;

namespace NeonSyndicate
{
    public static partial class BattleFx
    {
        /// <summary>How many things DebugShow knows.</summary>
        public const int DebugCount = 12;

        /// <summary>What DebugShow puts up for a number.</summary>
        public static string DebugName(int what)
        {
            switch (what)
            {
                case 0: return "Lines of all four families";
                case 1: return "Rings of all four families";
                case 2: return "Cones of all four families";
                case 3: return "Flares on the hands of the player";
                case 4: return "Bolts and impacts";
                case 5: return "Crew fighters (nearest people)";
                case 6: return "Wards (nearest people)";
                case 7: return "The five answers";
                case 8: return "Beams";
                case 9: return "Fields";
                case 10: return "Clash";
                default: return "Shatter (nearest person or creature)";
            }
        }

        /// <summary>
        /// Puts one of the battle looks in front of the player, for pictures: 0 lines, 1 rings, 2 cones, 3 flares, 4 bolts
        /// and impacts, 5 crew, 6 wards, 7 answers, 8 beams, 9 fields, 10 clash, 11 shatter. The four families stand side by
        /// side from left to right: Ember, Storm, Void, Glass.
        /// </summary>
        public static void DebugShow(int what)
        {
            PlayerController player = Game.Player;
            if (player == null || Root == null) return;
            Transform t = player.transform;
            Vector3 ahead = new Vector3(t.forward.x, 0f, t.forward.z).normalized, right = new Vector3(ahead.z, 0f, -ahead.x), feet = t.position;
            for (int i = 0; i < Families; i++)
            {
                WarFamily f = (WarFamily)i;
                Vector3 lane = feet + right * ((i - 1.5f) * 3.2f) + ahead * 3f;
                switch (what)
                {
                    case 0: Line(lane, lane + ahead * 9f, 1.4f, f, 4f); break;
                    case 1: Ring(lane + ahead * 3f, 1.5f, f, 4f); break;
                    case 2: Cone(lane, ahead, 6f, 22f, f, 4f); break;
                    case 3:
                        if (player.Rig != null) Flare(i < 2 ? player.Rig.HandL : player.Rig.HandR, f, 0.22f, 3f + (i & 1));
                        break;
                    case 4: DebugBolt(f, lane + Vector3.up * 1.2f, ahead); break;
                    case 7:
                        for (int a = 1; a <= 5; a++) Answer((BattleAnswer)a, lane + ahead * ((a - 1) * 1.6f) + Vector3.up * 1.2f, lane - ahead * 4f + Vector3.up * 1.2f, f, 1f);
                        break;
                    case 8: _debug.Beam(f, lane + Vector3.up * 1.3f, lane + ahead * 8f + Vector3.up * 0.4f); break;
                    case 9: Zone(lane + ahead * 3f, 1.4f, f, 5f); break;
                    case 10: _debug.Clash(f, (WarFamily)((i + 1) & 3), lane + Vector3.up * 1.2f, lane + ahead * 6f + Vector3.up * 1.2f, (i - 1.5f) / 1.5f); break;
                    default: break;
                }
            }
            if (what == 5 || what == 6 || what == 11) DebugPeople(what, feet);
        }

        private static BattleFxDebug _debugHost;

        private static BattleFxDebug _debug
        {
            get
            {
                if (_debugHost == null) _debugHost = Root.gameObject.AddComponent<BattleFxDebug>();
                return _debugHost;
            }
        }

        private static void ResetDebug() { _debugHost = null; }

        private static void DebugBolt(WarFamily f, Vector3 at, Vector3 ahead)
        {
            GameObject bolt = Bolt(f, 1f);
            if (bolt == null) return;
            bolt.transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
            _debug.Fly(bolt, f, ahead);
        }

        private static readonly Collider[] _near = new Collider[48];

        private static void DebugPeople(int what, Vector3 feet)
        {
            int n = Physics.OverlapSphereNonAlloc(feet, 30f, _near, ~0, QueryTriggerInteraction.Ignore), done = 0;
            CharacterBase last = null;
            for (int i = 0; i < n && done < (what == 11 ? 1 : 8); i++)
            {
                CharacterBase c = _near[i] != null ? _near[i].GetComponentInParent<CharacterBase>() : null;
                if (c == null || c == last || c.IsPlayer) continue;
                last = c;
                WarFamily f = (WarFamily)(done & 3);
                if (what == 5)
                {
                    NpcController npc = c as NpcController;
                    if (npc == null) continue;
                    CrewLook look = Crew(npc, f, (done / 4 + done) & 3);
                    look.Flare((done & 1) == 0, 1f);
                }
                else if (what == 6) Ward(c, f).Set(1f - 0.2f * done);
                else
                {
                    Shatter(c, f, 1f);
                    _debug.Back(c);
                }
                done++;
            }
            for (int i = 0; i < n; i++) _near[i] = null;
        }
    }

    /// <summary>Moves the things DebugShow put up: a bolt that flies and lands, a beam and a clash that stay for a while.</summary>
    public sealed class BattleFxDebug : MonoBehaviour
    {
        private readonly GameObject[] _bolts = new GameObject[4];
        private readonly Vector3[] _ways = new Vector3[4];
        private readonly float[] _flown = new float[4];
        private readonly BeamLook[] _beams = new BeamLook[4];
        private readonly ClashLook[] _clashes = new ClashLook[4];
        private readonly Vector3[] _a = new Vector3[4], _b = new Vector3[4], _c = new Vector3[4], _d = new Vector3[4];
        private readonly float[] _balance = new float[4];
        private float _beamLeft, _clashLeft, _backLeft;
        private CharacterBase _back;

        /// <summary>A living body that was shattered for a picture comes back after a few seconds.</summary>
        public void Back(CharacterBase who)
        {
            _back = who;
            _backLeft = 3.5f;
        }

        public void Fly(GameObject bolt, WarFamily f, Vector3 way)
        {
            int i = (int)f & 3;
            if (_bolts[i] != null) BattleFx.Return(_bolts[i]);
            _bolts[i] = bolt;
            _ways[i] = way;
            _flown[i] = 0f;
        }

        public void Beam(WarFamily f, Vector3 from, Vector3 to)
        {
            int i = (int)f & 3;
            if (_beams[i] == null) _beams[i] = BattleFx.Beam(f);
            _a[i] = from;
            _b[i] = to;
            _beamLeft = 5f;
        }

        public void Clash(WarFamily mine, WarFamily theirs, Vector3 from, Vector3 to, float balance)
        {
            int i = (int)mine & 3;
            if (_clashes[i] == null) _clashes[i] = BattleFx.Clash(mine, theirs);
            _c[i] = from;
            _d[i] = to;
            _balance[i] = balance;
            _clashLeft = 5f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < 4; i++)
            {
                if (_bolts[i] != null)
                {
                    _flown[i] += dt * 9f;
                    _bolts[i].transform.position += _ways[i] * (dt * 9f);
                    if (_flown[i] > 12f)
                    {
                        BattleFx.Impact(_bolts[i].transform.position, -_ways[i], (WarFamily)i, 1f);
                        BattleFx.Return(_bolts[i]);
                        _bolts[i] = null;
                    }
                }
                if (_beams[i] != null)
                {
                    if (_beamLeft > 0f) _beams[i].Set(_a[i], _b[i], 0.25f);
                    else { _beams[i].Off(); _beams[i] = null; }
                }
                if (_clashes[i] != null)
                {
                    if (_clashLeft > 0f) _clashes[i].Set(_c[i], _d[i], Mathf.Clamp(_balance[i] + 0.3f * Mathf.Sin(Time.time * 2f), -1f, 1f));
                    else { _clashes[i].End(i < 2); _clashes[i] = null; }
                }
            }
            _beamLeft -= dt;
            if (_backLeft > 0f)
            {
                _backLeft -= dt;
                if (_backLeft <= 0f && _back != null && !_back.IsDead) BattleFx.Unshatter(_back);
            }
            _clashLeft -= dt;
        }
    }
}
