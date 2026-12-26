using System;

namespace NeonSyndicate
{
    /// <summary>What a made sound is allowed to do while no recording of it exists.</summary>
    public struct SoundCalmRow
    {
        /// <summary>The row holds for every sound whose file name starts with this. The longest fitting row counts.</summary>
        public string Start;
        /// <summary>The share of its loudness that is left, 0 = the sound is gone.</summary>
        public float Level;
        /// <summary>For a loop with a steady tone: it is heard for On seconds and then silent for Off seconds. 0 = it plays on.</summary>
        public float On, Off;

        public SoundCalmRow(string start, float level, float on = 0f, float off = 0f)
        {
            Start = start;
            Level = level;
            On = on;
            Off = off;
        }
    }

    /// <summary>
    /// The calm of the made sounds, without the engine. The owner found them annoying, so while a sound has no recording it is
    /// gone, rarer or quieter: one table by file name, a shortest pause for sounds that come in rows, and one gate for every
    /// message sound. A recording takes no notice of the table: only the message gate holds for both.
    /// </summary>
    public static class SoundCalmRules
    {
        /// <summary>At most one message sound in so many seconds.</summary>
        public const float MessageGap = 2.5f;

        /// <summary>Seconds a small text at the edge of the screen stays silent after the last message sound.</summary>
        public const float NoteGap = 12f;
        /// <summary>No loop with a steady tone is heard for longer than this at a time.</summary>
        public const float MostTone = 4f;

        /// <summary>A caught attack that waits in his arm hums once in so many seconds.</summary>
        public const float HumGap = 5f;

