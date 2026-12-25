using System;

namespace Frente.Core
{
    /// <summary>
    /// Cañón de posición: no se mueve de su sitio y es de quien tenga su bandera. Lo sirven dos, apuntador y cargador; con
    /// cargador dispara antes. La IA tira a lo que ven los suyos, si la trayectoria está limpia y no hay nadie propio cerca.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Entre dos disparos del cañón de posición, sin cargador y con él.</summary>
        public const int GunAloneTicks = 7 * TicksPerSecond, GunCrewTicks = 9 * TicksPerSecond / 2;
        /// <summary>Boca del cañón de posición sobre el suelo, y lo que asoma por delante del eje.</summary>
        public const double GunMouth = 1.25, GunBarrel = 1.9;
        /// <summary>Lo que la IA se toma de más entre disparo y disparo para corregir. Sin esto, el castillo decidía la batalla solo.</summary>
        private const int GunThinkTicks = 8 * TicksPerSecond;
        private const int GunIdleTicks = 45 * TicksPerSecond;
        private const double GunNear = 25.0, GunFar = 900.0, GunSafety = 16.0, GunCrewReach = 90.0;

        public static double MouthHeight(VehicleModel m) { return m.Fixed ? GunMouth : 1.75; }

        /// <summary>Pasos que tarda en volver a estar cargado.</summary>
        public static int ReloadOf(Vehicle v)
        {
            return !v.Model.Fixed ? ShellTicks : v.Seats[1] >= 0 ? GunCrewTicks : GunAloneTicks;
        }

        /// <summary>El escudo solo cubre por delante; por los lados y por detrás, los sirvientes están al descubierto.</summary>
        private static bool Shielded(Vehicle v, double ux, double uy)
        {
            return ux * Math.Cos(v.Turret) + uy * Math.Sin(v.Turret) < -0.6;
        }

