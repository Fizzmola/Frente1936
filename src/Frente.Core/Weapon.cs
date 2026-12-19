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

        // ---- F03-036: manejo propio de cada arma. Valores de juego, no balística real. ----
        /// <summary>Grados que sube la vista del jugador en cada disparo (solo presentación).</summary>
        public double KickUp = 2.2;
        /// <summary>Grados de desvío lateral de la vista del jugador por disparo; el jugador debe corregirlo.</summary>
        public double KickSide = 0.5;
        /// <summary>Parte de la subida que el arma devuelve sola al dejar de disparar, de 0 a 1 (presentación).</summary>
        public double KickRecover;
        /// <summary>Estabilidad que se conserva tras cada disparo, de 0 a 1. Negativo: regla anterior.</summary>
        public double SteadyKeep = -1.0;
        /// <summary>Estabilidad que se recupera por tick al apuntar.</summary>
        public double SteadyGain = 0.08;
        /// <summary>Daño pleno hasta esta distancia; después baja en línea recta.</summary>
        public double FalloffFrom = double.MaxValue;
        /// <summary>Distancia desde la que el daño ya es el mínimo.</summary>
        public double FalloffTo = double.MaxValue;
        /// <summary>Fracción del daño que queda a partir de FalloffTo.</summary>
        public double FalloffKeep = 1.0;
        /// <summary>F03-040: proyectiles por disparo (la escopeta lanza perdigones). El daño es por proyectil.</summary>
        public int Pellets = 1;
        /// <summary>Apertura de cada perdigón respecto al primero, en radianes.</summary>
        public double PelletSpread;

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

        /// <summary>Estabilidad que queda tras un disparo: la del perfil o, sin perfil, la regla anterior.</summary>
        public double KeepAfterShot()
        {
            if (SteadyKeep >= 0.0) return SteadyKeep;
            return Automatic() ? 0.9 : 0.4;
        }

        /// <summary>Multiplicador del daño a esa distancia: 1 de cerca y FalloffKeep de lejos.</summary>
        public double DamageScale(double distance)
        {
            if (distance <= FalloffFrom) return 1.0;
            if (distance >= FalloffTo || FalloffTo <= FalloffFrom) return FalloffKeep;
            return 1.0 - (1.0 - FalloffKeep) * (distance - FalloffFrom) / (FalloffTo - FalloffFrom);
        }

        /// <summary>Copia el perfil de manejo; los escenarios pueden sustituir las cifras básicas y conservarlo.</summary>
        public Weapon Handling(double kickUp, double kickSide, double recover, double keep, double gain)
        {
            KickUp = kickUp;
            KickSide = kickSide;
            KickRecover = recover;
            SteadyKeep = keep;
            SteadyGain = gain;
            return this;
        }

        public Weapon Falloff(double from, double to, double keep)
        {
            FalloffFrom = from;
            FalloffTo = to;
            FalloffKeep = keep;
            return this;
        }

        /// <summary>Pistola provisional (F03-032): 8 cartuchos, 2 s de recarga, tiro a tiro, útil a corta distancia.</summary>
        public static Weapon Pistol()
        {
            // Patea menos que un fusil, se recupera rápido y pierde fuerza pasados los 15 m.
            return new Weapon("Pistola", 8, 40, 9, 0.03, 25.0, 45.0, 25.0) { Sidearm = true }
                .Handling(1.6, 0.5, 0.7, 0.6, 0.1).Falloff(15.0, 35.0, 0.55);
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
        /// <summary>F03-040: segunda arma larga que puede elegirse al desplegar; null si la clase no tiene.</summary>
        private readonly Weapon[] alternatives = new Weapon[2 * Classes.Length];
        /// <summary>Clases que llevan pistola: Apoyo y Sanitario.</summary>
        public static readonly int[] SidearmKinds = { 1, Medic };

        public Arsenal()
        {
            for (int side = 0; side < 2; side++)
            {
                // Cerrojo: patada seca que vuelve casi entera; cada tiro exige volver a encarar.
                Set(side, 0, new Weapon("Fusil", 5, 60, 30, 0.012, 40.0, 90.0, 150.0).Handling(3.0, 0.4, 0.6, 0.4, 0.08));
                // Fusil ametrallador: poca subida por disparo pero acumulada; mejor a ráfagas cortas.
                Weapon support = new Weapon("Fusil ametrallador", 20, 80, 8, 0.04, 40.0, 90.0, 150.0)
                    .Handling(0.9, 0.45, 0.35, 0.87, 0.07).Falloff(80.0, 150.0, 0.85);
                if (side == 0) support.PlayerIntervalTicks = 4;
                Set(side, 1, support);
                // Subfusil: domina el cuerpo a cuerpo y pierde fuerza a media distancia.
                Set(side, 2, new Weapon("Subfusil", 30, 60, 3, 0.055, 22.0, 38.0, 40.0)
                    .Handling(0.6, 0.35, 0.5, 0.86, 0.11).Falloff(25.0, 60.0, 0.7));
                // El sanitario lleva un mosquetón: fusil corto, algo menos preciso y de menos alcance.
                Set(side, Medic, new Weapon("Mosquetón", 5, 60, 30, 0.016, 40.0, 90.0, 110.0).Handling(3.4, 0.6, 0.6, 0.4, 0.08));
                // El Ingeniero también lleva arma corta de cerrojo: la pala y los sacos le ocupan.
                Set(side, Engineer, new Weapon("Carabina", 5, 60, 30, 0.016, 40.0, 90.0, 110.0).Handling(3.4, 0.6, 0.6, 0.4, 0.08));
                // Un impacto con visor deja al blanco fuera de combate casi siempre: el tiro cuesta, el resultado se nota.
                Set(side, Sniper, new Weapon("Fusil con visor", 5, 76, 35, 0.006, 70.0, 100.0, 150.0).Handling(3.0, 0.3, 0.5, 0.3, 0.06));
                Set(side, Officer, new Weapon("Carabina de mando", 5, 60, 30, 0.016, 40.0, 90.0, 110.0).Handling(3.4, 0.6, 0.6, 0.4, 0.08));
                foreach (int kind in SidearmKinds) SetSidearm(side, kind, Weapon.Pistol());
                // F03-040: dos maneras distintas de jugar. Valores de juego; aproximaciones, no armas documentadas en 1936.
                // Carabina de palanca: menos daño por impacto que el cerrojo, pero el doble de cadencia y siete balas.
                SetAlternative(side, 0, new Weapon("Carabina de palanca", 7, 70, 15, 0.016, 35.0, 62.0, 110.0)
                    .Handling(2.4, 0.5, 0.6, 0.55, 0.09).Falloff(60.0, 120.0, 0.8));
                // Escopeta de corredera: ocho perdigones, letal en un patio o un interior e inútil a media distancia.
                SetAlternative(side, Assault, new Weapon("Escopeta de corredera", 5, 90, 18, 0.02, 9.0, 16.0, 25.0) { Pellets = 8, PelletSpread = 0.065 }
                    .Handling(4.5, 0.7, 0.55, 0.3, 0.07).Falloff(8.0, 30.0, 0.3));
            }
        }

        public void SetAlternative(int side, int kind, Weapon weapon)
        {
            alternatives[side * Classes.Length + kind] = weapon;
        }

        public Weapon GetAlternative(int side, int kind)
        {
            return alternatives[side * Classes.Length + kind];
        }

        /// <summary>Arma larga de esa variante: 0 la de la clase, 1 la alternativa si existe.</summary>
        public Weapon Long(int side, int kind, int variant)
        {
            Weapon alt = variant == 1 ? GetAlternative(side, kind) : null;
            return alt ?? Get(side, kind);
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
