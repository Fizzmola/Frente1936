using System;

namespace Frente.Core
{
    /// <summary>
    /// El avión: vuelo de juego, no de simulador. El morro va hacia donde mira el piloto, el gas se queda donde se deja,
    /// se despega con velocidad, se entra en pérdida sin ella y se estrella contra lo que toque.
    /// </summary>
    public sealed partial class Simulation
    {
        public const double TakeOffSpeed = 19.0, StallSpeed = 15.0, SlowFlight = 22.0, Ceiling = 320.0;
        /// <summary>Con menos altura no da tiempo a abrir el paracaídas.</summary>
        public const double ChuteFloor = 14.0;

        private void Fly(Vehicle v)
        {
            const double dt = 1.0 / TicksPerSecond;
            VehicleModel m = v.Model;
            Soldier pilot = v.Driver >= 0 ? Soldiers[v.Driver] : null;
            double gas = pilot != null ? Math.Max(-1.0, Math.Min(1.0, pilot.Intent.Drive)) : 0.0;
            double rudder = pilot != null ? Math.Max(-1.0, Math.Min(1.0, pilot.Intent.Turn)) : 0.0;
            double wantHeading = v.Heading, wantPitch = pilot != null && pilot.Intent.HasAimSlope ? Math.Atan(pilot.Intent.AimSlope) : 0.0;
            if (pilot != null) wantHeading = Math.Atan2(pilot.LookY, pilot.LookX);
            double before = World.Ground(v.X, v.Y), altitude = before + v.Lift;
            if (!v.Flying)
            {
                v.Pitch = v.Roll = 0.0;
                v.Throttle = Math.Max(0.0, gas);
                if (gas > 0.0) v.Speed += m.Acceleration * (1.0 - Math.Max(0.0, v.Speed) / m.MaxSpeed * 0.6) * dt;
                else if (gas < 0.0) v.Speed = v.Speed > 0.2 ? Math.Max(0.0, v.Speed - m.Braking * dt) : Math.Max(-m.MaxReverse, v.Speed - 1.5 * dt);
                else v.Speed = v.Speed > 0.0 ? Math.Max(0.0, v.Speed - m.Drag * dt) : Math.Min(0.0, v.Speed + m.Drag * dt);
                double steer = rudder * m.MaxSteer / (1.0 + Math.Abs(v.Speed) * 0.12), change = m.SteerRate * dt;
                v.Steer += Math.Max(-change, Math.Min(change, steer - v.Steer));
                double heading = v.Heading + v.Speed / m.Wheelbase * Math.Tan(v.Steer) * dt;
                double x = v.X + Math.Cos(heading) * v.Speed * dt, y = v.Y + Math.Sin(heading) * v.Speed * dt;
                if (Math.Abs(v.Speed) < 1e-6) return;
                if (Vehicle.Blocked(World, x, y, heading, m) || HitsSomeoneOnFoot(v, x, y, heading) || !EntersZone(v, x, y) || TreeStops(v, x, y, heading))
                {
                    if (Math.Abs(v.Speed) > 6.0) Hurt(v, Math.Abs(v.Speed) * 14.0, pilot != null ? pilot.Id : -1);
                    v.Speed = 0.0;
                    return;
                }
                Metrics.VehicleMeters += Math.Abs(v.Speed) * dt;
                v.X = x;
                v.Y = y;
                v.Heading = heading;
                // El suelo que se hunde por delante también despega: si no, un cambio de rasante lo clavaba.
                double drop = altitude - World.Ground(x, y);
                bool pulls = pilot != null && (wantPitch > 0.03 && v.Speed > TakeOffSpeed || v.Speed > TakeOffSpeed * 1.35);
                if (pulls)
                {
                    v.Pitch = 0.12;
                    v.Lift = Math.Max(0.35, drop + 0.35);
                    Metrics.TakeOffs++;
                }
                return;
            }

            v.Steer = 0.0;
            v.Throttle = Math.Max(0.0, Math.Min(1.0, v.Throttle + gas * 0.6 * dt));
            if (pilot == null) { v.Throttle = 0.0; wantPitch = -0.35; }
            // Al borde del mapa el avión da la vuelta solo.
            const double edge = 70.0;
            if (v.X < edge || v.Y < edge || v.X > World.Width - edge || v.Y > World.Height - edge)
            {
                wantHeading = Math.Atan2(World.Height / 2.0 - v.Y, World.Width / 2.0 - v.X);
                wantPitch = Math.Max(0.05, wantPitch);
                rudder = 0.0;
            }
            if (v.Lift > Ceiling) wantPitch = Math.Min(wantPitch, -0.03);
            wantPitch = Math.Max(-0.9, Math.Min(0.75, wantPitch));
            bool stalled = v.Speed < StallSpeed;
            if (stalled) wantPitch = -0.5;
            double grip = Math.Max(0.35, Math.Min(1.0, v.Speed / 30.0));
            double yaw = Wrap(wantHeading - v.Heading) * 2.4 + rudder * 0.6;
            yaw = Math.Max(-1.0, Math.Min(1.0, yaw)) * grip;
            v.Heading = Wrap(v.Heading + yaw * dt);
            double lean = Math.Max(-0.95 * grip, Math.Min(0.95 * grip, (wantPitch - v.Pitch) * 2.6));
            v.Pitch += lean * dt;
            v.Roll += (yaw * 1.05 - v.Roll) * Math.Min(1.0, 4.0 * dt);
            double target = SlowFlight + (m.MaxSpeed - SlowFlight) * v.Throttle;
            if (pilot == null) target = 16.0;
            v.Speed += ((target - v.Speed) * 0.35 - 9.81 * Math.Sin(v.Pitch) * 0.75) * dt;
            v.Speed = Math.Max(6.0, Math.Min(m.MaxSpeed * 1.35, v.Speed));
            double along = Math.Cos(v.Pitch) * v.Speed * dt, rise = Math.Sin(v.Pitch) * v.Speed * dt;
            if (stalled) rise -= 5.0 * dt;
            v.X = Math.Max(3.0, Math.Min(World.Width - 3.0, v.X + Math.Cos(v.Heading) * along));
            v.Y = Math.Max(3.0, Math.Min(World.Height - 3.0, v.Y + Math.Sin(v.Heading) * along));
            Metrics.VehicleMeters += along;
            double ground = World.Ground(v.X, v.Y);
            v.Lift = altitude + rise - ground;
            int guilty = pilot != null ? pilot.Id : -1;
            if (Strikes(v))
            {
                Hurt(v, 10000.0, guilty);
                return;
            }
            if (v.Lift > 0.3) return;
            // Toma tierra: despacio, sin caer a plomo y en un suelo que lo permita.
            double slope = (ground - before) / Math.Max(0.01, along), sink = Math.Tan(v.Pitch) - slope;
            v.Lift = 0.0;
            if (pilot == null || v.Speed > 33.0 || sink < -0.32 || Math.Abs(slope) > 0.3 || Vehicle.Blocked(World, v.X, v.Y, v.Heading, m)) Hurt(v, 10000.0, guilty);
            else
            {
                if (sink < -0.17) Hurt(v, 70.0, guilty);
                Metrics.Landings++;
                v.Pitch = v.Roll = 0.0;
            }
        }

