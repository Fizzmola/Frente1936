using System.Collections.Generic;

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
        /// <summary>
        /// Malla de la galería con que se dibuja (p. ej. "subfusil_tambor"). Vacío: la presentación elige el modelo
        /// por bando y clase, como antes. La simulación no lo usa.
        /// </summary>
        public string Model = "";
        /// <summary>Modo de disparo: -1 por la regla antigua (cadencia), 0 tiro a tiro, 1 automático.</summary>
        public int Mode = -1;
        /// <summary>Cadencia del jugador en automático, en disparos por minuto. 0: la del arma en ticks.</summary>
        public double Rpm;
        /// <summary>Mortero: tiro curvo a un punto del mapa.</summary>
        public bool Mortar;
        /// <summary>Lanzallamas: cada disparo es un chorro corto y los cartuchos son combustible.</summary>
        public bool Flame;
        /// <summary>Ametralladora con trípode: solo dispara montada y dentro de su arco.</summary>
        public bool Emplaced;
        /// <summary>Lanza un cohete que estalla: contra vehículos y muros.</summary>
        public bool Rocket;
        /// <summary>Fusil pesado que atraviesa un blindaje ligero.</summary>
        public bool AntiTank;
        /// <summary>Cargadores de reserva propios; -1: los de la clase.</summary>
        public int Spares = -1;

        /// <summary>Hay que pararse y montarla para disparar.</summary>
        public bool NeedsDeploy { get { return Mortar || Emplaced; } }
        /// <summary>De la clase Armas pesadas: ningún otro bot sabe manejarla.</summary>
        public bool Special { get { return Mortar || Emplaced || Flame; } }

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

        /// <summary>Si es la misma arma por su nombre, conserva su malla, cómo se usa y cuántos cargadores lleva.</summary>
        public void KeepNature(Weapon before)
        {
            if (before == null || before.Name != Name) return;
            Model = before.Model;
            Mortar = before.Mortar;
            Flame = before.Flame;
            Emplaced = before.Emplaced;
            Rocket = before.Rocket;
            AntiTank = before.AntiTank;
            Pellets = before.Pellets;
            PelletSpread = before.PelletSpread;
            Spares = before.Spares;
        }

        /// <summary>De tiro rápido: cada disparo desestabiliza menos que el de un cerrojo.</summary>
        public bool Automatic()
        {
            if (Mode >= 0) return Mode == 1 && !Sidearm;
            return IntervalTicks < 15 && !Sidearm;
        }

        /// <summary>Automática: con el gatillo pisado dispara a esa cadencia (disparos por minuto).</summary>
        public Weapon Auto(double rpm)
        {
            Mode = 1;
            Rpm = rpm;
            return this;
        }

        /// <summary>Cadencia del jugador en ticks, distinta de la de la IA (que conserva su ritmo y su azar).</summary>
        public Weapon ForPlayer(int ticks)
        {
            PlayerIntervalTicks = ticks;
            return this;
        }

        /// <summary>Tiro a tiro: un disparo por pulsación, aunque el arma recargue rápido.</summary>
        public Weapon Semi()
        {
            Mode = 0;
            return this;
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

        public Weapon Shown(string model)
        {
            Model = model ?? "";
            return this;
        }

        public Weapon Falloff(double from, double to, double keep)
        {
            FalloffFrom = from;
            FalloffTo = to;
            FalloffKeep = keep;
            return this;
        }

        /// <summary>
        /// Lanzacohetes de hombro del Ingeniero: un tiro y a recargar. Licencia de juego: en 1936-1939 no existía nada así.
        /// </summary>
        public static Weapon Launcher()
        {
            return new Weapon("Lanzacohetes", 1, 76, 20, 0.012, 380.0, 380.0, 120.0) { Sidearm = true, Rocket = true, Spares = 4 }
                .Handling(4.0, 0.6, 0.5, 0.1, 0.07).Shown("lanzacohetes").Semi();
        }

        /// <summary>Pistola provisional (F03-032): 8 cartuchos, 2 s de recarga, tiro a tiro, útil a corta distancia.</summary>
        public static Weapon Pistol()
        {
            // Patea menos que un fusil, se recupera rápido y pierde fuerza pasados los 15 m.
            return new Weapon("Pistola", 8, 40, 9, 0.03, 25.0, 45.0, 25.0) { Sidearm = true }
                .Handling(1.6, 0.5, 0.7, 0.6, 0.1).Falloff(15.0, 35.0, 0.55).Semi().ForPlayer(5);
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
        /// <summary>Proyectil de mortero: cae de muy alto, estalla al tocar el suelo y alcanza más lejos.</summary>
        public bool Shell;
        /// <summary>BlastKind de lo que no es granada ni mortero; 0 si lo es. Lo demás solo sirve durante el estallido.</summary>
        public int Kind;
        public double High, FlyX, FlyY;
        public Vehicle Struck;
        public int Class { get { return Kind != 0 ? Kind : Shell ? BlastKind.Mortar : BlastKind.Hand; } }

        public int ExplodeTick { get { return Shell ? LandTick : ThrowTick + FuseTicks; } }

        /// <summary>Daño a esa distancia, sin protección: pleno hasta el radio letal y cae hasta cero en el borde.</summary>
        public static double DamageAt(double distance)
        {
            return Falling(distance, LethalRadius, Radius, MaxDamage);
        }

        // Proyectil de mortero: el doble de radio que una granada de mano.
        public const double ShellLethalRadius = 3.5;
        public const double ShellRadius = 12.0;
        public const double ShellMaxDamage = 170.0;
        public const double ShellSuppressRadius = 24.0;

        public double FullRadius { get { return BlastKind.Full(Class); } }
        public double BlastRadius { get { return BlastKind.Edge(Class); } }
        public double ScareRadius { get { return BlastKind.Scare(Class); } }

        /// <summary>Daño de esta granada o proyectil a esa distancia, sin protección.</summary>
        public double Damage(double distance)
        {
            return Falling(distance, FullRadius, BlastRadius, BlastKind.Most(Class));
        }

        private static double Falling(double distance, double full, double edge, double most)
        {
            if (distance >= edge) return 0.0;
            if (distance <= full) return most;
            return most * (edge - distance) / (edge - full);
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
            if (c.FormatVersion >= 20) Shell = c.Flag(Shell);
        }
    }

    /// <summary>Qué lleva cada clase en cada bando. Un escenario puede cambiarlo sin tocar la lógica.</summary>
    public sealed class Arsenal
    {
        public static readonly string[] Classes = new string[] { "rifle", "support", "assault", "medic", "engineer", "sniper", "officer", "heavy" };
        public const int Assault = 2;
        public const int Medic = 3;
        /// <summary>F03-034: Ingeniero. Levanta sacos terreros en los anclajes del escenario.</summary>
        public const int Engineer = 4;
        public const int Sniper = 5;
        public const int Officer = 6;
        /// <summary>Especialista en armas pesadas: ametralladora con trípode, mortero o lanzallamas. Uno por bando.</summary>
        public const int Heavy = 7;
        private readonly Weapon[] weapons = new Weapon[2 * Classes.Length];
        /// <summary>F03-032: arma de reserva por bando y clase; null si no lleva.</summary>
        private readonly Weapon[] sidearms = new Weapon[2 * Classes.Length];
        /// <summary>F03-040: otras armas largas que pueden elegirse al desplegar, en orden; vacía si la clase no tiene.</summary>
        private readonly List<Weapon>[] alternatives = new List<Weapon>[2 * Classes.Length];
        /// <summary>Clases que llevan pistola: Apoyo, Sanitario, Francotirador, Oficial y Armas pesadas.</summary>
        public static readonly int[] SidearmKinds = { 1, Medic, Sniper, Officer, Heavy };

        public Arsenal()
        {
            for (int i = 0; i < alternatives.Length; i++) alternatives[i] = new List<Weapon>();
            for (int side = 0; side < 2; side++)
            {
                // Cerrojo: patada seca que vuelve casi entera; cada tiro exige volver a encarar.
                Set(side, 0, new Weapon("Fusil", 5, 60, 30, 0.012, 40.0, 90.0, 150.0).Handling(3.0, 0.4, 0.6, 0.4, 0.08).Semi().ForPlayer(20));
                // Fusil ametrallador: poca subida por disparo pero acumulada; mejor a ráfagas cortas.
                Weapon support = new Weapon("Fusil ametrallador", 20, 80, 8, 0.04, 40.0, 90.0, 150.0)
                    .Handling(0.9, 0.45, 0.35, 0.87, 0.07).Falloff(80.0, 150.0, 0.85).Auto(500);
                Set(side, 1, support);
                // Subfusil: domina el cuerpo a cuerpo y pierde fuerza a media distancia.
                Set(side, 2, new Weapon("Subfusil", 30, 60, 3, 0.055, 22.0, 38.0, 40.0)
                    .Handling(0.6, 0.35, 0.5, 0.86, 0.11).Falloff(25.0, 60.0, 0.7).Auto(550));
                // El sanitario lleva un mosquetón: fusil corto, algo menos preciso y de menos alcance.
                Set(side, Medic, new Weapon("Mosquetón", 5, 60, 30, 0.016, 40.0, 90.0, 110.0).Handling(3.4, 0.6, 0.6, 0.4, 0.08).Semi().ForPlayer(18));
                // El Ingeniero también lleva arma corta de cerrojo: la pala y los sacos le ocupan.
                Set(side, Engineer, new Weapon("Carabina", 5, 60, 30, 0.016, 40.0, 90.0, 110.0).Handling(3.4, 0.6, 0.6, 0.4, 0.08).Shown("carabina_cerrojo_bayoneta").Semi().ForPlayer(18));
                // Un impacto con visor deja al blanco fuera de combate casi siempre: el tiro cuesta, el resultado se nota.
                Set(side, Sniper, new Weapon("Fusil con visor", 5, 76, 35, 0.006, 70.0, 100.0, 150.0).Handling(3.0, 0.3, 0.5, 0.3, 0.06).Semi().ForPlayer(25));
                Set(side, Officer, new Weapon("Carabina de mando", 5, 60, 30, 0.016, 40.0, 90.0, 110.0).Handling(3.4, 0.6, 0.6, 0.4, 0.08).Shown("fusil_cerrojo_corto").Semi().ForPlayer(18));
                foreach (int kind in SidearmKinds) SetSidearm(side, kind, Weapon.Pistol());
                SetSidearm(side, Engineer, Weapon.Launcher());
                // F03-040: dos maneras distintas de jugar. Valores de juego; aproximaciones, no armas documentadas en 1936.
                // Carabina de palanca: menos daño por impacto que el cerrojo, pero el doble de cadencia y siete balas.
                SetAlternative(side, 0, new Weapon("Carabina de palanca", 7, 70, 15, 0.016, 35.0, 62.0, 110.0)
                    .Handling(2.4, 0.5, 0.6, 0.55, 0.09).Falloff(60.0, 120.0, 0.8).Semi().ForPlayer(11));
                // Escopeta de corredera: ocho perdigones, letal en un patio o un interior e inútil a media distancia.
                SetAlternative(side, Assault, new Weapon("Escopeta de corredera", 5, 90, 18, 0.02, 9.0, 16.0, 25.0) { Pellets = 8, PelletSpread = 0.065 }
                    .Handling(4.5, 0.7, 0.55, 0.3, 0.07).Falloff(8.0, 30.0, 0.3).Semi().ForPlayer(15));
                Options(side);
            }
        }

        /// <summary>
        /// Armas del catálogo de Blender que se pueden elegir al desplegar. Valores de juego para que cada una
        /// se juegue distinto; nombres genéricos, sin modelos históricos concretos.
        /// </summary>
        private void Options(int side)
        {
            // Las dos de F03-040 ya existían; se les pone su malla.
            GetAlternative(side, 0).Shown("escopeta_palanca");
            GetAlternative(side, Assault).Shown("escopeta_corredera");

            // Fusilero: el cerrojo, en tres maneras de jugarlo, y un semiautomático.
            AddAlternative(side, 0, new Weapon("Fusil de cerrojo largo", 5, 66, 34, 0.009, 45.0, 95.0, 160.0)
                .Handling(3.3, 0.35, 0.55, 0.35, 0.07).Shown("fusil_cerrojo_antiguo").Semi().ForPlayer(22));
            AddAlternative(side, 0, new Weapon("Fusil de peine", 10, 84, 30, 0.013, 38.0, 85.0, 140.0)
                .Handling(3.0, 0.45, 0.6, 0.4, 0.08).Shown("fusil_cerrojo_peine").Semi().ForPlayer(19));
            AddAlternative(side, 0, new Weapon("Fusil semiautomático", 8, 70, 14, 0.018, 32.0, 60.0, 120.0)
                .Handling(2.6, 0.6, 0.5, 0.6, 0.08).Falloff(70.0, 130.0, 0.8).Shown("fusil_semiauto_ancho").Semi().ForPlayer(5));

            // Apoyo: cinta (mucha munición, poca precisión) o un arma lenta y certera.
            AddAlternative(side, 1, new Weapon("Ametralladora de cinta", 50, 140, 7, 0.05, 35.0, 80.0, 150.0)
                .Handling(1.0, 0.55, 0.3, 0.88, 0.06).Falloff(80.0, 150.0, 0.8).Shown("ametralladora_cinta_ligera").Auto(600));
            AddAlternative(side, 1, new Weapon("Fusil ametrallador lateral", 25, 90, 10, 0.032, 42.0, 90.0, 150.0)
                .Handling(1.1, 0.4, 0.4, 0.85, 0.08).Falloff(90.0, 160.0, 0.85).Shown("arma_apoyo_lateral").Auto(450));

            // Asalto: tambor, tubular de cadencia alta y recortada de dos cañones.
            AddAlternative(side, Assault, new Weapon("Subfusil de tambor", 50, 100, 3, 0.06, 22.0, 36.0, 40.0)
                .Handling(0.6, 0.4, 0.45, 0.85, 0.1).Falloff(25.0, 55.0, 0.65).Shown("subfusil_tambor").Auto(700));
            AddAlternative(side, Assault, new Weapon("Subfusil tubular", 20, 50, 2, 0.06, 20.0, 34.0, 35.0)
                .Handling(0.5, 0.45, 0.5, 0.86, 0.12).Falloff(20.0, 50.0, 0.65).Shown("subfusil_tubular").Auto(650));
            AddAlternative(side, Assault, new Weapon("Escopeta recortada", 2, 70, 8, 0.03, 10.0, 18.0, 18.0) { Pellets = 9, PelletSpread = 0.09, Spares = 12 }
                .Handling(5.5, 0.9, 0.5, 0.3, 0.08).Falloff(6.0, 22.0, 0.25).Shown("escopeta_recortada").Semi().ForPlayer(4));

            // Sanitario: carabinas ligeras.
            AddAlternative(side, Medic, new Weapon("Carabina plegable", 5, 56, 28, 0.02, 38.0, 80.0, 90.0)
                .Handling(3.0, 0.6, 0.65, 0.45, 0.1).Shown("carabina_plegable").Semi().ForPlayer(18));
            AddAlternative(side, Medic, new Weapon("Carabina de pistolete", 10, 70, 15, 0.024, 28.0, 50.0, 80.0)
                .Handling(1.8, 0.5, 0.6, 0.65, 0.1).Falloff(50.0, 100.0, 0.75).Shown("carabina_pistolete").Semi().ForPlayer(5));

            // Ingeniero: dos cañones para los interiores o carabina corta.
            AddAlternative(side, Engineer, new Weapon("Escopeta de dos cañones", 2, 75, 10, 0.022, 10.0, 17.0, 25.0) { Pellets = 9, PelletSpread = 0.06, Spares = 12 }
                .Handling(5.0, 0.8, 0.5, 0.3, 0.07).Falloff(8.0, 30.0, 0.3).Shown("escopeta_dos_canones").Semi().ForPlayer(4));
            AddAlternative(side, Engineer, new Weapon("Carabina de caballería", 5, 54, 28, 0.02, 38.0, 82.0, 100.0)
                .Handling(3.2, 0.6, 0.65, 0.42, 0.09).Shown("carabina_caballeria").Semi().ForPlayer(17));

            // Armas pesadas, una plaza por bando: ametralladora con trípode y mortero, que solo disparan montados, y
            // lanzallamas. Con las dos primeras a cuestas se anda despacio.
            Set(side, Heavy, new Weapon("Ametralladora con trípode", 100, 140, 3, 0.012, 45.0, 90.0, 150.0) { Emplaced = true, Spares = 3 }
                .Handling(0.22, 0.14, 0.6, 0.97, 0.2).Falloff(100.0, 150.0, 0.85).Shown("ametralladora_pesada").Auto(550));
            AddAlternative(side, Heavy, new Weapon("Mortero", 1, 60, 10, 0.0, Grenade.ShellMaxDamage, Grenade.ShellMaxDamage, Simulation.MortarMaxRange) { Mortar = true, Spares = 14 }
                .Handling(0.0, 0.0, 0.0, 1.0, 0.2).Shown("mortero_ligero").Semi());
            // Lanzallamas: diez segundos de chorro por depósito, letal de cerca e inútil más allá de 18 m.
            AddAlternative(side, Heavy, new Weapon("Lanzallamas", 100, 100, 2, 0.05, 7.0, 11.0, Simulation.FlameReach) { Flame = true, Spares = 2 }
                .Handling(0.05, 0.08, 0.5, 1.0, 0.1).Falloff(8.0, 18.0, 0.5).Shown("lanzallamas").Auto(600));

            // Francotirador: otro con visor, algo más rápido y menos preciso, o el pesado de un solo tiro.
            AddAlternative(side, Sniper, new Weapon("Fusil de tirador", 5, 66, 30, 0.008, 55.0, 95.0, 150.0)
                .Handling(3.0, 0.35, 0.55, 0.35, 0.07).Shown("fusil_cerrojo_tirador").Semi().ForPlayer(21));
            AddAlternative(side, Sniper, new Weapon("Fusil antitanque", 1, 70, 40, 0.005, 95.0, 120.0, 180.0) { Spares = 15, AntiTank = true }
                .Handling(6.0, 0.6, 0.4, 0.2, 0.05).Shown("fusil_antitanque").Semi());

            // Oficial: palanca o subfusil plegable.
            AddAlternative(side, Officer, new Weapon("Carabina de palanca corta", 7, 66, 15, 0.018, 33.0, 60.0, 100.0)
                .Handling(2.3, 0.5, 0.6, 0.55, 0.09).Falloff(60.0, 110.0, 0.8).Shown("carabina_tigre").Semi().ForPlayer(11));
            AddAlternative(side, Officer, new Weapon("Subfusil plegable", 25, 56, 3, 0.058, 21.0, 36.0, 38.0)
                .Handling(0.6, 0.4, 0.5, 0.86, 0.11).Falloff(22.0, 55.0, 0.65).Shown("subfusil_plegable").Auto(500));
        }

        /// <summary>Pone o cambia la primera alternativa (F03-040); null las quita todas.</summary>
        public void SetAlternative(int side, int kind, Weapon weapon)
        {
            List<Weapon> l = alternatives[side * Classes.Length + kind];
            if (weapon == null) l.Clear();
            else if (l.Count == 0) l.Add(weapon);
            else l[0] = weapon;
        }

        public void AddAlternative(int side, int kind, Weapon weapon)
        {
            if (weapon != null) alternatives[side * Classes.Length + kind].Add(weapon);
        }

        /// <summary>Primera alternativa, o null si la clase no tiene.</summary>
        public Weapon GetAlternative(int side, int kind)
        {
            List<Weapon> l = alternatives[side * Classes.Length + kind];
            return l.Count > 0 ? l[0] : null;
        }

        /// <summary>Cuántas armas largas puede elegir esa clase: la suya más las alternativas.</summary>
        public int LongCount(int side, int kind)
        {
            return 1 + alternatives[side * Classes.Length + kind].Count;
        }

        /// <summary>Arma larga de esa variante: 0 la de la clase, 1 en adelante las alternativas, en orden.</summary>
        public Weapon Long(int side, int kind, int variant)
        {
            List<Weapon> l = alternatives[side * Classes.Length + kind];
            if (variant >= 1 && variant <= l.Count) return l[variant - 1];
            return Get(side, kind);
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
