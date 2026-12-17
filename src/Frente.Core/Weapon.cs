namespace Frente.Core
{
    /// <summary>
    /// Arma descrita solo con datos de juego. El nombre es texto para mostrar:
    /// la simulación no distingue un modelo histórico de otro.
    /// </summary>
    public sealed class Weapon
    {
        public string Name = "";
        public int Rounds;
        public int ReloadTicks;
        public int IntervalTicks;
        /// <summary>Dispersión con el arma bien apuntada, en radianes.</summary>
        public double Spread;
        public double DamageMin;
        public double DamageMax;
        /// <summary>Distancia a la que la IA considera útil disparar.</summary>
        public double Range;

        public Weapon(string name, int rounds, int reloadTicks, int intervalTicks, double spread, double damageMin, double damageMax, double range)
        {
            Name = name;
            Rounds = rounds;
            ReloadTicks = reloadTicks;
            IntervalTicks = intervalTicks;
            Spread = spread;
            DamageMin = damageMin;
            DamageMax = damageMax;
            Range = range;
        }

        /// <summary>De tiro rápido: cada disparo desestabiliza menos que el de un cerrojo.</summary>
        public bool Automatic()
        {
            return IntervalTicks < 15;
        }
    }

    /// <summary>Qué lleva cada clase en cada bando. Un escenario puede cambiarlo sin tocar la lógica.</summary>
    public sealed class Arsenal
    {
        public static readonly string[] Classes = new string[] { "rifle", "support", "assault", "medic" };
        public const int Medic = 3;
        private readonly Weapon[] weapons = new Weapon[2 * 4];

        public Arsenal()
        {
            for (int side = 0; side < 2; side++)
            {
                Set(side, 0, new Weapon("Fusil", 5, 60, 30, 0.012, 40.0, 90.0, 150.0));
                Set(side, 1, new Weapon("Fusil ametrallador", 20, 80, 8, 0.04, 40.0, 90.0, 150.0));
                Set(side, 2, new Weapon("Subfusil", 30, 60, 3, 0.055, 22.0, 38.0, 40.0));
                // El sanitario lleva un mosquetón: fusil corto, algo menos preciso y de menos alcance.
                Set(side, Medic, new Weapon("Mosquetón", 5, 60, 30, 0.016, 40.0, 90.0, 110.0));
            }
        }

        public void Set(int side, int kind, Weapon weapon)
        {
            weapons[side * Classes.Length + kind] = weapon;
        }

        public Weapon Get(int side, int kind)
        {
            return weapons[side * Classes.Length + kind];
        }
    }
}
