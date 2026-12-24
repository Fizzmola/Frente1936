using System;

namespace Frente.Core
{
    /// <summary>
    /// Camión de transporte (F03-022). Estado autoritativo del núcleo: pose, velocidad, giro y asientos.
    /// La física es de juego: un modelo de bicicleta con aceleración, frenada y rozamiento, sin terceros.
    /// El rumbo se mide como los soldados: (cos, sin) apunta hacia delante.
    /// </summary>
    public sealed class Vehicle
    {
        /// <summary>Caja del camión: 6 m de largo y 2,2 m de ancho.</summary>
        public const double Length = 6.0;
        public const double Width = 2.2;
        /// <summary>Conductor y siete en la caja: una escuadra entera.</summary>
        public const int SeatCount = 8;
        /// <summary>Unos 40 km/h por pistas de tierra; marcha atrás, despacio.</summary>
        public const double MaxSpeed = 11.0;
        public const double MaxReverse = 3.0;
        public const double Acceleration = 3.0;
        public const double Braking = 7.0;
        /// <summary>Lo que pierde sin acelerar, en m/s por segundo.</summary>
        public const double Drag = 1.5;
        public const double Wheelbase = 3.6;
        public const double MaxSteer = 0.6;
        /// <summary>Radianes por segundo que gira el volante.</summary>
        public const double SteerRate = 1.6;
        /// <summary>Hasta esta distancia de la caja se puede subir.</summary>
        public const double EnterReach = 2.5;
        /// <summary>Tres círculos a lo largo del eje cubren la caja para chocar.</summary>
        private const double HitRadius = 1.15;
        private static readonly double[] HitAlong = { -1.9, 0.0, 1.9 };
        /// <summary>Asientos en coordenadas del camión (adelante, izquierda). El 0 es el del conductor.</summary>
        public static readonly double[] SeatAlong = { 1.9, 0.3, 0.3, -0.7, -0.7, -1.7, -1.7, -2.6 };
        public static readonly double[] SeatAcross = { 0.45, 0.6, -0.6, 0.6, -0.6, 0.6, -0.6, 0.0 };

        public readonly int Id;
        /// <summary>Bando dueño: solo los suyos pueden subir.</summary>
        public readonly int Side;
        public readonly double HomeX;
        public readonly double HomeY;
        public readonly double HomeHeading;
        public double X;
        public double Y;
        public double Heading;
        public double Speed;
        public double Steer;
        /// <summary>
        /// Parado y sin conductor: el mundo lo trata como un estorbo para los que van a pie (F03-026). Se deduce del
        /// resto del estado al empezar cada tic, así que no se guarda.
        /// </summary>
        public bool Parked;
        /// <summary>Autoametralladora en vez de camión: tres plazas, chapa y torreta (ver Simulation.Armor).</summary>
        public bool Armored;
        public const double FullHealth = 100.0;
        public double Health = FullHealth;
        /// <summary>Paso en que quedó destruida; -1 si funciona.</summary>
        public int WreckTick = -1;
        public int Belt = Simulation.ArmorBelt;
        public int ReloadUntil;
        public int CrewDriver = -1;
        public int CrewGunner = -1;
        /// <summary>Ruta de los bots. Se guarda para que una partida cargada siga igual.</summary>
        public int[] Route;
        public int RouteIndex;
        public int RouteTick;
        public double RouteX;
        public double RouteY;
        public int StuckTicks;
        public int BackUntil;
        public bool Wrecked { get { return WreckTick >= 0; } }
        public int Places { get { return Armored ? 3 : SeatCount; } }

        /// <summary>Otra igual sale de la base.</summary>
        public void Restore()
        {
            X = HomeX;
            Y = HomeY;
            Heading = HomeHeading;
            Speed = Steer = 0.0;
            Health = FullHealth;
            WreckTick = -1;
            Belt = Simulation.ArmorBelt;
            ReloadUntil = 0;
            Route = null;
        }

        public void SyncArmor(StateCodec c)
        {
            Health = c.Real(Health);
            WreckTick = c.Whole(WreckTick);
            Belt = c.Whole(Belt);
            ReloadUntil = c.Whole(ReloadUntil);
            CrewDriver = c.Whole(CrewDriver);
            CrewGunner = c.Whole(CrewGunner);
            int n = c.Whole(Route == null ? -1 : Route.Length);
            if (!c.Writing()) Route = n < 0 ? null : new int[n];
            for (int i = 0; i < n; i++) Route[i] = c.Whole(Route[i]);
            RouteIndex = c.Whole(RouteIndex);
            RouteTick = c.Whole(RouteTick);
            RouteX = c.Real(RouteX);
            RouteY = c.Real(RouteY);
            StuckTicks = c.Whole(StuckTicks);
            BackUntil = c.Whole(BackUntil);
        }

        /// <summary>Soldado de cada asiento, o -1.</summary>
        public readonly int[] Seats = new int[SeatCount];

        public Vehicle(int id, int side, double x, double y, double heading)
        {
            Id = id;
            Side = side;
            HomeX = X = x;
            HomeY = Y = y;
            Heading = HomeHeading = heading;
            for (int i = 0; i < SeatCount; i++) Seats[i] = -1;
        }

        public double ForwardX { get { return Math.Cos(Heading); } }
        public double ForwardY { get { return Math.Sin(Heading); } }

        public int Driver { get { return Seats[0]; } }

        public int FreeSeats()
        {
            int n = 0;
            for (int i = 0; i < Places; i++)
            {
                if (Seats[i] < 0) n++;
            }
            return n;
        }

        /// <summary>Dónde va sentado quien ocupa ese asiento.</summary>
        public void SeatPosition(int seat, out double x, out double y)
        {
            double fx = ForwardX;
            double fy = ForwardY;
            // Izquierda: el giro de 90 grados hacia +rumbo.
            x = X + fx * SeatAlong[seat] - fy * SeatAcross[seat];
            y = Y + fy * SeatAlong[seat] + fx * SeatAcross[seat];
        }

        /// <summary>Distancia de un punto a la caja del camión (0 dentro).</summary>
        public double DistanceTo(double x, double y)
        {
            double dx = x - X;
            double dy = y - Y;
            double along = dx * ForwardX + dy * ForwardY;
            double across = -dx * ForwardY + dy * ForwardX;
            double ox = Math.Max(0.0, Math.Abs(along) - Length / 2.0);
            double oy = Math.Max(0.0, Math.Abs(across) - Width / 2.0);
            return Math.Sqrt(ox * ox + oy * oy);
        }

        /// <summary>Si la caja en esa pose toca un muro, el borde del mapa o un cuerpo a menos de 'radius'.</summary>
        public static bool Blocked(World world, double x, double y, double heading)
        {
            double fx = Math.Cos(heading);
            double fy = Math.Sin(heading);
            foreach (double a in HitAlong)
            {
                double cx = x + fx * a;
                double cy = y + fy * a;
                if (world.Touches(cx, cy, HitRadius)) return true;
            }
            return false;
        }

        /// <summary>Si un círculo de ese radio toca la caja en su pose actual.</summary>
        public bool Overlaps(double x, double y, double radius)
        {
            return DistanceTo(x, y) < radius;
        }

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            Heading = c.Real(Heading);
            Speed = c.Real(Speed);
            Steer = c.Real(Steer);
            c.Wholes(Seats);
        }
    }
}
