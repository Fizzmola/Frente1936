using System;

namespace Frente.Core
{
    /// <summary>
    /// Movimiento con peso de quien lleva una persona: arranca y frena en unas décimas, nota la cuesta, no esprinta hacia
    /// atrás y, corriendo, se desliza a cubierto. La IA conserva su paso: su navegación cuenta con parar en seco.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Metros por segundo que gana, pierde y corrige en el aire cada segundo.</summary>
        public const double Gain = 15.0;
        public const double Brake = 24.0;
        public const double AirControl = 5.0;
        /// <summary>Ni de lado ni de espaldas se corre: por debajo de este coseno entre el paso y la mirada, trote.</summary>
        public const double SprintCone = 0.35;
        public const double SideJog = 3.6;
        public const double BackWalk = 2.4;
        /// <summary>Deslizamiento: 0,7 s que empiezan a 6,4 m/s, y dos segundos y medio hasta poder repetir.</summary>
        public const int SlideTicks = 14;
        public const int SlideRest = 50;
        public const double SlideSpeed = 6.4;
        public const double SlideEnd = 2.2;

        /// <summary>Movimiento con peso. Apagarlo devuelve el paso instantáneo; solo para comparar.</summary>
        public bool Momentum = true;

        public bool Sliding(Soldier s)
        {
            return Tick - s.SlideTick < SlideTicks;
        }

        private bool HasMomentum(Soldier s)
        {
            return Momentum && s.ControllerId != Soldier.AiController;
        }

        /// <summary>Corriendo y al pulsar agacharse, se lanza hacia donde iba.</summary>
        private void TrySlide(Soldier s)
        {
            double v = Math.Sqrt(s.VelX * s.VelX + s.VelY * s.VelY);
            if (s.Crouched || !s.Intent.Crouch || s.Prone || s.Winded || v < 4.2 || Airborne(s) || s.Dragging >= 0
                || CarriesHeavy(s) || Tick - s.SlideTick < SlideRest || World.InWire(s.X, s.Y)) return;
            s.SlideTick = Tick;
            s.Fatigue = Math.Min(1.0, s.Fatigue + 0.1);
            s.VelX *= SlideSpeed / v;
            s.VelY *= SlideSpeed / v;
        }

        /// <summary>Límite de velocidad según hacia dónde anda respecto a la mirada y la cuesta que pisa.</summary>
        private double Footing(Soldier s, double ux, double uy, double limit)
        {
            double facing = ux * s.LookX + uy * s.LookY;
            if (facing < -0.5) limit = Math.Min(limit, BackWalk);
            else if (facing < SprintCone) limit = Math.Min(limit, SideJog);
            double rise = World.Ground(s.X + ux * 0.6, s.Y + uy * 0.6) - World.Ground(s.X, s.Y);
            double grade = Math.Max(-1.0, Math.Min(1.0, rise / 0.6));
            return limit * (grade > 0.0 ? 1.0 - 0.45 * grade : 1.0 - 0.06 * grade);
        }

        /// <summary>Lleva la velocidad hacia la pedida. Devuelve el avance de este paso.</summary>
        private void Steer(Soldier s, double limit, double length, out double stepX, out double stepY)
        {
            if (Sliding(s))
            {
                double v = Math.Sqrt(s.VelX * s.VelX + s.VelY * s.VelY);
                double t = (Tick - s.SlideTick + 1.0) / SlideTicks, wanted = SlideSpeed + (SlideEnd - SlideSpeed) * t * t;
                if (v > 0.01)
                {
                    s.VelX *= Math.Min(1.0, wanted / v);
                    s.VelY *= Math.Min(1.0, wanted / v);
                }
            }
            else
            {
                double wx = 0.0, wy = 0.0;
                if (length > 0.001)
                {
                    double ux = s.Intent.MoveX / length, uy = s.Intent.MoveY / length;
                    double top = Footing(s, ux, uy, limit) * Math.Min(1.0, length);
                    wx = ux * top;
                    wy = uy * top;
                }
                double dx = wx - s.VelX, dy = wy - s.VelY, d = Math.Sqrt(dx * dx + dy * dy);
                bool slower = wx * wx + wy * wy < s.VelX * s.VelX + s.VelY * s.VelY;
                double most = (Airborne(s) ? AirControl : slower ? Brake : Gain) / TicksPerSecond;
                double k = d <= most ? 1.0 : most / d;
                s.VelX += dx * k;
                s.VelY += dy * k;
            }
            stepX = s.VelX / TicksPerSecond;
            stepY = s.VelY / TicksPerSecond;
        }

        /// <summary>
        /// Arma apoyada: quieto, apuntando y con un parapeto, un alféizar o una esquina a mano. El tiro se abre menos y la
        /// patada se reparte. Solo cuenta para quien lleva una persona: la puntería de la IA ya está ajustada sin esto.
        /// </summary>
        public bool Rested(Soldier s)
        {
            if (s.ControllerId == Soldier.AiController || !s.Alive || s.Riding >= 0 || !s.Intent.Aim || s.Speed > 0.4 || s.Weapon.Sidearm
                || Airborne(s) || Planted(s) || s.ReloadUntil > 0) return false;
            if (s.Prone) return true;
            for (double d = 0.4; d <= 0.95; d += 0.18)
            {
                Obstacle o = World.Blocking(s.X + s.LookX * d, s.Y + s.LookY * d);
                if (o != null) return !o.Tall && !o.Water;
            }
            // Contra la jamba de una puerta o la esquina de una casa.
            for (int side = -1; side <= 1; side += 2)
            {
                Obstacle o = World.Blocking(s.X + s.LookX * 0.3 - s.LookY * 0.3 * side, s.Y + s.LookY * 0.3 + s.LookX * 0.3 * side);
                if (o != null && o.Tall) return true;
            }
            return false;
        }

        /// <summary>Lo que no se ha podido andar se pierde: contra un muro no se guarda carrerilla.</summary>
        private static void Settle(Soldier s, double movedX, double movedY)
        {
            s.VelX = movedX * TicksPerSecond;
            s.VelY = movedY * TicksPerSecond;
        }
    }
}