        private static readonly SoundCalmRow[] Table =
        {
            // Menus and messages.
            new SoundCalmRow("uihover", 0f),
            new SoundCalmRow("uiclick", 0.4f),
            new SoundCalmRow("uiback", 0.4f),
            new SoundCalmRow("phoneopen", 0.45f),
            new SoundCalmRow("notify", 0.4f),
            new SoundCalmRow("beep", 0.3f),
            new SoundCalmRow("phonering", 0.4f),
            new SoundCalmRow("phonering_loop", 0.4f, 1.6f, 7.4f),
            new SoundCalmRow("heartbeat", 0.6f),
            new SoundCalmRow("slotspin", 0.6f),
            new SoundCalmRow("slotwin", 0.5f),
            new SoundCalmRow("missionpassed", 0.7f),
            new SoundCalmRow("missionfailed", 0.7f),
            new SoundCalmRow("starup", 0.6f),
            new SoundCalmRow("starslost", 0.6f),
            // Pickups.
            new SoundCalmRow("cashpickup", 0.5f),
            new SoundCalmRow("itempickup", 0.5f),
            new SoundCalmRow("healthpickup", 0.5f),
            new SoundCalmRow("armorpickup", 0.5f),
            new SoundCalmRow("collectible", 0.6f),
            new SoundCalmRow("crystalchime", 0.4f),
            new SoundCalmRow("loot_chime", 0.6f),
            // Places.
            new SoundCalmRow("cityloop", 0.4f),
            new SoundCalmRow("windloop", 0.8f),
            new SoundCalmRow("shardwood_mineral_canopy", 0f),
            new SoundCalmRow("oath_gallery_stone_resonance", 0f),
            new SoundCalmRow("original_04c", 0f),
            new SoundCalmRow("loot_chest_hum", 0.5f, 2f, 9f),
            new SoundCalmRow("crystal_war_hum", 0.5f, 3f, 14f),
            new SoundCalmRow("crystal_war_alarm", 0.35f),
            new SoundCalmRow("breach_loop", 0.7f, 3.5f, 9f),
            new SoundCalmRow("place_pull", 0.7f, 4f, 26f),
            new SoundCalmRow("place_room", 0f),
            new SoundCalmRow("place_rest", 0f),
            new SoundCalmRow("place_relicchord", 0.6f, 4f, 16f),
            new SoundCalmRow("town_bell", 0.6f),
            new SoundCalmRow("town_horn", 0f),
            new SoundCalmRow("town_pass", 0.7f),
            new SoundCalmRow("town_insects", 0.5f, 4f, 11f),
            new SoundCalmRow("veil_whisper", 0f),
            // The Underheart.
            new SoundCalmRow("underheart_04e_bed", 0.4f),
            new SoundCalmRow("underheart_04e_bed_serviceinterior", 0.4f, 4f, 18f),
            new SoundCalmRow("underheart_04e_bed_gardens", 0.4f, 4f, 18f),
            new SoundCalmRow("underheart_04e_bed_workshops", 0.4f, 4f, 18f),
            new SoundCalmRow("underheart_04e_detail", 0.5f),
            new SoundCalmRow("underheart_04e_detail_murmur", 0f),
            new SoundCalmRow("underheart_04e_detail_resonanttone", 0f),
            new SoundCalmRow("underheart_04e_detail_chime", 0.3f),
            new SoundCalmRow("underheart_04e_loop", 0.6f),
            new SoundCalmRow("underheart_04e_loop_formhum", 0.5f, 2.5f, 14f),
            new SoundCalmRow("underheart_04e_loop_receiver", 0.5f, 2f, 14f),
            new SoundCalmRow("underheart_04e_loop_liftmotor", 0.6f, 4f, 3f),
            new SoundCalmRow("underheart_04e_loop_beamlane", 0.5f, 3f, 3f),
            new SoundCalmRow("underheart_04e_uitrack", 0.4f),
            new SoundCalmRow("underheart_04e_uicard", 0.4f),
            new SoundCalmRow("underheart_04e_receiverping", 0.4f),
            // Hands, arms and gear that hum.
            new SoundCalmRow("battle_loaded", 0.45f),
            new SoundCalmRow("gadget_ready", 0.4f),
            new SoundCalmRow("gadget_chirp", 0.35f),
            new SoundCalmRow("arm_charge", 0.5f),
            new SoundCalmRow("arm_tick", 0.5f),
            new SoundCalmRow("arm_denied", 0.5f),
            new SoundCalmRow("gadget_denied", 0.4f),
            new SoundCalmRow("crystal_denied", 0.4f),
            new SoundCalmRow("crystal_chargeloop", 0.6f, 3.5f, 3f),
            new SoundCalmRow("crystal_beamloop", 0.7f),
            new SoundCalmRow("combat_heatwarn", 0.5f),
            new SoundCalmRow("combat_heatcritical", 0.4f),
            // Vehicles.
            new SoundCalmRow("enginesmall", 0.5f),
            new SoundCalmRow("enginev8", 0.5f),
            new SoundCalmRow("enginesport", 0.5f),
            new SoundCalmRow("enginetruck", 0.5f),
            new SoundCalmRow("enginebike", 0.5f),
            new SoundCalmRow("horn", 0.5f),
            new SoundCalmRow("siren", 0.5f),
            new SoundCalmRow("siren_loop", 0.5f, 4f, 5f),
            new SoundCalmRow("sirenyelp", 0.5f),
            new SoundCalmRow("sirenyelp_loop", 0.5f, 3f, 5f),
            new SoundCalmRow("caralarm", 0.4f),
            new SoundCalmRow("caralarm_loop", 0.4f, 2.4f, 5f),
            new SoundCalmRow("helicopter", 0.5f),
            new SoundCalmRow("helicopter_loop", 0.5f, 3f, 7f)
        };

        /// <summary>How many rows the table has.</summary>
        public static int Rows { get { return Table.Length; } }

        /// <summary>One row of the table (for the tests and the debug page).</summary>
        public static SoundCalmRow Row(int i) { return Table[i]; }

        /// <summary>The row that holds for a sound: the longest one its file name starts with. False when it plays as it was made.</summary>
        public static bool Find(string name, out SoundCalmRow row)
        {
            string slug = RecordedRules.Slug(name);
            int best = -1;
            for (int i = 0; i < Table.Length; i++)
                if (slug.StartsWith(Table[i].Start, StringComparison.Ordinal) && (best < 0 || Table[i].Start.Length > Table[best].Start.Length)) best = i;
            row = best < 0 ? new SoundCalmRow("", 1f) : Table[best];
            return best >= 0;
        }

