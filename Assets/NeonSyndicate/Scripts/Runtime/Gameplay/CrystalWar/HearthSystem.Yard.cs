using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What stands in the yard: the crystal desk beside the core, the ward turrets, the crystals at the gate, the roost and
    /// the waygate, each growing with its level and going dark after a lost night. Also the desk's prompt, the waygate
    /// prompts at home and at claimed keeps, and the night's chest. Rebuilt only when something changed.
    /// </summary>
    public sealed partial class HearthSystem
    {
        private static readonly Vector3 DeskSpot = new Vector3(3.4f, 0.07f, 4.2f), GateSpot = new Vector3(4.5f, 0.07f, 11.5f), RoostSpot = new Vector3(-4.5f, 0.07f, 11.5f), ChestSpot = new Vector3(-4.4f, 0.07f, -0.5f);

        private Transform _root;
        private int _yardKey = -1;
        private readonly HearthTurret[] _turrets = new HearthTurret[2];
        private readonly List<Transform> _spin = new List<Transform>();
        private Interactable _deskPrompt, _waygatePrompt, _chestPrompt;
        private Transform _chest;

        /// <summary>Everything the look of the yard depends on, as one number.</summary>
        private int YardKey()
        {
            int k = _book.Offline ? 1 : 0;
            for (int i = 0; i < HearthRules.Modules; i++) k = k * 5 + _book.Built((HearthModule)i);
            k = k * 9 + (_book.Chest + 1);
            StrongholdSiteSave s = Game.Strongholds.Book.Status("hearthspire");
            for (int i = 0; s != null && s.Slots != null && i < s.Slots.Count; i++) k = k * 7 + (s.Slots[i] != null ? s.Slots[i].Module : 0);
            return k & 0x7fffffff;
        }

        /// <summary>Builds or rebuilds the yard when a level, the chest or the fort's own towers changed.</summary>
        private void FitYard()
        {
            bool near = Distance < ShowRange;
            if (_book.Stage != NightStage.Running)
            {
                int key = YardKey();
                if (_root == null || key != _yardKey)
                {
                    // Far away nothing has to be built.
                    if (!near && _root == null) return;
                    BuildYard();
                    _yardKey = key;
                }
            }
            if (_root != null && _root.gameObject.activeSelf != near) _root.gameObject.SetActive(near);
        }

        private void BuildYard()
        {
            ClearYard();
            GameObject go = new GameObject("Hearthspire home");
            go.transform.SetParent(transform, false);
            go.transform.position = _ground;
            _root = go.transform;
            BuildDesk();
            BuildTowers(_book.Built(HearthModule.Watchtower));
            BuildBulwark(_book.Built(HearthModule.Bulwark));
            BuildRoost(_book.Built(HearthModule.Conservatory));
            BuildWaygate(_book.Built(HearthModule.FlightDais));
            BuildChest();
        }

        private void ClearYard()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _yardKey = -1;
            _spin.Clear();
            for (int i = 0; i < _turrets.Length; i++) _turrets[i] = null;
            _deskPrompt = _waygatePrompt = _chestPrompt = null;
            _chest = null;
            DropGuard();
        }

        /// <summary>A crystal family's stone, dark while the modules are offline.</summary>
        private Transform Stone(string family, int pick, Vector3 at, Quaternion turn, float height, bool cluster)
        {
            Transform t = HearthLook.Crystal(_root, family, pick, at, turn, height, cluster);
            if (_book.Offline)
                foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    Material[] dark = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < dark.Length; i++) dark[i] = Mats.DarkMetal;
                    r.sharedMaterials = dark;
                }
            return t;
        }

        private void Lamp(Vector3 at, string family, float range, float strength)
        {
            if (!_book.Offline) HearthLook.Lamp(_root, at, LookPower.Light(family), range, strength);
        }

        // ================================================================== the desk

        private void BuildDesk()
        {
            HearthLook.Foot(_root, DeskSpot, 0.95f);
            Transform eye = HearthLook.Crystal(_root, "glass", 0, DeskSpot + new Vector3(0f, 1.05f, 0f), Quaternion.Euler(0f, 20f, 0f), 0.62f, false);
            _spin.Add(eye);
            HearthLook.Lamp(_root, DeskSpot + new Vector3(0f, 1.7f, 0f), LookPower.Light("glass"), 5f, 1.5f);
            _deskPrompt = Interactable.Create("Hearthspire / desk", _ground + DeskSpot, 2.1f, "Hearthspire: build and defend", OpenPanel, _root);
            _deskPrompt.HeightTolerance = 2f;
            _deskPrompt.Condition = delegate { return _mine && _book.Stage != NightStage.Running && !_panel.IsOpen; };
            _deskPrompt.Blocked = delegate { return _mine && _book.Stage == NightStage.Running ? "The desk waits until the night is over" : ""; };
            _deskPrompt.DynamicPrompt = delegate
            {
                if (_book.Offline) return "Hearthspire: repair the modules";
                return _book.Stage == NightStage.Announced || _book.Stage == NightStage.Calling ? "Hearthspire: the night waits" : "Hearthspire: build and defend";
            };
        }

        private void OpenPanel()
        {
            MoveBook.Used("home.core");
            if (_panel != null && !_panel.Open()) Note("Not now.", 2f);
        }

        // ================================================================== towers and turrets

        /// <summary>Where the turrets stand: on the fort's own watchtowers if it has any, else on the front wall.</summary>
        private Vector3 TurretSpot(int index)
        {
            StrongholdSiteSave s = Game.Strongholds != null && Game.Strongholds.Book != null ? Game.Strongholds.Book.Status("hearthspire") : null;
            int side = index == 0 ? -1 : 1;
            for (int i = 0; s != null && s.Slots != null && i < s.Slots.Count; i++)
            {
                if (s.Slots[i] == null || s.Slots[i].Module != (int)FortModule.Watchtower) continue;
                Vector3 p = StrongholdPlacement.Socket(i);
                if ((p.x < 0f ? -1 : 1) == side) return new Vector3(p.x, 6.07f, p.z);
            }
            return new Vector3(side * 10f, 2.2f, -14.85f);
        }

        private void BuildTowers(int level)
        {
            for (int i = 0; i < HearthRules.TowerCount(level) && i < _turrets.Length; i++)
            {
                Vector3 at = TurretSpot(i);
                _turrets[i] = HearthTurret.Create(_root, _ground + at, 180f);
                _turrets[i].SetSilent(_book.Offline);
                // Storm crystals at the tower's foot, taller with every level.
                float inward = at.x < 0f ? 1f : -1f, foot = at.y > 4f ? 3.1f : 1.5f;
                for (int k = 0; k <= level; k++)
                    Stone("storm", k, new Vector3(at.x + inward * (foot + 0.25f * (k % 2)), 0.05f, Mathf.Max(-12.6f, at.z) + (k - level * 0.5f) * 1.05f), Quaternion.Euler(k * 4f - 6f, 70f * k, inward * -7f), 0.8f + 0.42f * level - 0.22f * (k % 2), k == 1);
                Lamp(new Vector3(at.x + inward * foot, 2.2f, Mathf.Max(-12.6f, at.z)), "storm", 5f + 1.2f * level, 1.1f + 0.35f * level);
            }
        }

        // ================================================================== the bulwark at the gate

        private void BuildBulwark(int level)
        {
            if (level <= 0) return;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k <= level; k++)
                    Stone("glass", k + (side > 0 ? 1 : 0), new Vector3(side * (4.7f + 0.95f * k), 0.05f, -12.75f + 0.35f * (k % 2)), Quaternion.Euler(-5f, 50f * k + (side > 0 ? 25f : 0f), side * (5f + 2f * k)), 0.95f + 0.5f * level - 0.35f * k, k == 0 && level > 1);
            }
            Lamp(new Vector3(0f, 1.6f, -12.4f), "glass", 6f + 1.5f * level, 0.9f + 0.35f * level);
        }

        // ================================================================== the roost

        private void BuildRoost(int level)
        {
            if (level <= 0) return;
            HearthLook.Disc(_root, RoostSpot + new Vector3(0f, 0.02f, 0f), 1.7f, LookPower.Light("ember"), _book.Offline ? 0.04f : 0.14f);
            for (int k = 0; k < 2 + level; k++)
            {
                float a = (200f + k * (140f / (1 + level))) * Mathf.Deg2Rad;
                Stone("ember", k, RoostSpot + new Vector3(Mathf.Cos(a) * 1.9f, -0.02f, -Mathf.Sin(a) * 1.9f), Quaternion.Euler(8f, k * 63f, 0f), 0.55f + 0.24f * level + 0.2f * (k % 2), k == 0);
            }
            for (int k = 0; k < 2 + level; k++)
            {
                float a = (30f + k * 58f) * Mathf.Deg2Rad;
                Vector3 at = RoostSpot + new Vector3(Mathf.Cos(a) * 2.4f, -0.02f, Mathf.Sin(a) * 1.5f);
                LookField.Add(k % 2 == 0 ? "fern_1" : "periwinkle_1", "teal", _root.localToWorldMatrix * Matrix4x4.TRS(at, Quaternion.Euler(0f, k * 77f, 0f), Vector3.one * (0.9f + 0.1f * k)), _root);
            }
            Lamp(RoostSpot + new Vector3(0f, 1.8f, 0f), "ember", 5f + level, 1.2f + 0.3f * level);
        }

        // ================================================================== the waygate

        private void BuildWaygate(int level)
        {
            if (level <= 0) return;
            WaygateStones(_root, GateSpot, 0f, level, _book.Offline);
            _waygatePrompt = Interactable.Create("Hearthspire / waygate", _ground + GateSpot, 1.9f, "Waygate: travel to a keep", OpenWaygate, _root);
            _waygatePrompt.HeightTolerance = 2f;
            _waygatePrompt.Condition = delegate { return _book.Level(HearthModule.FlightDais) > 0 && _book.Stage != NightStage.Running && !_panel.IsOpen; };
            _waygatePrompt.Blocked = delegate { return _book.Level(HearthModule.FlightDais) > 0 && _book.Stage == NightStage.Running ? "The waygate sleeps until the night is over" : ""; };
            _waygatePrompt.DynamicPrompt = WaygateLine;
        }

        /// <summary>Two tall crystals leaning together over a violet disc: the same sign at home and at a keep.</summary>
        private void WaygateStones(Transform parent, Vector3 at, float yaw, int level, bool dark)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            float tall = 2.3f + 0.4f * level;
            for (int side = -1; side <= 1; side += 2)
            {
                Transform big = HearthLook.Crystal(parent, "void", side > 0 ? 1 : 0, at + turn * new Vector3(side * 1.35f, -0.05f, 0f), turn * Quaternion.Euler(0f, 90f, side * 13f), tall, false);
                Transform small = HearthLook.Crystal(parent, "void", 2, at + turn * new Vector3(side * 1.75f, -0.05f, 0.45f), turn * Quaternion.Euler(9f, 30f, side * -11f), tall * 0.42f, false);
                if (!dark) continue;
                foreach (Transform t in new[] { big, small })
                    foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
                    {
                        Material[] mats = new Material[r.sharedMaterials.Length];
                        for (int i = 0; i < mats.Length; i++) mats[i] = Mats.DarkMetal;
                        r.sharedMaterials = mats;
                    }
            }
            if (dark) return;
            HearthLook.Disc(parent, at + new Vector3(0f, 0.02f, 0f), 1.15f, LookPower.Light("void"), 0.28f);
            HearthLook.Lamp(parent, at + new Vector3(0f, 1.5f, 0f), LookPower.Light("void"), 6f, 1.7f);
        }

        // ================================================================== the night's chest

        private void BuildChest()
        {
            if (_book.Chest < 0) return;
            Color c = LootLight(_book.Chest);
            GameObject go = new GameObject("Night chest");
            go.transform.SetParent(_root, false);
            go.transform.localPosition = ChestSpot;
            go.transform.localRotation = Quaternion.Euler(0f, 125f, 0f);
            _chest = go.transform;
            Shapes.Box("Body", _chest, new Vector3(0f, 0.32f, 0f), new Vector3(1.15f, 0.64f, 0.7f), Mats.DarkMetal, false);
            Shapes.Box("Lid", _chest, new Vector3(0f, 0.7f, 0f), new Vector3(1.22f, 0.16f, 0.78f), Mats.Metal, false);
            Shapes.Box("Seam", _chest, new Vector3(0f, 0.6f, 0f), new Vector3(1.19f, 0.05f, 0.75f), Mats.Emissive(c, 2.4f), false);
            Shapes.Box("Lock", _chest, new Vector3(0f, 0.52f, 0.37f), new Vector3(0.2f, 0.26f, 0.06f), Mats.Emissive(c, 2f), false);
            LookProps.NightChest(_chest, c);
            HearthLook.Crystal(_chest, "glass", 0, new Vector3(-0.42f, 0.76f, 0f), Quaternion.Euler(0f, 0f, 14f), 0.4f, false);
            HearthLook.Crystal(_chest, "glass", 1, new Vector3(0.4f, 0.76f, 0.05f), Quaternion.Euler(0f, 40f, -12f), 0.32f, false);
            HearthLook.Lamp(_chest, new Vector3(0f, 1.3f, 0f), c, 5.5f, 1.9f);
            _chestPrompt = Interactable.Create("Hearthspire / night chest", _ground + ChestSpot, 2.1f, "Open the night's chest", OpenChest, _root);
            _chestPrompt.HeightTolerance = 2f;
            _chestPrompt.Priority = 1;
        }

        private static Color LootLight(int rarity)
        {
            switch ((Rarity)Mathf.Clamp(rarity, 0, (int)Rarity.Mythic))
            {
                case Rarity.Mythic: return new Color(1f, 0.35f, 0.45f);
                case Rarity.Legendary: return new Color(1f, 0.72f, 0.25f);
                case Rarity.Epic: return new Color(0.72f, 0.42f, 1f);
                default: return new Color(0.35f, 0.7f, 1f);
            }
        }

        private void OpenChest()
        {
            if (Game.Loot == null)
            {
                Note("The chest will not open yet.", 3f);
                return;
            }
            int rarity = _book.TakeChest();
            if (rarity < 0) return;
            Vector3 at = _ground + ChestSpot + Vector3.up;
            LootGun gun = Game.Loot.NewGun(GearScore.Bump((Rarity)rarity), LootSource.Champion);
            if (gun != null && !Game.Loot.AddToBackpack(gun, true)) Game.Loot.SpawnDrop(gun, at, true);
            Color c = LootLight(rarity);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(at, c, Calm ? 2f : 6f, 16f, 0.6f);
                Game.Fx.CrystalBurst(at, c, 26, 1.6f);
            }
            HearthSounds.Play(HearthSounds.Clip.Rise, at, 0.9f, 1.05f, 60f);
            Log.Info(LogPrefix + "Night chest opened: " + (Rarity)rarity + ".");
        }

        // ================================================================== buying

        /// <summary>What is missing to raise a module by one level, or null when it can be bought.</summary>
        public string PriceProblem(HearthModule m)
        {
            if (_book.Offline) return "Repair the modules first.";
            HearthCost c = HearthRules.CostOf(m, _book.Built(m) + 1);
            if (c == null) return "Complete.";
            if (Game.Economy == null || Game.Materials == null) return "Not ready.";
            if (!Game.Economy.CanAfford(c.Money)) return "Not enough money.";
            for (int i = 0; i < c.Materials.Length; i++) if (!Game.Materials.Has(c.Materials[i], c.Counts[i])) return "Materials missing.";
            return null;
        }

        /// <summary>Buys the next level of a module: takes the price, raises it and shows it in the yard.</summary>
        public bool Buy(HearthModule m)
        {
            if (PriceProblem(m) != null) return false;
            HearthCost c = HearthRules.CostOf(m, _book.Built(m) + 1);
            _price.Clear();
            for (int i = 0; i < c.Materials.Length; i++) _price.Add(new KeyValuePair<string, int>(c.Materials[i], c.Counts[i]));
            if (!Game.Materials.Spend(_price)) return false;
            if (!Game.Economy.Spend(c.Money, "Hearthspire") || !_book.Raise(m))
            {
                foreach (KeyValuePair<string, int> p in _price) Game.Materials.Add(p.Key, p.Value, false);
                return false;
            }
            Risen(m);
            return true;
        }

        /// <summary>Brings every module back after a lost night.</summary>
        public bool RepairAll()
        {
            int cost = HearthRules.RepairCost(_book.Sum);
            if (!_book.Offline || Game.Economy == null || !Game.Economy.Spend(cost, "Hearthspire repair")) return false;
            _book.Repair();
            HearthSounds.Play(HearthSounds.Clip.Rise, At(0f, 2f, 3f), 1f, 1f, 90f);
            _yardKey = -1;
            Note("The modules light up again.", 4f);
            return true;
        }

        private void Risen(HearthModule m)
        {
            _yardKey = -1;
            FitYard();
            Vector3 at = m == HearthModule.Watchtower ? TurretSpot(_book.Built(m) >= 3 ? 1 : 0) : m == HearthModule.Bulwark ? new Vector3(0f, 1f, -13f) : m == HearthModule.Conservatory ? RoostSpot : GateSpot;
            Color c = LookPower.Light(HearthRules.FamilyOf(m));
            HearthSounds.Play(HearthSounds.Clip.Rise, _ground + at + Vector3.up, 1f, 1f, 90f);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(_ground + at + Vector3.up * 1.6f, c, Calm ? 2f : 6f, 24f, 0.8f);
                Game.Fx.CrystalBurst(_ground + at + Vector3.up, c, 30, 2f);
            }
            if (m == HearthModule.FlightDais) MoveBook.Teach("home.waygate");
            Banner(HearthRules.NameOf(m).ToUpperInvariant() + ", LEVEL " + _book.Built(m), HearthRules.Gives(m, _book.Built(m)), c, 5f);
            Log.Info(LogPrefix + HearthRules.NameOf(m) + " raised to level " + _book.Built(m) + ".");
        }

        // ================================================================== the frame

        private void TickYard(float dt)
        {
            if (_root == null || !_root.gameObject.activeSelf) return;
            for (int i = 0; i < _spin.Count; i++) if (_spin[i] != null) _spin[i].Rotate(0f, 26f * dt, 0f, Space.World);
            int level = _book.Level(HearthModule.Watchtower);
            int tier = _fight != null ? _tier : GearScore.Tier;
            for (int i = 0; i < _turrets.Length; i++) if (_turrets[i] != null) _turrets[i].Tick(dt, level, tier);
            TickGuard(dt);
        }
    }
}
