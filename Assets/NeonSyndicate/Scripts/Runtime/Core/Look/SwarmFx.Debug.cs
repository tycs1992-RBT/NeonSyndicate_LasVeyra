using UnityEngine;

namespace NeonSyndicate
{
    public static partial class SwarmFx
    {
        private static SwarmDebugRow _row;

        private static void ResetDebug() { _row = null; }

        /// <summary>
        /// Shows the four kinds in four rows in front of the camera, each in ten states side by side: walking (in a small
        /// circle, to judge the feet), winding up, leaping, hit, marked, floating, rising, frozen, burning and breaking.
        /// Every three seconds a chain runs through the walkers. Calling it again takes the rows away.
        /// </summary>
        public static void DebugRow()
        {
            if (_row != null)
            {
                Object.Destroy(_row.gameObject);
                _row = null;
                return;
            }
            Camera cam = Camera.main;
            if (cam == null || !Use()) return;
            GameObject go = new GameObject("Swarm debug row");
            _row = go.AddComponent<SwarmDebugRow>();
            _row.Begin(cam);
            WaveRoar(1, WarFamily.Ember);
        }
    }

    /// <summary>Keeps the swarmers of SwarmFx.DebugRow moving and draws them. Looks only: nothing here can be hit.</summary>
    public sealed class SwarmDebugRow : MonoBehaviour
    {
        private const int States = 10;

        private const int Swept = 8;
        private readonly SwarmAgent[] _agents = new SwarmAgent[SwarmMesh.Kinds * States + Swept];
        private readonly Vector3[] _sweptWay = new Vector3[Swept];
        private readonly Vector3[] _spot = new Vector3[SwarmMesh.Kinds * States + Swept];
        private Vector3 _right, _ahead;
        private float _age, _chainAt = 2f;
        private float _yaw;

        /// <summary>Lays the rows out on the ground in front of this camera.</summary>
        public void Begin(Camera cam)
        {
            Vector3 ahead = cam.transform.forward;
            ahead.y = 0f;
            _ahead = ahead.sqrMagnitude > 1e-4f ? ahead.normalized : Vector3.forward;
            _right = new Vector3(_ahead.z, 0f, -_ahead.x);
            _yaw = Mathf.Atan2(-_ahead.x, -_ahead.z) * Mathf.Rad2Deg;
            Vector3 eye = cam.transform.position, normal;
            Vector3 feet = Game.Player != null ? Game.Player.transform.position : eye + Vector3.down * 1.6f;
            Vector3 origin = BattleFx.Ground(new Vector3(eye.x, feet.y, eye.z) + _ahead * 7f, out normal);
            Vector3 middle = origin - _ahead * 5.2f;
            for (int e = 0; e < Swept; e++)
            {
                float angle = (-70f + e * 20f) * Mathf.Deg2Rad;
                int i = SwarmMesh.Kinds * States + e;
                _sweptWay[e] = _ahead * Mathf.Cos(angle) + _right * Mathf.Sin(angle);
                _spot[i] = middle + _sweptWay[e] * 2.3f;
                _agents[i] = new SwarmAgent { Pos = _spot[i], Yaw = Mathf.Atan2(-_sweptWay[e].x, -_sweptWay[e].z) * Mathf.Rad2Deg, Kind = 0, Size = 1f, Phase = e * 0.41f };
            }
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int s = 0; s < States; s++)
                {
                    int i = k * States + s;
                    _spot[i] = origin + _right * ((s - (States - 1) * 0.5f) * 1.7f) + _ahead * (k * 2.4f);
                    _agents[i] = new SwarmAgent { Pos = _spot[i], Yaw = _yaw, Kind = k, Size = 0.9f + 0.1f * ((i * 7) % 4), Phase = i * 0.37f };
                }
        }

        /// <summary>

        /// Eight mites in a half ring before the row. Every 3.2 seconds one wide blow from the middle of the ring kills them

        /// all at once: each is thrown outwards, lands and breaks, then eight new ones climb out.

        /// </summary>

        private void Sweep(float dt)

