using UnityEngine;

namespace NeonSyndicate
{
    // The beacon in the home court: a splinter of the old Heart over a ring of bronze. In Free Roam it calls a Heartfall at once; in
    // the story from the day his pet is a Senior.
    public sealed partial class HeartfallSystem
    {
        private static readonly Vector2[] Spots =
        {
            new Vector2(-16f, 20f), new Vector2(14f, 18f), new Vector2(-14f, 12f), new Vector2(12f, 10f), new Vector2(-9f, 4f), new Vector2(9f, 2f), new Vector2(-18f, 28f), new Vector2(18f, 27f), new Vector2(-8f, -8f), new Vector2(8f, -10f)
        };

        private GameObject _beacon;
        private Renderer _beaconShard, _beaconRing;
        private Transform _beaconTurn;
        private Light _beaconLight;
        private Interactable _beaconHand;
        private HeartfallPanel _panel;
        private Blip _beaconMark;
        private float _beaconLook, _beaconRetry, _beaconQuiet;

        private void BuildBeacon()
        {
            _panel = gameObject.AddComponent<HeartfallPanel>();
            _panel.Owner = this;
            HeartGlass.Make(transform);
            Lessons();
        }

        private static void Lessons()
        {
            const string group = "Heartfall";
            MoveBook.Add("heart.beacon", group, "Call a Heartfall", "E", "Y", "At the splinter in your home court. Pick a tier and how many Echoes fight beside you. It carries you to the field.");
            MoveBook.Add("heart.seals", group, "Break the three seals", "Left mouse", "RB, RT", "They sit round the ward: one low, one higher, one highest. Ride up to the high ones. The map marks all three.");
            MoveBook.Add("heart.anchors", group, "Hold the anchors", "Your hands", "Your hands", "A line of light shows which one the wave wants. A lost anchor does not end the battle, it makes the Titan stronger.");
            MoveBook.Add("heart.song", group, "Anchor song", "E", "Hold Y", "A full anchor sings when you lay your hand on it: everything round it breaks. One you keep to the end takes a piece of the Titan's life.");
            MoveBook.Add("heart.wardens", group, "Every pair has one answer", "Guard: right mouse", "LB", "The first opens to a perfect guard. The second when the Link, or a roll, cuts the thread between them. The third when both fall together.");
            MoveBook.Add("heart.titan", group, "Get off the ground", "E beside your pet, then Space", "Hold Y beside your pet, then A", "Its crown and shoulders are high up: fight them from your pet's back. When the ground glows, be in the air or in the wind of an anchor.");
            MoveBook.Add("heart.tide", group, "The tide", "Space, or your pet", "A, or your pet", "It strikes once, and only those who stand on the ground. One jump clears it: go when the glow is brightest.");
            MoveBook.Add("heart.strings", group, "Cut the strings", "Hold right mouse, press C", "Hold LT, hold Y", "Open the Link and walk so that its line lies across a string. When the last one is cut the Titan falls on its hands.");
            MoveBook.Add("heart.one", group, "The race", "Hold C", "Hold Y, on foot", "Become one with your pet and strike the open heart: that counts more than twice. Every bit of harm turns the clock back.");
            MoveBook.Add("heart.down", group, "Down, not out", "Left mouse, or hold it", "RB, or hold it", "Beat one enemy in eight seconds and you rise. Your palm still fires, and your pet fights for it too.");
            MoveBook.Add("heart.rally", group, "Rally", "Strike", "Strike", "Under a quarter of your health every blow fills the Bond bar twice as fast.");
            MoveBook.Add("heart.fusion", group, "Shared Fusion", "Strike a marked enemy", "Strike a marked enemy", "A mark you left and an ally sets off, or one an ally left and you set off, strikes harder and fills the bar of both.");
            MoveBook.Add("heart.hands", group, "Take a hand", "Hold right mouse, press C", "Hold LT, hold Y", "Open the Link within fourteen metres of an ally and a second line runs from your gauntlet to theirs. It cuts like the first.");
            MoveBook.Add("heart.join", group, "Two as one", "Hold right mouse, tap C", "Hold LT, tap Y", "Unleash while an ally shows READY: they answer within three seconds and both blows become one.");
            MoveBook.Add("heart.glass", group, "Heartglass", "", "", "The one thing only a Heartfall gives: a petal of light on both gauntlets for each tier, each with a small gift of its own.");
        }

        private static bool BeaconOpen
        {
            get
            {
                if (FreeRoam) return true;
                CompanionRecord r = Game.Bonds != null ? Game.Bonds.Active : null;
                return r != null && BondSystem.StageOf(r) >= 2;
            }
        }

