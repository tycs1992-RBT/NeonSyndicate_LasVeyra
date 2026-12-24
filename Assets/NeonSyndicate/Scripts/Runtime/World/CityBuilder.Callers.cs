using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The callers: where radio masts of steel lattice stood on empty lots, a slim needle of dark iron rises from a stepped
    /// stone foot. Bands of gold hold it, crystal fins climb it in a turn, and the great stone on its tip is lit at night.
    /// The voices of the radio are sent from here.
    /// </summary>
    public sealed partial class CityBuilder
    {
        private const float CallerTall = 52f;

        private void Caller(Vector3 p)
        {
            Material stone = Mats.Concrete, iron = Mats.DarkMetal;
            Get(p, stone, 1f).Cylinder(0, p - Vector3.up * 0.1f, 3.4f, 3.2f, 0.7f, 8, Quaternion.identity, true, UVMode.World);
            Get(p, stone, 1f).Cylinder(0, p + Vector3.up * 0.6f, 2.5f, 2.3f, 0.9f, 8, Quaternion.identity, true, UVMode.World);
            Get(p, stone, 1f).Cylinder(0, p + Vector3.up * 1.5f, 1.55f, 1.05f, 4.2f, 8, Quaternion.identity, true, UVMode.World);
            Quaternion turn = Quaternion.Euler(0f, Mathf.Repeat(p.x * 7.3f + p.z * 3.1f, 360f), 0f);
            for (int i = 0; i < 4; i++)
            {
                // Four buttresses lean on the foot of the needle.
                Vector3 way = turn * Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward, low = p + way * 2.35f + Vector3.up * 0.6f, high = p + way * 0.55f + Vector3.up * 8.6f;
                Get(low, stone, 1f).Cylinder(0, low, 0.42f, 0.22f, (high - low).magnitude, 5, Quaternion.FromToRotation(Vector3.up, (high - low).normalized), true, UVMode.World);
            }
            float from = 5.4f;
            float[] tall = { 16f, 15f, 14f }, wide = { 0.78f, 0.56f, 0.38f, 0.22f };
            for (int k = 0; k < 3; k++)
            {
                Vector3 foot = p + Vector3.up * from;
                Get(foot, iron, 1f).Cylinder(0, foot, wide[k], wide[k + 1] + 0.04f, tall[k], 8, turn, false, UVMode.World);
                Band(foot + Vector3.up * 0.1f, wide[k] + 0.14f, 0.34f);
                Band(foot + Vector3.up * (tall[k] * 0.5f), (wide[k] + wide[k + 1]) * 0.5f + 0.12f, 0.16f);
                from += tall[k];
            }
            for (int i = 0; i < 9; i++)
            {
                // Fins of crystal climb the needle in a slow turn and lean outwards.
                float up = 9f + i * 4.5f, r = Mathf.Lerp(0.78f, 0.24f, up / CallerTall);
                Vector3 way = turn * Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward, root = p + Vector3.up * up + way * r * 0.7f;
                Quaternion lean = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.6f + way).normalized);
                float size = Mathf.Lerp(2.6f, 1.2f, i / 8f);
                Material lit = Mats.SignalLamp(i % 3 == 1 ? 1 : 2, true);
                Get(root, lit, 1f).Cylinder(0, root, size * 0.05f, size * 0.12f, size * 0.35f, 5, lean, false);
                Get(root, lit, 1f).Cylinder(0, root + lean * Vector3.up * (size * 0.35f), size * 0.12f, 0.01f, size * 0.65f, 5, lean, false);
            }
            Band(p + Vector3.up * (from - 0.2f), 0.46f, 0.5f);
            Stone(p + Vector3.up * (from + 0.2f), 0.85f, 5.2f, 2);
            for (int i = 0; i < 4; i++)
            {
                Vector3 way = turn * Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                Stone(p + Vector3.up * (from - 0.6f) + way * 0.62f, 0.20f, 1.9f, 1);
            }
            AddBoxCollider(p + Vector3.up * 0.7f, new Vector3(5.4f, 1.5f, 5.4f), turn);
            AddCapsule(p, 1.35f, CallerTall);
        }
    }
}
