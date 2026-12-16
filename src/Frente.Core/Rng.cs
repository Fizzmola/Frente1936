namespace Frente.Core
{
    /// <summary>Generador propio: misma semilla, misma secuencia, sin depender de la plataforma.</summary>
    public sealed class Rng
    {
        private const long Multiplier = 25214903917L;
        private const long Mask = 281474976710655L;
        private long state;

        public Rng(long seed)
        {
            // Semillas consecutivas deben dar partidas independientes: primero se mezclan.
            long h = seed * -7046029254386353131L;
            h = (h ^ ((h >> 32) & 4294967295L)) * -4658895280553007687L;
            h = (h ^ ((h >> 29) & 34359738367L)) * -7723592293110705685L;
            state = (h ^ ((h >> 32) & 4294967295L)) & Mask;
        }

        public long State()
        {
            return state;
        }

        public void Sync(StateCodec c)
        {
            state = c.Long(state);
        }

        private int Bits(int count)
        {
            state = (state * Multiplier + 11L) & Mask;
            return (int)(state >> (48 - count));
        }

        public double NextDouble()
        {
            long high = (long)Bits(26) << 27;
            return (high + Bits(27)) * (1.0 / 9007199254740992.0);
        }

        /// <summary>Valor centrado en 0, casi siempre entre -1 y 1.</summary>
        public double NextCentered()
        {
            return (NextDouble() + NextDouble() + NextDouble()) / 1.5 - 1.0;
        }
    }
}