        /// <summary>The share of its loudness a made sound keeps, 0 to 1.</summary>
        public static float Level(string name)
        {
            SoundCalmRow row;
            return Find(name, out row) ? row.Level : 1f;
        }

        /// <summary>True for a made sound that is not heard at all any more.</summary>
        public static bool Gone(string name) { return Level(name) <= 0f; }

        /// <summary>True for a made loop that is heard for a moment and then rests.</summary>
        public static bool Breathes(string name)
        {
            SoundCalmRow row;
            return Find(name, out row) && row.On > 0f && row.Off > 0f;
        }

        /// <summary>The samples of a made sound as they may be played: quieter, and a loop with a steady tone with long rests.</summary>
        public static float[] Shape(string name, float[] samples, int rate)
        {
            SoundCalmRow row;
            if (samples == null || samples.Length == 0 || !Find(name, out row)) return samples;
            float[] b = row.On > 0f && row.Off > 0f ? Breathe(samples, rate, row.On, row.Off) : samples;
            if (row.Level != 1f) for (int i = 0; i < b.Length; i++) b[i] *= row.Level;
            return b;
        }

        /// <summary>
        /// A loop that comes and goes: it plays for on seconds, swells in and dies away softly, and is silent for off seconds.
        /// The result is a loop again, on plus off seconds long.
        /// </summary>
        public static float[] Breathe(float[] loop, int rate, float on, float off)
        {
            int heard = Math.Max(1, (int)(on * rate)), all = heard + Math.Max(0, (int)(off * rate));
            float[] b = new float[all];
            float rise = Math.Min(0.5f, on * 0.3f) * rate, fall = Math.Min(1.2f, on * 0.45f) * rate;
            for (int i = 0; i < heard; i++)
            {
                float k = Math.Min(1f, Math.Min(i / rise, (heard - i) / fall));
                b[i] = loop[i % loop.Length] * k * k * (3f - 2f * k);
            }
            return b;
        }

        // ------------------------------------------------------------------ rarer

        /// <summary>The sounds that only say "there is a new line": they share one gate.</summary>
        public static bool IsMessage(SfxId id) { return id == SfxId.Notify || id == SfxId.PhoneRing || id == SfxId.Beep; }

        /// <summary>May a message sound start now? Not while somebody speaks, and not within MessageGap of the last one.</summary>
        public static bool Message(float now, float last, bool speaking) { return !speaking && now - last >= MessageGap; }

        /// <summary>
        /// May a small text at the edge of the screen ring? Hundreds of places show such texts, so it rests much longer than
        /// the news that matter (a mission, land in danger, an event). The text itself always shows.
        /// </summary>
        public static bool Note(float now, float last, bool speaking) { return !speaking && now - last >= NoteGap; }

        /// <summary>The shortest time between two starts of the same made sound, so that ten pickups are not ten chimes.</summary>
        public static float Gap(SfxId id)
        {
            switch (id)
            {
                case SfxId.UIClick: case SfxId.UIBack: return 0.08f;
                case SfxId.CashPickup: case SfxId.ItemPickup: case SfxId.HealthPickup: case SfxId.ArmorPickup: return 0.4f;
                case SfxId.CrystalChime: return 1.2f;
                case SfxId.Collectible: return 1f;
                case SfxId.Heartbeat: return 2f;
                case SfxId.Beep: return 1.5f;
                default: return 0f;
            }
        }

        /// <summary>
        /// How loud its owner wants a running sound, without the effects slider: what it plays at now, taken apart. With the
        /// slider at nothing that cannot be heard any more, then the loudness from before counts.
        /// </summary>
        public static float OwnLoudness(float plays, float slider, float before)
        {
            return slider > 0.001f ? plays / slider : before;
        }
    }
}
