using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>For pictures: the five bosses with made bodies and the Glacier Titan next to each other, without a fight.</summary>
    public static partial class LookBossBodies
    {
        private static GameObject _row;

        private static readonly string[] RowNames = { "Valve Guardian", "Veilglass Castellan", "Vaultbreaker", "Stormroot Sovereign", "Kiln Regent", "Glacier Titan" };
        // Metres of ground each one takes, and how high its name hangs.
        private static readonly float[] RowWide = { 4.2f, 4.6f, 6.4f, 5.6f, 8.6f, 5.4f }, RowHigh = { 3.6f, 5.0f, 5.0f, 6.4f, 8.6f, 5.6f };

        private static void ResetRow() { _row = null; }

        /// <summary>Stands all six in a row 13 m in front of the player, facing the player. They cannot fight, and a second call builds them anew.</summary>
        public static void Row()
        {
            Clear();
            if (Game.Player == null) return;
            Transform who = Game.Player.transform;
            Vector3 f = MathUtil.Flat(who.forward);
            f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            Vector3 right = new Vector3(f.z, 0f, -f.x);
            float yaw = MathUtil.YawOf(-f), all = 0f, x = 0f;
            for (int i = 0; i < RowWide.Length; i++) all += RowWide[i];
            _row = new GameObject("Look boss row");
            for (int i = 0; i < RowNames.Length; i++)
            {
                Vector3 at = PedManager.Ground(who.position + f * 13f + right * (x + RowWide[i] * 0.5f - all * 0.5f));
                x += RowWide[i];
                GameObject go = new GameObject("Row " + RowNames[i]);
                go.transform.SetParent(_row.transform, false);
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                try
                {
                    switch (i)
                    {
                        case 0: Machine(go, UnderBossShapes04E.ValveGuardian(), LookBossBodyRules.Valve); break;
                        case 1: Walker(go, HumanoidCreature.GolemForeman, 2.2f, 7); break;
                        case 2: Machine(go, UnderBossShapes04E.Vaultbreaker(), LookBossBodyRules.Vault); break;
                        case 3: Walker(go, HumanoidCreature.GlacierTitan, 2.8f, 9); break;
                        case 4: Machine(go, UnderBossShapes04E.KilnRegent(), LookBossBodyRules.King); break;
                        default: Walker(go, HumanoidCreature.GlacierTitan, 0f, 0); break;
                    }
                }
                catch (System.Exception e)
                {
                    Log.Exception("Look boss row, " + RowNames[i], e);
                }
                Name(RowNames[i], at + Vector3.up * RowHigh[i], yaw);
            }
            Log.Info("Look boss row: " + string.Join(", ", RowNames) + (LookMats.On ? "" : " (the look is off: these are the old shapes)"));
        }

        /// <summary>Takes the row away.</summary>
        public static void Clear()
        {
            if (_row != null) Object.Destroy(_row);
            _row = null;
        }

        /// <summary>
        /// Lights every weak point of the row the way the fights do: 0 is dark (vented, dead), 1 is the glow at rest, 3 is wide open.
        /// </summary>
        public static void RowGlow(float k)
        {
            if (_row == null) return;
            foreach (MeshRenderer r in _row.GetComponentsInChildren<MeshRenderer>())
            {
                string n = r.name;
                bool fire = n == "Hull" || n == "Torso", weak = n == "Valve" || n == "Core" || n == "Crown" || n == "Regulator" || n.StartsWith("Seam", System.StringComparison.Ordinal);
                if (fire) UnderBossFx.Emission(r, new Color(1f, 0.36f, 0.08f) * Mathf.Max(0.1f, 1.8f * k));
                else if (weak) UnderBossFx.Emission(r, new Color(1f, 0.68f, 0.28f) * Mathf.Max(0.05f, 1.1f * k));
            }
            foreach (LookBossWalker w in _row.GetComponentsInChildren<LookBossWalker>()) w.Show = k;
        }

        private static void Machine(GameObject go, MachineSpec spec, string boss)
        {
            MachineRig rig = UnderBossMachine.Build(spec, go.transform, go, true);
            Dress(rig, boss);
            UnderBossMachine.Untag(rig);
        }

        private static void Walker(GameObject go, HumanoidCreature kind, float scale, int colours)
        {
            Appearance look = Appearance.ForCreature(kind, new System.Random(7));
            if (scale > 0f)
            {
                look.CreatureScale = scale;
                look.ArmorColor = colours;
            }
            HumanoidRig rig = HumanoidRig.Build(go, look, 2);
            // The arms hang a little away from the body, as they do in the fight.
            rig.UpperArmL.localRotation = QMath.AZ(-10f);
            rig.UpperArmR.localRotation = QMath.AZ(10f);
            rig.ForearmL.localRotation = rig.ForearmR.localRotation = QMath.AX(-16f);
        }

        private static void Name(string words, Vector3 at, float yaw)
        {
            Font font = Mats.UIFont;
            if (font == null) return;
            GameObject go = new GameObject("Label " + words);
            go.transform.SetParent(_row.transform, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw + 180f, 0f));
            TextMesh t = go.AddComponent<TextMesh>();
            t.font = font;
            t.text = words;
            t.fontSize = 64;
            t.characterSize = 0.045f;
            t.anchor = TextAnchor.LowerCenter;
            t.alignment = TextAlignment.Center;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = LookMats.On ? LookMats.Text(font) : font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