        private void TickBeacon()
        {
            if (Game.Player == null || !Game.IsPlaying) return;
            if (_beacon == null)
            {
                if (Time.time < _beaconRetry) return;
                _beaconRetry = Time.time + 2f;
                if (!HomeStands()) return;
                RaiseBeacon();
                return;
            }
            bool open = BeaconOpen;
            _beaconMark.Visible = open && !Running;
            if (open && !Save.Told) TellOfBeacon();
            float d = MathUtil.FlatDistance(Game.PlayerPosition, _beacon.transform.position);
            if (d > 160f) return;
            _beaconLook += Time.deltaTime;
            float beat = HeartFxRules.Beat(_beaconLook * 0.8f);
            HeartParts.Glow(_beaconShard, HeartParts.White, open ? 0.6f + 1.3f * beat : 0.12f);
            HeartParts.Glow(_beaconRing, HeartParts.Gold, open ? 0.5f + 0.9f * beat : 0.1f);
            _beaconLight.intensity = open ? 4f + 6f * beat : 0f;
            _beaconTurn.localPosition = Vector3.up * (1.15f + 0.07f * Mathf.Sin(_beaconLook * 1.3f));
            _beaconTurn.localRotation = Quaternion.Euler(0f, _beaconLook * 14f, 0f);
            if (d < 9f && open) MoveBook.Teach("heart.beacon");
        }

        /// <summary>Once in a playthrough, in a quiet moment: the splinter is awake, and where it stands.</summary>
        private void TellOfBeacon()
        {
            bool busy = Running || CombatDirector.InCombat || (Game.Missions != null && Game.Missions.Active != null) || Game.Hud == null || (Game.Cam != null && Game.Cam.InCinematic);
            _beaconQuiet = busy ? 0f : _beaconQuiet + Time.deltaTime;
            if (_beaconQuiet < 9f) return;
            Save.Told = true;
            Game.Hud.Banner("THE SPLINTER WAKES", "A great battle waits. Lay your hand on the golden light in your home court.", HeartParts.Gold, 6f);
            BattleSounds.Play(BattleSounds.Clip.Zone, WarFamily.Glass, Game.PlayerPosition + Vector3.up, 0.5f, 1.2f);
        }

        private static bool HomeStands()
        {
            Vector3 core;
            if (Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out core)) return false;
            return FreeRoam || (HearthSystem.Instance != null && HearthSystem.Instance.Mine);
        }

        /// <summary>It stands on the first free spot of the court near the Proving Ring.</summary>
        private void RaiseBeacon()
        {
            Vector3 at = new Vector3(Spots[0].x, 0.15f, Spots[0].y);
            for (int i = 0; i < Spots.Length; i++)
            {
                RaycastHit hit;
                Vector3 top = new Vector3(Spots[i].x, 12f, Spots[i].y);
                if (!Physics.Raycast(top, Vector3.down, out hit, 14f, Layers.GroundMask, QueryTriggerInteraction.Ignore) || hit.point.y > 0.6f) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 2.4f, hit.point + Vector3.up * 5f, 1.9f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                at = hit.point;
                break;
            }
            _beacon = new GameObject("Heartfall beacon");
            _beacon.transform.SetParent(transform, false);
            _beacon.transform.position = at;
            GameObject ring = HeartParts.Make("heart_seal", _beacon.transform, "glass", HeartParts.Gold, true);
            ring.transform.localPosition = Vector3.up * 0.12f;
            ring.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * 0.95f;
            _beaconRing = ring.GetComponent<Renderer>();
            GameObject turn = new GameObject("Splinter");
            turn.transform.SetParent(_beacon.transform, false);
            _beaconTurn = turn.transform;
            GameObject shard = HeartParts.Make("heart_shard_1", turn.transform, "heart", HeartParts.White, true);
            _beaconShard = shard.GetComponent<Renderer>();
            Bounds b = _beaconShard.bounds;
            float size = 2.7f / Mathf.Max(0.5f, Mathf.Max(b.size.y, Mathf.Max(b.size.x, b.size.z)));
            shard.transform.localScale = Vector3.one * size;
            shard.transform.localPosition = -(shard.GetComponent<MeshFilter>() != null ? shard.GetComponent<MeshFilter>().sharedMesh.bounds.center : Vector3.zero) * size + Vector3.up * 0.9f;
            GameObject l = new GameObject("Light");
            l.transform.SetParent(_beacon.transform, false);
            l.transform.localPosition = Vector3.up * 2f;
            _beaconLight = l.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.range = 13f;
            _beaconLight.color = HeartParts.Gold;
            _beaconLight.shadows = LightShadows.None;
            GameObject wall = new GameObject("Wall") { layer = Layers.World };
            wall.transform.SetParent(_beacon.transform, false);
            CapsuleCollider c = wall.AddComponent<CapsuleCollider>();
            c.radius = 0.7f;
            c.height = 3.4f;
            c.center = Vector3.up * 1.7f;
            _beaconMark = Blip.Add(BlipKind.Activity, null, at, HeartParts.Gold, "H", "Heartfall: call the great battle", false);
            _beaconHand = Interactable.Create("Heartfall beacon", at, 3.4f, "Press E to call a Heartfall", UseBeacon, _beacon.transform);
            _beaconHand.Priority = 4;
            _beaconHand.DynamicPrompt = () => BeaconOpen ? "Call a Heartfall" : "The splinter sleeps until your pet is a Senior";
            _beaconHand.Condition = () => !Running;
            Log.Info(LogPrefix + "The beacon stands at " + at.ToString("0.0") + ".");
        }

        private void UseBeacon()
        {
            if (!BeaconOpen)
            {
                Say("The splinter sleeps. It wakes when your pet is a Senior.", 4f);
                return;
            }
            MoveBook.Used("heart.beacon");
            _panel.Open(HeartfallPanel.Page.Call, null);
        }
    }
}