        {

            int first = SwarmMesh.Kinds * States;

            float cycle = Mathf.Repeat(_age, 3.2f);

            for (int e = 0; e < Swept; e++)

            {

                int i = first + e;

                SwarmAgent a = _agents[i];

                if (cycle < 1.6f)

                {

                    a.Dying = 0f;

                    a.Lift = 0f;

                    a.Pos = _spot[i];

                    a.Rise = 1f - Mathf.Clamp01(cycle / 0.5f);

                    a.Phase += 0.3f * dt;

                }

                else

                {

                    if (a.Dying <= 0f) { a.Push = SwarmFeelRules.Throw(_sweptWay[e] * (4f + e), e / (float)Swept); SwarmFx.Thrown(a.Pos, 0, a.Push); }

                    a.Dying = Mathf.Min(1f, (cycle - 1.6f) / SwarmMesh.GoneSeconds + 0.001f);

                    if (a.Dying < SwarmMesh.ThrownShare) { a.Pos += new Vector3(a.Push.x, 0f, a.Push.z) * dt; a.Lift = SwarmFeelRules.ThrowLift(a.Dying); }

                }

                _agents[i] = a;

            }

        }


        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _age += dt;
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int s = 0; s < States; s++)
                {
                    int i = k * States + s;
                    SwarmAgent a = _agents[i];
                    float beat = Mathf.Repeat(_age + k * 0.21f, 2.4f);
                    switch (s)
                    {
                        case 0:
                        {
                            // Walks a small circle at the speed of its kind, so planted feet can be judged against the ground.
                            float speed = k == 1 ? 5f : k == 0 ? 3.2f : k == 2 ? 1.8f : 2.2f, radius = 0.7f, angle = _age * speed / radius + k;
                            a.Pos = _spot[i] + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
                            a.Yaw = angle * Mathf.Rad2Deg + 90f;
                            a.Phase += speed * dt;
                            break;
                        }
                        case 1:
                            a.Wind = Mathf.Clamp01(beat / 0.9f) * (beat < 1.1f ? 1f : 0f);
                            if (beat < 1.1f && beat + dt >= 1.1f) SwarmFx.Bite(a.Pos, k);
                            break;
                        case 2:
                            a.Leap = beat < 0.7f ? beat / 0.7f : 0f;
                            a.Lift = Mathf.Sin(a.Leap * Mathf.PI) * 1.1f;
                            break;
                        case 3:
                            if (beat < dt) { a.Hurt = 1f; a.Push = -_ahead * 5f; SwarmFx.Hit(a.Pos, k, (WarFamily)((k + 1) & 3), a.Push); }
                            else a.Hurt = Mathf.Max(0f, a.Hurt - dt / 0.15f);
                            break;
                        case 4:
                            a.Mark = 1 + (((int)(_age / 2.4f) + k) & 3);
                            a.Phase += 0.4f * dt;
                            break;
                        case 5:
                            a.Lift = 1f;
                            a.Mark = 3;
                            break;
                        case 6:
                            a.Rise = 1f - Mathf.Clamp01(beat / 0.8f);
                            if (beat < dt) SwarmFx.Spawn(a.Pos, k);
                            break;
                        case 7:
                            a.Frozen = beat < 1.8f ? 1f : 1f - (beat - 1.8f) / 0.6f;
                            break;
                        case 8:
                            a.Burn = Mathf.Clamp01(beat / 1.2f) * (beat < 2f ? 1f : 1f - (beat - 2f) / 0.4f);
                            a.Phase += 2f * dt;
                            break;
                        default:
                            if (beat < 1.2f) { a.Dying = 0f; a.Lift = 0f; a.Pos = _spot[i]; }
                            else
                            {
                                if (a.Dying <= 0f) { a.Push = SwarmFeelRules.Throw((_right * (k % 2 == 0 ? 1f : -1f) - _ahead * 0.3f) * 6f, 0.5f); SwarmFx.Thrown(a.Pos, k, a.Push); }
                                a.Dying = Mathf.Min(0.999f, (beat - 1.2f) / SwarmMesh.GoneSeconds);
                                if (a.Dying < SwarmMesh.ThrownShare) { a.Pos += new Vector3(a.Push.x, 0f, a.Push.z) * dt; a.Lift = SwarmFeelRules.ThrowLift(a.Dying); }
                                if (beat - 1.2f > SwarmMesh.GoneSeconds) a.Dying = 1f;
                            }
                            break;
                    }
                    _agents[i] = a;
                }
            if (_age >= _chainAt)
            {
                _chainAt = _age + 3f;
                WarFamily f = (WarFamily)((int)(_age / 3f) & 3);
                // One chain through eight bodies of a row, so the bolt and its bursts can be judged.
                int line = ((int)(_age / 3f) & 3) * States;
                for (int k = 0; k + 1 < 8; k++) SwarmFx.Chain(_agents[line + k + 1].Pos, _agents[line + k + 2].Pos, f);
                for (int s = 0; s + 1 < States; s++) SwarmFx.Chain(_agents[(SwarmMesh.Kinds - 1) * States + s].Pos, _agents[(SwarmMesh.Kinds - 1) * States + s + 1].Pos, f);
            }
            Sweep(dt);
            SwarmFx.Pack(_agents, _agents.Length);
            SwarmDraw.Draw(_agents, _agents.Length, Camera.main);
            SwarmFx.Step(dt);
        }
    }
}