        /// <summary>El morro o la punta de un ala tocan una casa, un muro o un árbol.</summary>
        private bool Strikes(Vehicle v)
        {
            if (v.Lift > 45.0) return false;
            double fx = v.ForwardX, fy = v.ForwardY, tip = 4.0 * Math.Cos(v.Roll);
            for (int k = -1; k <= 1; k++)
            {
                double x = v.X + fx * (k == 0 ? 2.6 : 0.4) - fy * tip * k, y = v.Y + fy * (k == 0 ? 2.6 : 0.4) + fx * tip * k;
                // El ala de dentro baja en el viraje.
                if (World.SolidAt(x, y, Math.Max(0.4, v.Lift + 0.8 - Math.Sin(v.Roll) * 4.0 * k))) return true;
            }
            if (v.Lift > 12.0) return false;
            World.TreesNear(v.X, v.Y, 3.0, trees);
            foreach (int i in trees)
                if (v.Lift < World.Trees[i][2] * 1.6 && Math.Abs(-(World.Trees[i][0] - v.X) * fy + (World.Trees[i][1] - v.Y) * fx) < 1.6) return true;
            return false;
        }

        /// <summary>Salta en paracaídas si va alto; en tierra baja como de cualquier otro.</summary>
        private bool Bail(Soldier s, Vehicle v)
        {
            if (!v.Flying) return false;
            if (v.Lift < ChuteFloor) return true;
            Vacate(s);
            s.ChuteZ = v.Lift;
            s.X = v.X - v.ForwardX * 4.0;
            s.Y = v.Y - v.ForwardY * 4.0;
            Metrics.Dismounts++;
            Events.Add(new GameEvent(Tick, GameEvent.Dismounted, s.Id, v.Id, s.X, s.Y));
            return true;
        }

        /// <summary>Baja en paracaídas: se deja llevar un poco hacia donde quiere andar. Devuelve si sigue en el aire.</summary>
        private bool Drift(Soldier s)
        {
            if (s.ChuteZ <= 0.0) return false;
            double n = Math.Sqrt(s.Intent.MoveX * s.Intent.MoveX + s.Intent.MoveY * s.Intent.MoveY), ground = World.Ground(s.X, s.Y);
            if (n > 0.01)
            {
                double step = 4.0 / TicksPerSecond / Math.Max(1.0, n);
                s.X = Math.Max(1.0, Math.Min(World.Width - 1.0, s.X + s.Intent.MoveX * step));
                s.Y = Math.Max(1.0, Math.Min(World.Height - 1.0, s.Y + s.Intent.MoveY * step));
            }
            s.ChuteZ += ground - World.Ground(s.X, s.Y) - 5.5 / TicksPerSecond;
            s.Speed = s.VelX = s.VelY = 0.0;
            s.Crouched = s.Prone = s.Running = false;
            if (s.ChuteZ > 0.0) return true;
            s.ChuteZ = 0.0;
            if (Collides(s.X, s.Y) || World.InsideHouse(s.X, s.Y))
            {
                int cell = World.NearestFree(s.X, s.Y, s.Side == 0 ? 1 : -1, true);
                s.X = World.CellX(cell);
                s.Y = World.CellY(cell);
            }
            return false;
        }
    }
}
