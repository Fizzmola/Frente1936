using System;

namespace Frente.Core
{
    /// <summary>Lo que hace falta para que un vehículo se rompa, dispare o vuele. El tanque y el avión lo usan todo; el resto, solo el daño.</summary>
    public sealed partial class Vehicle
    {
        /// <summary>Vida que le queda; a cero es chatarra hasta que vuelve entero a su sitio.</summary>
        public double Health;
        /// <summary>Paso en que quedó destruido, o -1.</summary>
        public int WreckedTick = -1;
        /// <summary>Último daño recibido: mientras se le pega no se repara solo.</summary>
        public int HurtTick = -1000;

        /// <summary>Hacia dónde apunta la torre, en rumbo absoluto, y pendiente del cañón.</summary>
        public double Turret;
        public double GunSlope;
        public int NextShellTick;
        public int NextGunTick;
        /// <summary>Proyectiles del cañón, o bombas del avión; y cartuchos de las ametralladoras del avión.</summary>
        public int Shells;
        public int Belt;

        /// <summary>Último punto que la IA ha dado al cañón de posición, y cuándo (-1, ninguno).</summary>
        public double AimX, AimY;
        public int AimTick = -1;

        /// <summary>Metros sobre el suelo. En tierra, 0.</summary>
        public double Lift;
        public double Pitch;
        public double Roll;
        /// <summary>Palanca de gas del avión, de 0 a 1.</summary>
        public double Throttle;

        public bool Wrecked { get { return WreckedTick >= 0; } }
        /// <summary>En el aire: no estorba ni atropella a nadie de abajo.</summary>
        public bool Flying { get { return Lift > 0.3; } }

        /// <summary>
        /// Distancia a la que una recta entra en la caja, o -1. (ux, uy) es unitario. Para balas y proyectiles.
        /// </summary>
        public double Enter(double x, double y, double ux, double uy, double limit, double margin)
        {
            double fx = ForwardX, fy = ForwardY, dx = x - X, dy = y - Y;
            double pa = dx * fx + dy * fy, ps = -dx * fy + dy * fx, va = ux * fx + uy * fy, vs = -ux * fy + uy * fx;
            double t0 = 0.0, t1 = limit;
            if (!Slab(pa, va, Model.Length / 2.0 + margin, ref t0, ref t1) || !Slab(ps, vs, Model.Width / 2.0 + margin, ref t0, ref t1)) return -1.0;
            return t0;
        }

        private static bool Slab(double p, double v, double half, ref double t0, ref double t1)
        {
            if (Math.Abs(v) < 1e-9) return Math.Abs(p) <= half;
            double a = (-half - p) / v, b = (half - p) / v;
            t0 = Math.Max(t0, Math.Min(a, b));
            t1 = Math.Min(t1, Math.Max(a, b));
            return t0 <= t1;
        }

        /// <summary>Entero, con la munición completa y la torre al frente.</summary>
        public void Restore()
        {
            Health = Model.MaxHealth;
            WreckedTick = -1;
            Turret = Heading;
            GunSlope = 0.0;
            Shells = Model.MaxShells;
            Belt = Model.MaxBelt;
            Lift = Pitch = Roll = Throttle = 0.0;
        }

        private void SyncArmour(StateCodec c)
        {
            Health = c.Real(Health);
            WreckedTick = c.Whole(WreckedTick);
            HurtTick = c.Whole(HurtTick);
            Turret = c.Real(Turret);
            GunSlope = c.Real(GunSlope);
            NextShellTick = c.Whole(NextShellTick);
            NextGunTick = c.Whole(NextGunTick);
            Shells = c.Whole(Shells);
            Belt = c.Whole(Belt);
            Lift = c.Real(Lift);
            Pitch = c.Real(Pitch);
            Roll = c.Real(Roll);
            Throttle = c.Real(Throttle);
            if (c.FormatVersion < 26) return;
            Side = c.Whole(Side);
            AimX = c.Real(AimX);
            AimY = c.Real(AimY);
            AimTick = c.Whole(AimTick);
        }
    }
}
