using System;

namespace Frente.Core
{
    /// <summary>
    /// Vehículo de transporte (F03-022): camión, coche, moto o bicicleta según su Model. Estado autoritativo del núcleo: pose, velocidad, giro y asientos.
    /// La física es de juego: un modelo de bicicleta con aceleración, frenada y rozamiento, sin terceros.
    /// El rumbo se mide como los soldados: (cos, sin) apunta hacia delante.
    /// </summary>
    public sealed partial class Vehicle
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
        /// <summary>Asientos en coordenadas del camión (adelante, izquierda). El 0 es el del conductor.</summary>
        public static readonly double[] SeatAlong = { 1.9, 0.3, 0.3, -0.7, -0.7, -1.7, -1.7, -2.6 };
        public static readonly double[] SeatAcross = { 0.45, 0.6, -0.6, 0.6, -0.6, 0.6, -0.6, 0.0 };

        public readonly int Id;
        /// <summary>Bando dueño: solo los suyos pueden subir.</summary>
        public int Side;
        /// <summary>Sector del que depende un cañón de posición, o -1: su bando es el de la bandera.</summary>
        public readonly int Flag;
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
        /// <summary>Soldado de cada asiento, o -1.</summary>
        public readonly int[] Seats;
        public readonly VehicleModel Model;

        // ---- viaje de la IA (Simulation.Rides) ----
        public int Trip;
        public int TripTick;
        public int TripStuck;
        public int TripRetries;
        public int TripReverseUntil;
        /// <summary>Último tic con alguien dentro: abandonado lejos, al rato vuelve a su sitio.</summary>
        public int UsedTick;
        /// <summary>Quién viajará en cada asiento, o -1.</summary>
        public readonly int[] Booked;

        public Vehicle(int id, int side, double x, double y, double heading, VehicleModel model = null, int flag = -1)
        {
            Flag = flag;
            Model = model ?? VehicleModel.Truck;
            Seats = new int[Model.Seats];
            Booked = new int[Model.Seats];
            Id = id;
            Side = side;
            HomeX = X = x;
            HomeY = Y = y;
            HomeHeading = Heading = heading;
            for (int i = 0; i < Seats.Length; i++) Seats[i] = Booked[i] = -1;
            Restore();
        }

        public double ForwardX { get { return Math.Cos(Heading); } }
        public double ForwardY { get { return Math.Sin(Heading); } }

        public int Driver { get { return Seats[0]; } }

        public int FreeSeats()
        {
            // Destruido no tiene plazas: ni se sube nadie ni la IA cuenta con él.
            if (Wrecked) return 0;
            int n = 0;
            foreach (int s in Seats)
            {
                if (s < 0) n++;
            }
            return n;
        }

        /// <summary>Dónde va sentado quien ocupa ese asiento.</summary>
        public void SeatPosition(int seat, out double x, out double y)
        {
            // Los del cañón de posición giran con él.
            double fx = Model.Fixed ? Math.Cos(Turret) : ForwardX;
            double fy = Model.Fixed ? Math.Sin(Turret) : ForwardY;
            // Izquierda: el giro de 90 grados hacia +rumbo.
            x = X + fx * Model.SeatAlong[seat] - fy * Model.SeatAcross[seat];
            y = Y + fy * Model.SeatAlong[seat] + fx * Model.SeatAcross[seat];
        }

        /// <summary>Distancia de un punto a la caja del camión (0 dentro).</summary>
        public double DistanceTo(double x, double y)
        {
            return DistanceTo(X, Y, Heading, x, y);
        }

        /// <summary>Lo mismo si la caja estuviera en esa pose.</summary>
        public double DistanceTo(double atX, double atY, double heading, double x, double y)
        {
            double fx = Math.Cos(heading), fy = Math.Sin(heading);
            double dx = x - atX;
            double dy = y - atY;
            double along = dx * fx + dy * fy;
            double across = -dx * fy + dy * fx;
            double ox = Math.Max(0.0, Math.Abs(along) - Model.Length / 2.0);
            double oy = Math.Max(0.0, Math.Abs(across) - Model.Width / 2.0);
            return Math.Sqrt(ox * ox + oy * oy);
        }

        /// <summary>Si la caja en esa pose toca un muro, el borde del mapa o un cuerpo a menos de 'radius'.</summary>
        public static bool Blocked(World world, double x, double y, double heading)
        {
            return Blocked(world, x, y, heading, VehicleModel.Truck);
        }

        public static bool Blocked(World world, double x, double y, double heading, VehicleModel model)
        {
            double fx = Math.Cos(heading);
            double fy = Math.Sin(heading);
            foreach (double a in model.HitAlong)
            {
                double cx = x + fx * a;
                double cy = y + fy * a;
                if (world.Touches(cx, cy, model.HitRadius)) return true;
            }
            return false;
        }

        /// <summary>Si un círculo de ese radio toca la caja en su pose actual.</summary>
        public bool Overlaps(double x, double y, double radius)
        {
            double dx = x - X, dy = y - Y, far = Model.Length + radius;
            return !Flying && dx * dx + dy * dy < far * far && DistanceTo(x, y) < radius;
        }

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            Heading = c.Real(Heading);
            Speed = c.Real(Speed);
            Steer = c.Real(Steer);
            c.Wholes(Seats);
            if (c.FormatVersion < 22) return;
            Trip = c.Whole(Trip);
            TripTick = c.Whole(TripTick);
            TripStuck = c.Whole(TripStuck);
            TripRetries = c.Whole(TripRetries);
            TripReverseUntil = c.Whole(TripReverseUntil);
            UsedTick = c.Whole(UsedTick);
            c.Wholes(Booked);
            if (c.FormatVersion >= 25) SyncArmour(c);
            else if (!c.Writing()) Restore();
        }
    }
}
