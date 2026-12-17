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
        /// <summary>Cadencia fija del jugador cuando es distinta de la cadencia con pausas de la IA.</summary>
        public int PlayerIntervalTicks;
        /// <summary>Dispersión con el arma bien apuntada, en radianes.</summary>
        public double Spread;
        public double DamageMin;
        public double DamageMax;
        /// <summary>Distancia a la que la IA considera útil disparar.</summary>
        public double Range;
        /// <summary>F03-032: arma corta de reserva. Tiro a tiro aunque su cadencia sea alta.</summary>
        public bool Sidearm;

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
            return IntervalTicks < 15 && !Sidearm;
        }

        /// <summary>Pistola provisional (F03-032): 8 cartuchos, 2 s de recarga, tiro a tiro, útil a corta distancia.</summary>
        public static Weapon Pistol()
        {
            return new Weapon("Pistola", 8, 40, 9, 0.03, 25.0, 45.0, 25.0) { Sidearm = true };
        }
    }

    /// <summary>
    /// Granada de mano: se lanza en arco, estalla tras la mecha y daña en un radio. Los muros altos la detienen
    /// y tapan la onda; tras una cobertura baja, agachado o tumbado, se recibe mucho menos daño.
    /// </summary>
    public sealed class Grenade
    {
        public const int PerLife = 2;
        public const double MinThrow = 5.0;
        public const double MaxThrow = 30.0;
        /// <summary>Metros por segundo en horizontal: de ahí sale cuánto tarda en caer.</summary>
        public const double FlightSpeed = 14.0;
        public const int FuseTicks = 4 * Simulation.TicksPerSecond;
        /// <summary>Tiempo mínimo entre dos lanzamientos del mismo soldado.</summary>
        public const int CooldownTicks = 2 * Simulation.TicksPerSecond;
        public const double LethalRadius = 2.0;
        public const double Radius = 7.0;
        public const double MaxDamage = 110.0;
        public const double SuppressRadius = 12.0;

        public int Owner;
        public int Side;
        public double FromX;
        public double FromY;
        /// <summary>Donde cae y estalla.</summary>
        public double X;
        public double Y;
        public int ThrowTick;
        public int LandTick;

        public int ExplodeTick { get { return ThrowTick + FuseTicks; } }

        /// <summary>Daño a esa distancia, sin protección: pleno hasta el radio letal y cae hasta cero en el borde.</summary>
        public static double DamageAt(double distance)
        {
            if (distance >= Radius) return 0.0;
            if (distance <= LethalRadius) return MaxDamage;
            return MaxDamage * (Radius - distance) / (Radius - LethalRadius);
        }

        public void Sync(StateCodec c)
        {
            Owner = c.Whole(Owner);
            Side = c.Whole(Side);
            FromX = c.Real(FromX);
            FromY = c.Real(FromY);
            X = c.Real(X);
            Y = c.Real(Y);
            ThrowTick = c.Whole(ThrowTick);
            LandTick = c.Whole(LandTick);
        }
    }

    /// <summary>Qué lleva cada clase en cada bando. Un escenario puede cambiarlo sin tocar la lógica.</summary>
    public sealed class Arsenal
    {
        public static readonly string[] Classes = new string[] { "rifle", "support", "assault", "medic", "engineer", "sniper", "officer" };
        public const int Assault = 2;
        public const int Medic = 3;
        /// <summary>F03-034: Ingeniero. Levanta sacos terreros en los anclajes del escenario.</summary>
        public const int Engineer = 4;
        public const int Sniper = 5;
        public const int Officer = 6;
        private readonly Weapon[] weapons = new Weapon[2 * Classes.Length];
        /// <summary>F03-032: arma de reserva por bando y clase; null si no lleva.</summary>
        private readonly Weapon[] sidearms = new Weapon[2 * Classes.Length];
        /// <summary>Clases que llevan pistola: Apoyo y Sanitario.</summary>
        public static readonly int[] SidearmKinds = { 1, Medic };

        public Arsenal()
        {
            for (int side = 0; side < 2; side++)
            {
                Set(side, 0, new Weapon("Fusil", 5, 60, 30, 0.012, 40.0, 90.0, 150.0));
                Weapon support = new Weapon("Fusil ametrallador", 20, 80, 8, 0.04, 40.0, 90.0, 150.0);
                if (side == 0) support.PlayerIntervalTicks = 4;
                Set(side, 1, support);
                Set(side, 2, new Weapon("Subfusil", 30, 60, 3, 0.055, 22.0, 38.0, 40.0));
                // El sanitario lleva un mosquetón: fusil corto, algo menos preciso y de menos alcance.
                Set(side, Medic, new Weapon("Mosquetón", 5, 60, 30, 0.016, 40.0, 90.0, 110.0));
                // El Ingeniero también lleva arma corta de cerrojo: la pala y los sacos le ocupan.
                Set(side, Engineer, new Weapon("Carabina", 5, 60, 30, 0.016, 40.0, 90.0, 110.0));
                // Un impacto con visor deja al blanco fuera de combate casi siempre: el tiro cuesta, el resultado se nota.
                Set(side, Sniper, new Weapon("Fusil con visor", 5, 76, 35, 0.006, 70.0, 100.0, 150.0));
                Set(side, Officer, new Weapon("Carabina de mando", 5, 60, 30, 0.016, 40.0, 90.0, 110.0));
                foreach (int kind in SidearmKinds) SetSidearm(side, kind, Weapon.Pistol());
            }
        }

        public void SetSidearm(int side, int kind, Weapon weapon)
        {
            if (weapon != null) weapon.Sidearm = true;
            sidearms[side * Classes.Length + kind] = weapon;
        }

        public Weapon GetSidearm(int side, int kind)
        {
            return sidearms[side * Classes.Length + kind];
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
