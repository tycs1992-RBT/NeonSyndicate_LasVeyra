namespace NeonSyndicate
{
    /// <summary>
    /// The seeded random source of the war books (xorshift on 32 bits). The same seed gives the same numbers on every
    /// machine, so a siege replays exactly from its seed and its requests. Pure, tested offline.
    /// </summary>
    public sealed class WarRandom
    {
        private uint _state;

        public WarRandom(int seed)
        {
            _state = Scramble(unchecked((uint)seed));
            if (_state == 0u) _state = 0x9E3779B9u;
        }

        /// <summary>A stream of its own for one keep (stream) and one occasion (serial) in one world (seed).</summary>
        public static WarRandom For(int seed, int stream, int serial)
        {
            return new WarRandom(Hash(seed, stream, serial));
        }

        /// <summary>Mixes three numbers into one seed.</summary>
        public static int Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)a) * 16777619u;
                h = Scramble(h);
                h = (h ^ (uint)b) * 16777619u;
                h = Scramble(h);
                h = (h ^ (uint)c) * 16777619u;
                return (int)Scramble(h);
            }
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>0 (included) to 1 (excluded).</summary>
        public float Value()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }

        /// <summary>min (included) to max (excluded).</summary>
        public float Range(float min, float max)
        {
            return min + (max - min) * Value();
        }

        /// <summary>min (included) to max (excluded); min when the range is empty.</summary>
        public int Range(int min, int max)
        {
            if (max <= min) return min;
            return min + (int)(NextUInt() % (uint)(max - min));
        }

        private static uint Scramble(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
