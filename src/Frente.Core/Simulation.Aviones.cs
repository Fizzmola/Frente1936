using System;

namespace Frente.Core
{
    /// <summary>
    /// La IA a los mandos del avión: despega de su pista, busca lo que los suyos han visto, entra en picado con las ametralladoras,
    /// suelta bombas donde no hay amigos, esquiva el monte y vuelve a tomar tierra para reponerse. Usa los mismos mandos que el
    /// jugador. En los campos del viaje guarda la fase (TripRetries) y desde cuándo (TripReverseUntil).
    /// </summary>
    public sealed partial class Simulation
    {
        private const int Climbing = 0, Attacking = 1, Leaving = 2, Homing = 3, Landing = 4;
        /// <summary>Segundos como mucho en una misma entrada, por si el objetivo se escapa.</summary>
        private const int RunTicks = 22 * TicksPerSecond;
        private const double RunStart = 420.0, BombClear = 24.0, Edge = 78.0;

        private void FlyPlane(Vehicle v)
        {
            Soldier pilot = v.Driver >= 0 ? Soldiers[v.Driver] : null;
            if (pilot == null || pilot.ControllerId != Soldier.AiController || pilot.Id != v.Booked[0]) { Unbook(v); return; }
            Intent n = pilot.Intent;
            n.Stop();
            n.HasAimSlope = true;
            n.AimSlope = 0.0;
            n.LookX = v.ForwardX;
            n.LookY = v.ForwardY;
            bool spent = v.Shells == 0 && v.Belt < 120 || v.Health < v.Model.MaxHealth * 0.4;
            if (!v.Flying) { Taxi(v, pilot, spent); return; }
            // Sin remedio: salta en paracaídas si aún hay altura.
            if (v.Health < v.Model.MaxHealth * 0.12 && v.Lift > ChuteFloor + 6.0) { n.Use = true; return; }
            if (spent && v.TripRetries < Homing) Phase(v, Homing);
            double height = World.Ground(v.X, v.Y) + v.Lift;
            if (v.TripRetries >= Homing) { GoHome(v, pilot, height); return; }
            double tx, ty, tz;
            Vehicle prey;
            if (!AirTarget(v, pilot, out tx, out ty, out tz, out prey))
            {
                // Nada que atacar: da vueltas sobre el frente.
                double a = Tick * 0.004 + v.Id * 2.0;
                Steer(v, pilot, World.Width / 2.0 + Math.Cos(a) * World.Width * 0.25 - v.X, World.Height / 2.0 + Math.Sin(a) * World.Height * 0.25 - v.Y, 0.0, 70.0, 0.4);
                pilot.Mind.Reason = "patrulla con " + v.Model.Name;
                return;
            }
            double dx = tx - v.X, dy = ty - v.Y, d = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy)), off = Math.Abs(Wrap(Math.Atan2(dy, dx) - v.Heading));
            if (prey != null && prey.Flying)
            {
                // Combate aéreo: se le pone a la cola y tira por delante.
                double lead = d / 400.0;
                dx += prey.ForwardX * prey.Speed * lead;
                dy += prey.ForwardY * prey.Speed * lead;
                Steer(v, pilot, dx, dy, (tz - height) / d, 22.0, d > 120.0 ? 1.0 : 0.2);
                n.Fire = d < 260.0 && off < 0.06 && Math.Abs(Math.Atan2(tz - height, d) - v.Pitch) < 0.07;
                pilot.Mind.Reason = "persigue a un avión";
                return;
            }
            if (v.TripRetries == Climbing)
            {
                // Se separa lo bastante para entrar recto y desde arriba.
                bool ready = d > RunStart * 0.75 && d < RunStart * 1.6 && off < 0.35 && height > tz + 45.0;
                if (ready) { Phase(v, Attacking); return; }
                if (d < RunStart * 0.75) Steer(v, pilot, -dx + dy * 0.4, -dy - dx * 0.4, 0.0, 75.0, 0.6);
                else Steer(v, pilot, dx, dy, (tz + 85.0 - height) / Math.Max(80.0, d - RunStart), 60.0, 0.7);
                pilot.Mind.Reason = "toma altura con " + v.Model.Name;
                return;
            }
            if (v.TripRetries == Leaving)
            {
                Steer(v, pilot, v.ForwardX, v.ForwardY, 0.3, 80.0, 1.0);
                if (Tick - v.TripReverseUntil > 4 * TicksPerSecond) Phase(v, Climbing);
                pilot.Mind.Reason = "sale de la pasada";
                return;
            }
            // La pasada: morro al blanco, ráfagas y bomba cuando va a caer encima.
            double slope = (tz + 0.8 - height) / d;
            Steer(v, pilot, dx, dy, slope, 13.0, 0.25);
            n.Fire = d < 340.0 && d > 40.0 && off < 0.05 && Math.Abs(Math.Atan(slope) - v.Pitch) < 0.05 && (Tick / 12) % 4 != 3 && !FriendNear(v.Side, tx, ty, 7.0);
            double vz = Math.Sin(v.Pitch) * v.Speed, fall = (vz + Math.Sqrt(Math.Max(0.0, vz * vz + 2.0 * 9.81 * Math.Max(0.0, height - tz)))) / 9.81, throws = Math.Cos(v.Pitch) * v.Speed * fall;
            double along = dx * v.ForwardX + dy * v.ForwardY, across = Math.Abs(-dx * v.ForwardY + dy * v.ForwardX);
            n.Aim = v.Lift > 12.0 && Math.Abs(along - throws) < 9.0 && across < 9.0 && !FriendNear(v.Side, tx, ty, BombClear);
            pilot.Mind.Reason = "ataca con " + v.Model.Name;
            if (along < Math.Max(28.0, throws - 14.0) || Tick - v.TripReverseUntil > RunTicks) Phase(v, Leaving);
        }

        private void Phase(Vehicle v, int phase)
        {
            v.TripRetries = phase;
            v.TripReverseUntil = Tick;
        }

        /// <summary>
        /// Rumbo y morro, sin tocar el monte: mira el terreno por delante y sube a tiempo; si no llega, vira hacia lo más bajo.
        /// </summary>
        private void Steer(Vehicle v, Soldier pilot, double dx, double dy, double slope, double clear, double gas)
        {
            double n = Math.Max(1e-6, Math.Sqrt(dx * dx + dy * dy)), want = Math.Atan2(dy / n, dx / n), height = World.Ground(v.X, v.Y) + v.Lift;
            double turn = Wrap(want - v.Heading);
            // Lo que va a recorrer de verdad: el morro no gira de golpe.
            double near = Rise(v.X, v.Y, v.Heading + Math.Max(-0.5, Math.Min(0.5, turn)), height, clear);
            if (near > 0.5)
            {
                double left = Rise(v.X, v.Y, v.Heading + 0.9, height, clear), right = Rise(v.X, v.Y, v.Heading - 0.9, height, clear);
                want = v.Heading + (left < right ? 0.9 : -0.9);
                near = Math.Max(near * 0.8, Math.Min(left, right));
            }
            slope = Math.Max(slope, near);
            pilot.Intent.LookX = Math.Cos(want);
            pilot.Intent.LookY = Math.Sin(want);
            pilot.Intent.AimSlope = Math.Max(-0.6, Math.Min(0.6, slope));
            double throttle = slope > 0.12 || v.Speed < SlowFlight ? 1.0 : gas;
            pilot.Intent.Drive = v.Throttle < throttle - 0.04 ? 1.0 : v.Throttle > throttle + 0.04 ? -1.0 : 0.0;
        }

        /// <summary>Pendiente que hace falta para pasar con ese margen sobre lo que hay delante.</summary>
        private double Rise(double x, double y, double heading, double height, double clear)
        {
            double worst = -1.0, ux = Math.Cos(heading), uy = Math.Sin(heading);
            for (double d = 15.0; d <= 420.0; d += d < 90.0 ? 15.0 : 30.0)
            {
                double px = Math.Max(1.0, Math.Min(World.Width - 1.0, x + ux * d)), py = Math.Max(1.0, Math.Min(World.Height - 1.0, y + uy * d));
                worst = Math.Max(worst, (World.Ground(px, py) + clear - height) / Math.Max(45.0, d));
            }
            return worst;
        }

        /// <summary>
        /// Qué atacar: un avión enemigo cercano, un tanque a la vista, el enemigo que alguno de los suyos ha visto hace poco o, si
        /// no, la bandera ajena más disputada. Nada que su bando no sepa.
        /// </summary>
        private bool AirTarget(Vehicle v, Soldier pilot, out double x, out double y, out double z, out Vehicle prey)
        {
            prey = null;
            double best = 1e9;
            foreach (Vehicle o in World.Vehicles)
            {
                if (o.Side == v.Side || o.Wrecked || o.FreeSeats() == o.Seats.Length || !o.Model.Engine) continue;
                if (World.SafeZoneAt(o.X, o.Y, o.Side) != null && !o.Flying) continue;
                double d = Distance(o.X, o.Y, v.X, v.Y);
                if (o.Flying ? d > 480.0 || v.TripRetries == Attacking : d > 650.0) continue;
                double score = d * (o.Flying ? 0.8 : o.Model.Tracked ? 0.5 : 1.0);
                if (score >= best) continue;
                best = score;
                prey = o;
            }
            if (prey != null)
            {
                double lead = prey.Flying ? 0.0 : Math.Min(3.0, Distance(prey.X, prey.Y, v.X, v.Y) / 45.0);
                x = prey.X + prey.ForwardX * prey.Speed * lead;
                y = prey.Y + prey.ForwardY * prey.Speed * lead;
                z = World.Ground(prey.X, prey.Y) + prey.Lift + 1.0;
                return true;
            }
            x = y = z = 0.0;
            foreach (Soldier mate in Soldiers)
            {
                if (!mate.Alive || mate.Side != v.Side || (mate.Id + Tick) % 3 != 0 && mate != pilot) continue;
                for (int e = 0; e < mate.Knowledge.Tick.Length; e++)
                {
                    if (!mate.Knowledge.Visible[e] || World.SafeZones.Length > 0 && World.SafeZoneAt(mate.Knowledge.X[e], mate.Knowledge.Y[e], 1 - v.Side) != null) continue;
                    // En plena pasada no se cambia de blanco por otro que esté a un lado.
                    double kx = mate.Knowledge.X[e], ky = mate.Knowledge.Y[e], d = Distance(kx, ky, v.X, v.Y), off = Math.Abs(Wrap(Math.Atan2(ky - v.Y, kx - v.X) - v.Heading));
                    double score = d + off * 220.0 + (FriendNear(v.Side, kx, ky, 12.0) ? 500.0 : 0.0) + (e % 4) * 6.0;
                    if (score >= best) continue;
                    best = score;
                    x = kx;
                    y = ky;
                }
            }
            if (best > 1e8)
                foreach (Sector s in World.Sectors)
                {
                    if (!s.Active || s.Owner == v.Side || s.Owner < 0) continue;
                    double d = Distance(s.X, s.Y, v.X, v.Y);
                    if (d >= best) continue;
                    best = d;
                    x = s.X;
                    y = s.Y;
                }
            if (best > 1e8) return false;
            z = World.Ground(x, y);
            return true;
        }

        private bool FriendNear(int side, double x, double y, double reach)
        {
            foreach (Soldier s in Soldiers)
                if (s.Alive && s.Side == side && !s.Enclosed && DistanceSquared(s.X, s.Y, x, y) < reach * reach) return true;
            return false;
        }

        /// <summary>
        /// Rumbo de aterrizaje: el de despegue o el contrario, el que deja una recta de entrada sin salirse del mapa ni rozar el monte.
        /// </summary>
        private double Runway(Vehicle v, out double run, out double tx, out double ty)
        {
            // Toma en mitad de la pista: sirve entrando por cualquiera de las dos puntas.
            tx = v.HomeX + Math.Cos(v.HomeHeading) * 40.0;
            ty = v.HomeY + Math.Sin(v.HomeHeading) * 40.0;
            double heading = v.HomeHeading, touch = World.Ground(tx, ty);
            for (run = 260.0; run > 130.0; run -= 40.0)
                for (int k = 0; k < 2; k++)
                {
                    double h = heading + k * Math.PI, x = tx - Math.Cos(h) * run, y = ty - Math.Sin(h) * run;
                    if (x < Edge || y < Edge || x > World.Width - Edge || y > World.Height - Edge) continue;
                    bool clear = true;
                    for (double d = 20.0; d < run && clear; d += 15.0)
                        clear = World.Ground(tx - Math.Cos(h) * d, ty - Math.Sin(h) * d) < touch + d * GlideSlope - 1.0;
                    if (clear) return h;
                }
            run = 170.0;
            return heading;
        }

        private const double GlideSlope = 0.13;

        private void GoHome(Vehicle v, Soldier pilot, double height)
        {
            double run, tx, ty, heading = Runway(v, out run, out tx, out ty), ux = Math.Cos(heading), uy = Math.Sin(heading), touch = World.Ground(tx, ty);
            double back = -((v.X - tx) * ux + (v.Y - ty) * uy), across = -(v.X - tx) * uy + (v.Y - ty) * ux;
            pilot.Mind.Reason = "vuelve a la pista";
            if (v.TripRetries == Homing)
            {
                double ex = tx - ux * run, ey = ty - uy * run, d = Distance(v.X, v.Y, ex, ey), aligned = Math.Abs(Wrap(heading - v.Heading));
                double entry = touch + run * GlideSlope;
                if (d < 45.0 && aligned < 0.6 && height < entry + 22.0) { Phase(v, Landing); return; }
                // Rodea hasta quedar detrás de la entrada y con el morro hacia la pista.
                double lag = Math.Min(140.0, d * 0.45) * Math.Min(1.0, aligned);
                double gx = ex - ux * lag, gy = ey - uy * lag;
                gx = Math.Max(Edge, Math.Min(World.Width - Edge, gx));
                gy = Math.Max(Edge, Math.Min(World.Height - Edge, gy));
                Steer(v, pilot, gx - v.X, gy - v.Y, Math.Max(-0.35, (entry + 4.0 - height) / Math.Max(60.0, d)), d < 260.0 ? 16.0 : 45.0, d < 380.0 ? 0.0 : 0.6);
                return;
            }
            if (back < -70.0 && v.Lift > 0.8 || back < -110.0 || Math.Abs(across) > 14.0 && back < 60.0 || Tick - v.TripReverseUntil > 30 * TicksPerSecond)
            {
                // Mal alineado: otra vuelta.
                Phase(v, Homing);
                return;
            }
            double aim = Math.Atan2(uy, ux) - Math.Max(-0.7, Math.Min(0.7, across / 45.0));
            double level = back > 0.0 ? touch + back * GlideSlope : touch, down = (level - height) / 38.0 - (back > 12.0 ? GlideSlope : 0.0), ahead = World.Ground(v.X + v.ForwardX * 12.0, v.Y + v.ForwardY * 12.0) - World.Ground(v.X, v.Y);
            // Recoge antes de tocar.
            if (v.Lift < 5.0) down = ahead / 12.0 - 0.05 - v.Lift * 0.03;
            pilot.Intent.LookX = Math.Cos(aim);
            pilot.Intent.LookY = Math.Sin(aim);
            pilot.Intent.AimSlope = Math.Max(-0.3, Math.Min(0.3, down));
            pilot.Intent.Drive = v.Speed < 19.0 ? 1.0 : -1.0;
            pilot.Mind.Reason = "aterriza";
        }

        /// <summary>En tierra: se repone, los mecánicos lo encaran a la pista y despega recto.</summary>
        private void Taxi(Vehicle v, Soldier pilot, bool spent)
        {
            Intent n = pilot.Intent;
            double off = Wrap(v.HomeHeading - v.Heading);
            bool rolling = v.TripRetries == Climbing && v.Speed > 1.0;
            if (!rolling)
            {
                if (v.TripRetries != Climbing || spent || v.Health < v.Model.MaxHealth * 0.85 || v.Shells < v.Model.MaxShells || Math.Abs(off) > 0.02 || Distance(v.X, v.Y, v.HomeX, v.HomeY) > 1.5)
                {
                    pilot.Mind.Reason = "repone " + v.Model.Name;
                    n.Drive = Math.Abs(v.Speed) > 0.3 ? -Math.Sign(v.Speed) : 0.0;
                    if (Math.Abs(v.Speed) > 0.3) return;
                    v.Speed = 0.0;
                    if (!AtDepot(v)) { n.Use = true; EndTrip(v); return; }
                    PushBack(v, off);
                    if (v.Health >= v.Model.MaxHealth * 0.85 && v.Shells >= v.Model.MaxShells) v.TripRetries = Climbing;
                    v.TripReverseUntil = Tick;
                    return;
                }
                // Que no haya nadie delante, ni otro avión rodando.
                foreach (Vehicle o in World.Vehicles)
                    if (o != v && !o.Flying && !o.Wrecked && Math.Abs(o.Speed) > 0.5 && Distance(o.X, o.Y, v.X, v.Y) < 160.0) { pilot.Mind.Reason = "espera pista"; return; }
                foreach (Soldier s in Soldiers)
                {
                    if (!s.Alive || s.Riding >= 0) continue;
                    double dx = s.X - v.X, dy = s.Y - v.Y, along = dx * v.ForwardX + dy * v.ForwardY;
                    if (along > 0.0 && along < 70.0 && Math.Abs(-dx * v.ForwardY + dy * v.ForwardX) < 2.5) { pilot.Mind.Reason = "espera pista"; return; }
                }
            }
            double drift = -(v.X - v.HomeX) * Math.Sin(v.HomeHeading) + (v.Y - v.HomeY) * Math.Cos(v.HomeHeading);
            n.Drive = 1.0;
            n.Turn = Math.Max(-1.0, Math.Min(1.0, (off - drift * 0.05) * 3.0));
            n.AimSlope = 0.2;
            v.TripReverseUntil = Tick;
            pilot.Mind.Reason = "despega";
        }

        /// <summary>A mano, despacio, de vuelta a su sitio.</summary>
        private void PushBack(Vehicle v, double off)
        {
            const double dt = 1.0 / TicksPerSecond;
            double dx = v.HomeX - v.X, dy = v.HomeY - v.Y, d = Math.Sqrt(dx * dx + dy * dy), step = Math.Min(d, 2.0 * dt), x = d < 0.01 ? v.X : v.X + dx / d * step, y = d < 0.01 ? v.Y : v.Y + dy / d * step;
            double heading = Wrap(v.Heading + Math.Max(-0.5 * dt, Math.Min(0.5 * dt, off)));
            if (Vehicle.Blocked(World, x, y, heading, v.Model) || HitsSomeoneOnFoot(v, x, y, heading)) return;
            v.X = x;
            v.Y = y;
            v.Heading = heading;
        }
    }
}
