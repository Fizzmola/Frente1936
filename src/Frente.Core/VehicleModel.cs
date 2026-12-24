using System;

namespace Frente.Core
{
    /// <summary>
    /// Clase de vehículo: medidas, plazas y manejo. Los del camión son los de siempre (constantes de Vehicle). Cifras de
    /// juego, no de catálogo: velocidades de pista de tierra, no de carretera.
    /// </summary>
    public sealed class VehicleModel
    {
        /// <summary>Palabra del escenario: vehicle CLASE x y rumbo bando.</summary>
        public string Key;
        /// <summary>Con artículo contraído para los avisos: "al camión", "a la moto".</summary>
        public string Name;
        public string To;
        public string From;
        public double Length;
        public double Width;
        public double MaxSpeed;
        public double MaxReverse;
        public double Acceleration;
        public double Braking;
        public double Drag;
        public double Wheelbase;
        public double MaxSteer;
        public double SteerRate;
        public double HitRadius;
        public double[] HitAlong;
        public double[] SeatAlong;
        public double[] SeatAcross;
        /// <summary>Cuánto le frena cada unidad de pendiente (0,1 es una cuesta del 10 %).</summary>
        public double Climb;
        /// <summary>De dos ruedas: aparcada no cierra el paso a nadie.</summary>
        public bool Small;
        public bool Engine = true;

        public int Seats { get { return SeatAlong.Length; } }

        public static readonly VehicleModel Truck = new VehicleModel
        {
            Key = "camion", Name = "el camión", To = "al camión", From = "del camión", Length = Vehicle.Length, Width = Vehicle.Width,
            MaxSpeed = Vehicle.MaxSpeed, MaxReverse = Vehicle.MaxReverse, Acceleration = Vehicle.Acceleration, Braking = Vehicle.Braking, Drag = Vehicle.Drag,
            Wheelbase = Vehicle.Wheelbase, MaxSteer = Vehicle.MaxSteer, SteerRate = Vehicle.SteerRate, HitRadius = 1.15, HitAlong = new[] { -1.9, 0.0, 1.9 },
            SeatAlong = Vehicle.SeatAlong, SeatAcross = Vehicle.SeatAcross
        };

        public static readonly VehicleModel Car = new VehicleModel
        {
            Key = "coche", Name = "el coche", To = "al coche", From = "del coche", Length = 4.3, Width = 1.7, MaxSpeed = 15.0, MaxReverse = 3.5, Acceleration = 3.6,
            Braking = 8.0, Drag = 1.4, Wheelbase = 2.8, MaxSteer = 0.6, SteerRate = 1.9, HitRadius = 0.88, HitAlong = new[] { -1.3, 0.0, 1.3 },
            SeatAlong = new[] { -0.05, -0.05, -0.95, -0.95 }, SeatAcross = new[] { 0.36, -0.36, 0.36, -0.36 }, Climb = 1.2
        };

        public static readonly VehicleModel Motorcycle = new VehicleModel
        {
            Key = "moto", Name = "la moto", To = "a la moto", From = "de la moto", Length = 2.1, Width = 0.7, MaxSpeed = 16.0, MaxReverse = 1.2, Acceleration = 4.5,
            Braking = 8.5, Drag = 1.3, Wheelbase = 1.4, MaxSteer = 0.55, SteerRate = 2.6, HitRadius = 0.42, HitAlong = new[] { -0.6, 0.6 },
            SeatAlong = new[] { -0.15, -0.72 }, SeatAcross = new[] { 0.0, 0.0 }, Climb = 1.0, Small = true
        };

        public static readonly VehicleModel Bicycle = new VehicleModel
        {
            Key = "bici", Name = "la bicicleta", To = "a la bicicleta", From = "de la bicicleta", Length = 1.8, Width = 0.55, MaxSpeed = 7.5, MaxReverse = 0.8, Acceleration = 2.0,
            Braking = 5.0, Drag = 0.8, Wheelbase = 1.08, MaxSteer = 0.6, SteerRate = 3.0, HitRadius = 0.36, HitAlong = new[] { -0.5, 0.5 },
            SeatAlong = new[] { -0.2 }, SeatAcross = new[] { 0.0 }, Climb = 4.0, Small = true, Engine = false
        };

        public static readonly VehicleModel[] All = { Truck, Car, Motorcycle, Bicycle };

        public static int Find(string key)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Key.Equals(key, StringComparison.Ordinal)) return i;
            return -1;
        }
    }
}
