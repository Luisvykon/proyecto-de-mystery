namespace MysteryHunt.Core
{
    /// <summary>Azar con semilla: la misma semilla produce la misma partida en cualquier equipo.</summary>
    public sealed class Rng
    {
        private uint state;

        public Rng(uint seed)
        {
            this.state = seed == 0u ? 1u : seed;
        }

        /// <summary>De 0 a menos de 1.</summary>
        public float Next()
        {
            uint x = this.state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            this.state = x;
            return (float)((x >> 8) / 16777216.0);
        }

        public float Range(float min, float max) { return min + (max - min) * this.Next(); }

        /// <summary>Entero de 0 a count - 1.</summary>
        public int Index(int count) { return (int)(this.Next() * count); }

        public bool Chance(float probability) { return this.Next() < probability; }
    }
}
