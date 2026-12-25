using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The foe rim (F5): at night, in dark halls and in the Veil every living enemy carries a thin edge of its family's
    /// colour. This is the one place that marks and unmarks. Five times a second it walks the people and the creatures,
    /// gives the renderers of the hostile ones a few high rendering layer bits (LookFoeRules) and takes them off again
    /// when the enemy dies, kneels, calms down or leaves. Every frame it sets the strength for all look shaders and moves
    /// the bits of the locked target and of a blow being wound up. The shaders read the bits per object (LookFoeRim in
    /// LookCommon.hlsl), so the batching stays whole and no material is made. People of the town, pets and the hero are
    /// never marked. By day the strength is zero, nothing is walked and the bits come off.
    /// </summary>
    public sealed class LookFoes : MonoBehaviour
    {
        private sealed class Entry
        {
            public NpcController Person;
            public Creature Beast;
            public Transform Root;
            public int Code, Seen;
            public uint Word;
            public readonly List<Renderer> Marked = new List<Renderer>(8);
        }

        private static readonly int FoeId = Shader.PropertyToID("_LookFoe"), TintId = Shader.PropertyToID("_LookFoeTint");
        private static readonly int WeatherId = Shader.PropertyToID("_LookWeather"), InsideId = Shader.PropertyToID("_LookInside");
        private static readonly Dictionary<int, Entry> Live = new Dictionary<int, Entry>();
        private static readonly List<int> Gone = new List<int>(16);
        private static readonly List<Renderer> Found = new List<Renderer>(32);
        private static readonly HashSet<int> Friends = new HashSet<int>();
        private static readonly Vector4[] Tints = new Vector4[8];
        private static LookFoes _instance;
        private static float _strength, _next, _force = -1f, _forceUntil;
        private static int _turn;
        private static bool _all;

        /// <summary>The strength the shaders draw with now, and how many enemies and renderers carry the bits.</summary>
        public static float Strength { get { return _strength; } }
        public static int Marked { get { return Live.Count; } }
        public static int MarkedRenderers { get; private set; }

        /// <summary>Takes every bit off again and switches the rim off (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            ClearAll();
            Friends.Clear();
            _instance = null;
            _strength = 0f; _next = 0f; _force = -1f; _forceUntil = 0f; _turn = 0; _all = false;
            MarkedRenderers = 0;
            Shader.SetGlobalVector(FoeId, Vector4.zero);
        }

        /// <summary>Starts the look by itself once a scene is loaded (safe to call again).</summary>
        public static void Begin()
        {
            if (_instance != null || !Application.isPlaying) return;
            GameObject go = new GameObject("Look foes");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<LookFoes>();
        }

        /// <summary>
        /// For looking at it at once: holds the strength at this value for so many seconds whatever the hour, and with
        /// everyone true also rims every person and creature near the hero (the town too) in the four colours by turns.
        /// </summary>
        public static void Show(float strength = 1f, float seconds = 30f, bool everyone = true)
        {
            Begin();
            _force = Mathf.Max(0f, strength);
            _forceUntil = Time.unscaledTime + seconds;
            _all = everyone;
            _next = 0f;
        }

        private void Awake()
        {
            for (int c = 0; c < Tints.Length; c++)
            {
                Vector3 t = LookFoeRules.Tint(c);
                Tints[c] = new Vector4(t.x, t.y, t.z, 0f);
            }
            Shader.SetGlobalVectorArray(TintId, Tints);
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            ClearAll();
            Shader.SetGlobalVector(FoeId, Vector4.zero);
            _instance = null;
        }

        private void Update()
        {
            float now = Time.unscaledTime, goal = 0f;
            bool forced = _force >= 0f && now < _forceUntil;
            if (!forced) { _force = -1f; _all = false; }
            if (forced) goal = _force;
            else if (LookMats.On) goal = Goal();
            _strength = LookFoeRules.Ease(_strength, goal, Time.unscaledDeltaTime);
            Shader.SetGlobalVector(FoeId, new Vector4(_strength, LookFoeRules.WideAt, LookFoeRules.FadeFrom, LookFoeRules.FadeTo));
            if (_strength <= 0f && goal <= 0f)
            {
                if (Live.Count > 0) ClearAll();
                return;
            }
            if (now >= _next)
            {
                _next = now + 0.2f;
                Shader.SetGlobalVectorArray(TintId, Tints);
                Walk();
            }
            Quick();
        }

        /// <summary>The strength the hour, the roof, the depth and the Veil ask for.</summary>
        private static float Goal()
        {
            Vector4 weather = Shader.GetGlobalVector(WeatherId);
            float hall = Shader.GetGlobalFloat(InsideId), veil = Game.Inner != null ? Game.Inner.Blend : 0f;
            if (Game.Player != null)
            {
                float y = Game.Player.transform.position.y;
                if (y < -30f || y > 700f) hall = 1f;
            }
            return LookFoeRules.Strength(weather.y, weather.x, hall, veil);
        }

        /// <summary>Finds who is an enemy now, refreshes their renderers (bodies are pooled and rebuilt) and unmarks the rest.</summary>
        private static void Walk()
        {
            _turn++;
            Vector3 eye = Game.Player != null ? Game.Player.transform.position : Vector3.zero;
            float reach = (LookFoeRules.FadeTo + 10f) * (LookFoeRules.FadeTo + 10f);
            HordeBoss boss = HordeBoss.Instance;
            List<NpcController> people = NpcController.All;
            for (int i = 0; i < people.Count; i++)
            {
                NpcController n = people[i];
                if (n == null || !n.isActiveAndEnabled || n.IsPlayer || n.NeverHarmed) continue;
                if ((n.transform.position - eye).sqrMagnitude > reach) continue;
                bool foe = n.IsHostileToPlayer;
                if (!foe && !(_all && !n.IsDead)) continue;
                int code;
                if (boss != null && boss.Body == n) code = LookFoeRules.Code((int)boss.FamilyNow);
                else if (n.FightsWithCrystal) code = LookFoeRules.Code((int)n.CrewFamily);
                else if (n.IsCreature) code = OfSpecies(n.CreatureSpecies);
                else code = foe ? LookFoeRules.Neutral : 1 + (i & 3);
                Keep(n.GetInstanceID(), n.transform, n, null, code);
            }
            List<Creature> beasts = Creature.All;
            for (int i = 0; i < beasts.Count; i++)
            {
                Creature c = beasts[i];
                if (c == null || !c.isActiveAndEnabled || c.NeverHarmed) continue;
                if ((c.transform.position - eye).sqrMagnitude > reach) continue;
                bool foe = c.IsHostileToPlayer && !Friend(c);
                if (!foe && !(_all && !c.IsDead)) continue;
                int code = boss != null && boss.Body == c ? LookFoeRules.Code((int)boss.FamilyNow) : OfSpecies(c.Species);
                Keep(c.GetInstanceID(), c.transform, null, c, code);
            }
            Gone.Clear();
            int renderers = 0;
            foreach (KeyValuePair<int, Entry> e in Live)
            {
                if (e.Value.Seen != _turn) Gone.Add(e.Key);
                else renderers += e.Value.Marked.Count;
            }
            for (int i = 0; i < Gone.Count; i++)
            {
                Paint(Live[Gone[i]], 0u);
                Live.Remove(Gone[i]);
            }
            MarkedRenderers = renderers;
        }

        /// <summary>A creature that walks with the hero is never a foe; the answer is kept per creature.</summary>
        private static bool Friend(Creature c)
        {
            int id = c.GetInstanceID();
            if (Friends.Contains(id)) return true;
            if (c.GetComponent<CompanionController>() == null) return false;
            Friends.Add(id);
            return true;
        }

        /// <summary>The colour code of a species: the family of the crystal it carries, else the warm neutral.</summary>
        private static int OfSpecies(CreatureSpecies species)
        {
            CreatureCrystals.Vein vein;
            return species != null && CreatureCrystals.Find(species.Id, out vein) ? LookFoeRules.Code((int)vein.Family) : LookFoeRules.Neutral;
        }

        private static void Keep(int id, Transform root, NpcController person, Creature beast, int code)
        {
            Entry e;
            if (!Live.TryGetValue(id, out e))
            {
                e = new Entry { Person = person, Beast = beast, Root = root };
                Live[id] = e;
            }
            e.Seen = _turn;
            e.Code = code;
            // What left this body since the last walk (a pooled mesh handed on, a dropped weapon) loses the bits at once.
            for (int i = 0; i < e.Marked.Count; i++)
            {
                Renderer old = e.Marked[i];
                if (old != null && !old.transform.IsChildOf(root)) Set(old, 0u);
            }
            e.Marked.Clear();
            root.GetComponentsInChildren(true, Found);
            e.Word = State(e);
            for (int i = 0; i < Found.Count; i++)
            {
                Renderer r = Found[i];
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                Set(r, e.Word);
                e.Marked.Add(r);
            }
            Found.Clear();
        }

        /// <summary>Every frame, for the few marked bodies only: the locked target and the blow being wound up.</summary>
        private static void Quick()
        {
            foreach (KeyValuePair<int, Entry> pair in Live)
            {
                Entry e = pair.Value;
                if (e.Root == null) continue;
                uint word = State(e);
                if (word == e.Word) continue;
                e.Word = word;
                Paint(e, word);
            }
        }

        private static uint State(Entry e)
        {
            CharacterBase who = e.Person != null ? (CharacterBase)e.Person : e.Beast;
            if (who == null) return 0u;
            CharacterBase locked = Game.Player != null && Game.Player.Combat != null ? Game.Player.Combat.LockTarget : null;
            int wind = 0;
            if (e.Person != null) wind = e.Person.IsWindingUp ? 3 : 0;
            else if (e.Beast != null) wind = LookFoeRules.WindLevel(e.Beast.WindupProgress);
            return LookFoeRules.Word(e.Code, locked == who, wind, false);
        }

        private static void Paint(Entry e, uint word)
        {
            for (int i = 0; i < e.Marked.Count; i++)
                if (e.Marked[i] != null) Set(e.Marked[i], word);
            if (word == 0u) e.Marked.Clear();
        }

        private static void Set(Renderer r, uint word)
        {
            uint had = r.renderingLayerMask, want = LookFoeRules.Apply(had, word);
            if (want != had) r.renderingLayerMask = want;
        }

        private static void ClearAll()
        {
            foreach (KeyValuePair<int, Entry> e in Live) Paint(e.Value, 0u);
            Live.Clear();
            MarkedRenderers = 0;
        }
    }
}
