using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// Everybody with a voice of their own: the people of the story, the quests, the ring, the camps and the keeps. One row for
    /// each voice: the voice id, m (man), w (woman), b (boy) or g (girl), and the names it goes by before a line, in lower
    /// case. How such a voice sounds stands in tools/sound/speech_voices.json, which must know every id of this table.
    /// </summary>
    public static partial class SpeechCast
    {
        private static readonly string[] People =
        {
            // The family and the people of the main story (Docs/STORY.md).
            "malik|m|malik|malik veyr|you|malik's voice|your reflection",
            "luma|g|luma|luma veyr",
            "mara_solane|w|mara solane|mara",
            "ion_solane|b|ion solane|ion",
            "jax_calder|m|jax calder|jax",
            "nico_ash|m|nico ash|nico",
            "dante_rook|m|dante rook|dante",
            "june_pyre|w|june pyre|june",
            "iris_moon|w|iris moon|iris",
            "officer_valez|w|officer valez|captain valez|valez",
            "sable_knox|w|sable knox|sable",
            "shard_warden|m|shard warden|the shard warden",
            "third_eye|m|third eye|the third eye",
            "false_king|m|the false king|false king",
            "wolf_seeker|m|wolf seeker",
            "glass_row_hunter|m|glass row hunter",
            "glass_row_bruiser|m|glass row bruiser",
            "ember_envoy|m|ember court envoy",
            "canal_choir|w|canal choir",
            "red_moth_courier|m|red moth courier",
            // The keepers of the Underheart, the ring and the phone.
            "nessa_vale|w|nessa vale|nessa",
            "tamsin_reyes|w|tamsin reyes|tamsin",
            "corin_pell|m|corin pell|corin",
            "odile_marsh|w|odile marsh",
            "ilse_varro|w|ilse varro",
            "bram_achterberg|m|bram achterberg",
            "ansel_whit|m|ansel whit",
            "ser_brannoch|m|ser brannoch",
            "ilven_sarrow|m|ilven sarrow|sarrow",
            "the_collector|m|the collector",
            "bike_runner|m|bike runner|bike courier|runner",
            // The guilds and the roads.
            "oren_vasque|m|oren vasque",
            "ines_farrow|w|ines farrow",
            "roscoe_tull|m|roscoe tull",
            "rhosyn_hale|w|captain rhosyn hale|rhosyn hale",
            "tamsin_vey|w|warden tamsin vey",
            "sister_oona|w|sister oona",
            "abel_finch|m|abel finch",
            "aurel_brandt|m|aurel brandt|recorded voice|ship's log",
            "casper_reed|m|casper reed|frozen log|the grove, in a man's voice",
            "pilar_quint|w|pilar quint",
            "vesper_lane|w|vesper lane",
            "milo_lane|m|milo lane",
            "philippa_dunn|w|philippa dunn",
            "bernadette_okoro|w|bernadette okoro",
            "delphine_roux|w|delphine roux",
            "petra_holm|w|petra holm",
            "pell_varga|w|pell varga",
            "linnet_ashby|w|linnet ashby",
            "hattie_dunn|w|hattie dunn",
            "madame_orrery|w|madame orrery",
            "hauler_bettina|w|hauler bettina",
            "doc_abara|w|doc abara",
            "wren_holt|w|wren holt",
            "pilgrim_saska|w|pilgrim saska",
            "gil_sutter|m|gil sutter",
            "kaz_umber|m|kaz umber",
            "marcel_dray|m|marcel dray",
            "teo_marsh|m|teo marsh",
            "hollis_quade|m|hollis quade",
            "ezra_pell|m|ezra pell",
            "brother_oslo|m|brother oslo",
            "deacon_ferro|m|deacon ferro",
            "doorman_fitch|m|doorman fitch",
            "old_man_coyle|m|old man coyle",
            "kite|b|kite",
            "conductor_maren|w|conductor maren",
            "the_road|m|the road",
            "mirror_queen|w|mirror wraith queen",
            "archive|w|archive record|sealed record|instrument guide|announcement",
            // The camps and travellers of the outer lands.
            "ansa_walker|w|ansa the walker",
            "doro_quill|w|doro quill",
            "hale_morrow|m|hale morrow",
            "ivo_warden|m|ivo of the wardens",
            "oren_tallow|m|oren tallow",
            "sela_varn|w|sela varn",
            // The wardens of the city.
            "warden_horn|m|warden horn|police scanner",
            "crystal_wardens|m|crystal wardens",
            // The captains of the keeps.
            "ash_marshal|m|ash marshal|the ash marshal",
            "dead_air_deacon|m|dead air deacon|the dead air deacon",
            "tower_steward|m|tower steward|the tower steward",
            "cold_magistrate|m|cold magistrate|the cold magistrate",
            "dustcrown_baron|m|dustcrown baron|the dustcrown baron",
            "eave_warlord|m|eave warlord|the eave warlord",
            "thousandfold_hostess|w|thousandfold hostess|the thousandfold hostess",
            "drowned_cantor|m|drowned cantor|the drowned cantor",
        };

        // From the rows above: a name to its voice id, a name to its kind, and all voice ids once.
        private static readonly Dictionary<string, string> Ids = new Dictionary<string, string>();
        private static readonly Dictionary<string, char> Kinds = new Dictionary<string, char>();
        private static readonly List<string> Own = new List<string>();

        static SpeechCast()
        {
            for (int i = 0; i < People.Length; i++)
            {
                string[] row = People[i].Split('|');
                Own.Add(row[0]);
                for (int k = 2; k < row.Length; k++)
                {
                    Ids[row[k]] = row[0];
                    Kinds[row[k]] = row[1][0];
                }
            }
        }

        /// <summary>The voice ids of all named people.</summary>
        public static IReadOnlyList<string> Everybody { get { return Own; } }
    }
}