        private void UpdateGuns()
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (!v.Model.Fixed) continue;
                if (v.Flag >= 0 && v.Side != World.Sectors[v.Flag].Owner) HandOver(v, World.Sectors[v.Flag].Owner);
                if (v.Side < 0 || v.Wrecked) continue;
                if (v.Trip == TripBoarding) BoardTank(v);
                else if (v.Trip == TripDriving) ServeGun(v);
                else if ((Tick + v.Id) % (2 * TicksPerSecond) == 0 && v.FreeSeats() == v.Seats.Length) CrewGun(v);
            }
        }

        /// <summary>Ha cambiado la bandera: quien lo servía lo deja, y desde ahora es de los otros.</summary>
        private void HandOver(Vehicle v, int side)
        {
            if (v.Trip != NoTrip) EndTrip(v);
            for (int i = 0; i < v.Seats.Length; i++) if (v.Seats[i] >= 0) Vacate(Soldiers[v.Seats[i]]);
            v.Side = side;
            v.UsedTick = Tick;
            v.AimTick = -1;
            if (side >= 0) Events.Add(new GameEvent(Tick, GameEvent.GunTaken, v.Id, side, v.X, v.Y));
        }

        private void CrewGun(Vehicle v)
        {
            if (HumanOn(v.Side) && Tick - v.UsedTick < 20 * TicksPerSecond) return;
            for (int seat = 0; seat < v.Seats.Length; seat++)
            {
                Soldier best = null;
                double nearest = GunCrewReach;
                foreach (Soldier s in Soldiers)
                {
                    if (!s.Alive || s.Side != v.Side || s.ControllerId != Soldier.AiController || s.Riding >= 0 || s.Surrendered || s.Suppression > 0.2 || Planted(s)
                        || s.Role == Role.Leader || s.Kind == Arsenal.Medic || s.Kind == Arsenal.Heavy) continue;
                    double d = Distance(s.X, s.Y, v.X, v.Y);
                    Squad q = SquadOf(s);
                    if (d >= nearest || q.TruckPhase != NoTransport || q.Following || q.Holding || Array.IndexOf(v.Booked, s.Id) >= 0 || TripOf(s) != null || Threatened(s)) continue;
                    nearest = d;
                    best = s;
                }
                if (best == null) break;
                v.Booked[seat] = best.Id;
            }
            if (v.Booked[0] < 0) return;
            v.Trip = TripBoarding;
            v.TripTick = Tick;
        }

        private void ServeGun(Vehicle v)
        {
            Soldier gunner = v.Driver >= 0 ? Soldiers[v.Driver] : null;
            Soldier mate = v.Seats[1] >= 0 && Soldiers[v.Seats[1]].ControllerId == Soldier.AiController ? Soldiers[v.Seats[1]] : null;
            if (gunner == null || gunner.ControllerId != Soldier.AiController || gunner.Id != v.Booked[0])
            {
                // Cae el apuntador: el cargador baja y el siguiente que pase lo vuelve a servir.
                if (gunner == null && mate != null) mate.Intent.Use = true;
                Unbook(v);
                return;
            }
            gunner.Intent.Stop();
            if (mate != null)
            {
                mate.Intent.Stop();
                mate.Intent.LookX = Math.Cos(v.Turret);
                mate.Intent.LookY = Math.Sin(v.Turret);
                mate.Mind.Reason = "carga " + v.Model.Name;
            }
            if (Overrun(gunner, v))
            {
                // Los tiene encima: se deja el cañón y se coge el fusil.
                gunner.Intent.Use = true;
                if (mate != null) mate.Intent.Use = true;
                Unbook(v);
                return;
            }
            if ((Tick + v.Id) % TicksPerSecond == 0 && v.Shells > 0) FindMark(v, gunner);
            if (v.AimTick < 0 || Tick - v.AimTick > 6 * TicksPerSecond)
            {
                double a = v.Heading + Math.Sin(Tick * 0.004 + v.Id) * 0.8;
                gunner.Intent.LookX = Math.Cos(a);
                gunner.Intent.LookY = Math.Sin(a);
                gunner.Mind.Reason = "vigila desde " + v.Model.Name;
                return;
            }
            // Cada disparo corrige un poco: ni clava el primero ni repite el fallo.
            double wide = (1.0 + Distance(v.AimX, v.AimY, v.X, v.Y) * 0.012) * AiError(gunner), turn = v.NextShellTick * 0.7 + v.Id;
            double dx = v.AimX + Math.Cos(turn) * wide - v.X, dy = v.AimY + Math.Sin(turn) * wide - v.Y, d = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
            gunner.Intent.LookX = dx / d;
            gunner.Intent.LookY = dy / d;
            gunner.Intent.HasAimSlope = true;
            gunner.Intent.AimSlope = Ballistic(d, World.Ground(v.AimX, v.AimY) + 0.4 - World.Ground(v.X, v.Y) - GunMouth, v.Model.ShellSpeed, 9.81);
            gunner.Mind.Reason = "dispara " + v.Model.Name;
            gunner.Intent.Fire = Tick >= v.NextShellTick + GunThinkTicks && Math.Abs(Wrap(Math.Atan2(dy, dx) - v.Turret)) < 0.004 && Math.Abs(v.GunSlope - gunner.Intent.AimSlope) < 0.004 && !OursNear(v.Side, v.AimX, v.AimY);
        }

        private static bool Overrun(Soldier s, Vehicle v)
        {
            for (int e = 0; e < s.Knowledge.Tick.Length; e++)
                if (s.Knowledge.Visible[e] && Distance(s.Knowledge.X[e], s.Knowledge.Y[e], v.X, v.Y) < 18.0) return true;
            return false;
        }

        private bool OursNear(int side, double x, double y)
        {
            foreach (Soldier s in Soldiers) if (s.Alive && s.Side == side && Math.Abs(s.X - x) < GunSafety && Distance(s.X, s.Y, x, y) < GunSafety) return true;
            return false;
        }

        /// <summary>
        /// Busca a qué tirar: donde más enemigos ve ahora cualquiera de los suyos, con el aviso ya dado, o un vehículo ocupado
        /// que ve él mismo. Solo cuenta si el proyectil llega.
        /// </summary>
        private void FindMark(Vehicle v, Soldier gunner)
        {
            Vehicle prey = Spotted(gunner, 400.0, false);
            if (prey != null && Distance(prey.X, prey.Y, v.X, v.Y) > GunNear && !OursNear(v.Side, prey.X, prey.Y) && ShellArrives(v, prey.X, prey.Y))
            {
                Mark(v, prey.X, prey.Y);
                return;
            }
            double limit = 1e9;
            // Los mejores, uno a uno, hasta dar con el primero al que llega.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                double best = 0.0, bx = 0.0, by = 0.0;
                foreach (Soldier f in Soldiers)
                {
                    if (!f.Alive || f.Side != v.Side) continue;
                    Knowledge know = f.Knowledge;
                    for (int e = 0; e < know.Tick.Length; e++)
                    {
                        if (!know.Visible[e] || Tick - know.SeenSince[e] < BotBrain.ReportDelayTicks) continue;
                        double d = Distance(know.X[e], know.Y[e], v.X, v.Y);
                        if (d < GunNear || d > GunFar) continue;
                        double worth = 1.0 - d / 4000.0 + e * 1e-6;
                        for (int o = 0; o < know.Tick.Length; o++)
                            if (o != e && know.Visible[o] && Distance(know.X[e], know.Y[e], know.X[o], know.Y[o]) < 7.0) worth += 0.6;
                        if (worth <= best || worth >= limit) continue;
                        best = worth;
                        bx = know.X[e];
                        by = know.Y[e];
                    }
                }
                if (best <= 0.0) return;
                limit = best;
                if (OursNear(v.Side, bx, by) || !ShellArrives(v, bx, by)) continue;
                Mark(v, bx, by);
                return;
            }
        }

        private void Mark(Vehicle v, double x, double y)
        {
            v.AimX = x;
            v.AimY = y;
            v.AimTick = Tick;
        }

        /// <summary>Sigue la trayectoria del disparo: verdadero si no da antes en el terreno ni en una pared.</summary>
        public bool ShellArrives(Vehicle v, double x, double y)
        {
            double d = Distance(x, y, v.X, v.Y), ux = (x - v.X) / d, uy = (y - v.Y) / d, z = World.Ground(v.X, v.Y) + MouthHeight(v.Model);
            double slope = Ballistic(d, World.Ground(x, y) + 0.5 - z, v.Model.ShellSpeed, 9.81);
            if (slope < v.Model.GunLow || slope > v.Model.GunHigh) return false;
            for (double t = GunBarrel; t < d - 3.0; t += 1.0)
            {
                double px = v.X + ux * t, py = v.Y + uy * t, s = t / v.Model.ShellSpeed, above = z + slope * t - 4.905 * s * s - World.Ground(px, py);
                if (above <= 0.0 || above < 30.0 && World.SolidAt(px, py, above)) return false;
            }
            return true;
        }
    }
}
