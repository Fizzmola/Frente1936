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

        // ---- combate ----
        public double MaxHealth = 200.0;
        /// <summary>Tanque: las balas no le hacen nada y casi todo lo demás le hace menos.</summary>
        public bool Armoured;
        /// <summary>Sobre cadenas: gira sobre sí mismo y tumba árboles sin pararse.</summary>
        public bool Tracked;
        public bool Flies;
        /// <summary>Los de dentro no están a tiro mientras el vehículo aguante.</summary>
        public bool Enclosed;
        /// <summary>Pesa lo bastante para tumbar un árbol.</summary>
        public bool Heavy;
        /// <summary>Proyectiles del cañón o bombas, y cartuchos de las ametralladoras (0, sin límite).</summary>
        public int MaxShells;
        public int MaxBelt;
        /// <summary>Segundos que la chatarra tarda en volver entera a su sitio.</summary>
        public int RestoreSeconds = 60;
        /// <summary>Alto del vehículo, para saber si un disparo le pasa por encima.</summary>
        public double Height = 1.7;

        /// <summary>De guerra: ni transporte ni paseo. La IA de los viajes no lo toca.</summary>
        public bool Armed { get { return Tracked || Flies || Fixed || Turret; } }
        /// <summary>De ruedas con torre: el coche blindado. Lo lleva la misma IA que el tanque.</summary>
        public bool Turret;
        /// <summary>Altura de la boca del cañón sobre el suelo.</summary>
        public double Mouth = 1.75;
        /// <summary>Cañón de posición: no anda, gira entero sobre su eje y es de quien tenga su bandera.</summary>
        public bool Fixed;
        /// <summary>Lo que gira la torre por segundo, hasta dónde baja y sube el cañón, y velocidad del proyectil.</summary>
        public double TurretRate = Simulation.TurretRate, GunLow = Simulation.GunLow, GunHigh = Simulation.GunHigh, ShellSpeed = Simulation.ShellSpeed;

        public int Seats { get { return SeatAlong.Length; } }

        public static readonly VehicleModel Truck = new VehicleModel
        {
            Key = "camion", Name = "el camión", To = "al camión", From = "del camión", Length = Vehicle.Length, Width = Vehicle.Width,
            MaxSpeed = Vehicle.MaxSpeed, MaxReverse = Vehicle.MaxReverse, Acceleration = Vehicle.Acceleration, Braking = Vehicle.Braking, Drag = Vehicle.Drag,
            Wheelbase = Vehicle.Wheelbase, MaxSteer = Vehicle.MaxSteer, SteerRate = Vehicle.SteerRate, HitRadius = 1.15, HitAlong = new[] { -1.9, 0.0, 1.9 },
            SeatAlong = Vehicle.SeatAlong, SeatAcross = Vehicle.SeatAcross, MaxHealth = 300.0, Heavy = true, Height = 2.6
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
            SeatAlong = new[] { -0.15, -0.72 }, SeatAcross = new[] { 0.0, 0.0 }, Climb = 1.0, Small = true, MaxHealth = 90.0, Height = 1.2
        };

        public static readonly VehicleModel Bicycle = new VehicleModel
        {
            Key = "bici", Name = "la bicicleta", To = "a la bicicleta", From = "de la bicicleta", Length = 1.8, Width = 0.55, MaxSpeed = 7.5, MaxReverse = 0.8, Acceleration = 2.0,
            Braking = 5.0, Drag = 0.8, Wheelbase = 1.08, MaxSteer = 0.6, SteerRate = 3.0, HitRadius = 0.36, HitAlong = new[] { -0.5, 0.5 },
            SeatAlong = new[] { -0.2 }, SeatAcross = new[] { 0.0 }, Climb = 4.0, Small = true, Engine = false, MaxHealth = 50.0, Height = 1.2
        };

        public static readonly VehicleModel Tank = new VehicleModel
        {
            Key = "tanque", Name = "el tanque", To = "al tanque", From = "del tanque", Length = 4.6, Width = 2.4, MaxSpeed = 7.5, MaxReverse = 3.0, Acceleration = 2.4,
            Braking = 7.0, Drag = 2.6, Wheelbase = 2.6, MaxSteer = 0.6, SteerRate = 4.0, HitRadius = 1.15, HitAlong = new[] { -1.15, 0.0, 1.15 },
            SeatAlong = new[] { -0.1, 0.5 }, SeatAcross = new[] { 0.25, -0.4 }, Climb = 0.8,
            MaxHealth = 1000.0, Armoured = true, Tracked = true, Enclosed = true, Heavy = true, MaxShells = 30, RestoreSeconds = 120, Height = 2.2
        };

        public static readonly VehicleModel Plane = new VehicleModel
        {
            Key = "avion", Name = "el avión", To = "al avión", From = "del avión", Length = 6.4, Width = 1.8, MaxSpeed = 46.0, MaxReverse = 1.5, Acceleration = 6.0,
            Braking = 9.0, Drag = 2.0, Wheelbase = 4.5, MaxSteer = 0.5, SteerRate = 2.5, HitRadius = 0.95, HitAlong = new[] { -2.0, 0.0, 2.0 },
            SeatAlong = new[] { -0.6 }, SeatAcross = new[] { 0.0 },
            MaxHealth = 420.0, Flies = true, Enclosed = true, MaxShells = 6, MaxBelt = 600, RestoreSeconds = 90, Height = 2.6
        };

        public static readonly VehicleModel Cannon = new VehicleModel
        {
            Key = "canon", Name = "el cañón", To = "al cañón", From = "del cañón", Length = 2.4, Width = 1.9, MaxSpeed = 0.0, MaxReverse = 0.0,
            Wheelbase = 1.0, HitRadius = 1.0, HitAlong = new[] { 0.0 }, SeatAlong = new[] { -0.75, -0.95 }, SeatAcross = new[] { 0.55, -0.6 },
            Engine = false, MaxHealth = 600.0, Armoured = true, Fixed = true, MaxShells = 24, RestoreSeconds = 90, Height = 1.6,
            TurretRate = 0.35, GunLow = -0.60, GunHigh = 0.70, ShellSpeed = 75.0, Mouth = Simulation.GunMouth
        };

        /// <summary>Coche blindado genérico de los años treinta: corre más que el tanque y aguanta mucho menos. Solo en los mapas v2.</summary>
        public static readonly VehicleModel ArmouredCar = new VehicleModel
        {
            Key = "blindado", Name = "el blindado", To = "al blindado", From = "del blindado", Length = 4.6, Width = 1.9, MaxSpeed = 11.5, MaxReverse = 4.0, Acceleration = 2.8,
            Braking = 7.5, Drag = 1.6, Wheelbase = 2.9, MaxSteer = 0.58, SteerRate = 1.7, HitRadius = 1.0, HitAlong = new[] { -1.3, 0.0, 1.3 },
            SeatAlong = new[] { -0.35, 0.55 }, SeatAcross = new[] { 0.0, -0.35 }, Climb = 1.0,
            MaxHealth = 480.0, Armoured = true, Turret = true, Enclosed = true, Heavy = true, MaxShells = 36, RestoreSeconds = 90, Height = 2.3
        };

        /// <summary>Cañón contracarro ligero, también de posición: bajo, rápido de apuntar y de tiro tenso.</summary>
        public static readonly VehicleModel AntiTank = new VehicleModel
        {
            Key = "antitanque", Name = "el cañón antitanque", To = "al cañón antitanque", From = "del cañón antitanque", Length = 2.2, Width = 1.6, MaxSpeed = 0.0, MaxReverse = 0.0,
            Wheelbase = 1.0, HitRadius = 0.85, HitAlong = new[] { 0.0 }, SeatAlong = new[] { -0.75, -0.95 }, SeatAcross = new[] { 0.45, -0.5 },
            Engine = false, MaxHealth = 380.0, Armoured = true, Fixed = true, MaxShells = 30, RestoreSeconds = 90, Height = 1.2,
            TurretRate = 0.8, GunLow = -0.25, GunHigh = 0.35, ShellSpeed = 160.0, Mouth = 0.80
        };

        /// <summary>Los de transporte, que son los que la IA coge para viajar.</summary>
        public static readonly VehicleModel[] All = { Truck, Car, Motorcycle, Bicycle };
        /// <summary>Todos, en el orden en que se guardan en el escenario.</summary>
        public static readonly VehicleModel[] Every = { Truck, Car, Motorcycle, Bicycle, Tank, Plane, Cannon, ArmouredCar, AntiTank };

        public static int Find(string key)
        {
            for (int i = 0; i < Every.Length; i++)
                if (Every[i].Key.Equals(key, StringComparison.Ordinal)) return i;
            return -1;
        }
    }
}
