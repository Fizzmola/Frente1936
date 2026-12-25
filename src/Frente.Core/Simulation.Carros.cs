using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>
    /// Combate de vehículos: daño y chatarra, armas del tanque y del avión, zonas de salida, y cómo la IA lleva su
    /// tanque y se defiende del ajeno. Reglas de juego; ninguna cifra pretende ser la de un vehículo real.
    /// </summary>
    public sealed partial class Simulation
    {
        public const double GunReach = 260.0;
        private const int ShellTicks = 4 * TicksPerSecond, BombTicks = 12;
        /// <summary>Lo que gira la torre por segundo, y hasta dónde sube y baja el cañón.</summary>
        public const double TurretRate = 0.9, GunHigh = 0.42, GunLow = -0.17;
        /// <summary>A esta distancia de su sitio se repara y se rearma.</summary>
        public const double DepotReach = 60.0;
        /// <summary>En su zona de salida nadie le hace daño, salvo que haya disparado hace menos de esto.</summary>
        public const int ShelterTicks = 5 * TicksPerSecond;

        // ---- daño ----

        private void Hurt(Vehicle v, double damage, int by)
        {
            if (damage <= 0.0 || v.Wrecked) return;
            if (by >= 0 && Soldiers[by].Side != v.Side && World.SafeZones.Length > 0 && World.SafeZoneAt(v.X, v.Y, v.Side) != null
                && Tick - Math.Max(v.NextShellTick - ShellTicks, v.NextGunTick) > ShelterTicks) return;
            v.Health -= damage;
            v.HurtTick = Tick;
            if (v.Health <= 0.0) Wreck(v, by);
        }

        private void Wreck(Vehicle v, int by)
        {
            v.Health = 0.0;
            v.WreckedTick = Tick;
            v.Speed = v.Steer = 0.0;
            v.Lift = v.Pitch = v.Roll = v.Throttle = 0.0;
            if (v.Trip != NoTrip) EndTrip(v);
            foreach (int id in v.Seats)
            {
                if (id < 0) continue;
                // El Apoyo que iba en la caja no sale de esta: todos caen con el vehículo.
                Soldiers[id].PendingDamage += 1000.0;
                Soldiers[id].PendingFrom = by >= 0 ? by : id;
            }
            Metrics.VehiclesDestroyed++;
            Events.Add(new GameEvent(Tick, GameEvent.VehicleDestroyed, v.Id, by, v.X, v.Y));
            Burst(new Grenade { Kind = BlastKind.Wreck, Owner = by, Side = by >= 0 ? Soldiers[by].Side : v.Side, X = v.X, Y = v.Y });
        }

        /// <summary>La chatarra vuelve entera a su sitio al rato, y en su sitio se repara y se rearma.</summary>
        private void MaintainVehicles()
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Wrecked)
                {
                    if (Tick - v.WreckedTick < v.Model.RestoreSeconds * TicksPerSecond) continue;
                    double x = v.HomeX, y = v.HomeY, heading = v.HomeHeading;
                    if (!v.Model.Armed && FreeTrips(v)) HomeOf(v, out x, out y, out heading);
                    if (!RoomFor(v, x, y, heading)) continue;
                    ReturnHome(v, x, y, heading);
                    continue;
                }
                if (Tick % TicksPerSecond != 0) continue;
                if (v.Model.Armed && !v.Model.Fixed && v.FreeSeats() == v.Seats.Length && v.Trip == NoTrip && !v.Flying && Tick - v.UsedTick > RecallTicks && Distance(v.X, v.Y, v.HomeX, v.HomeY) > 6.0)
                {
                    bool near = false;
                    foreach (Soldier s in Soldiers) near |= s.Alive && Distance(s.X, s.Y, v.X, v.Y) < 45.0;
                    if (!near && RoomFor(v, v.HomeX, v.HomeY, v.HomeHeading)) ReturnHome(v, v.HomeX, v.HomeY, v.HomeHeading);
                }
                if (v.FreeSeats() < v.Seats.Length) v.UsedTick = Tick;
                if (v.Flying || Math.Abs(v.Speed) > 3.0 || Tick - v.HurtTick < 6 * TicksPerSecond || !AtDepot(v)) continue;
                v.Health = Math.Min(v.Model.MaxHealth, v.Health + v.Model.MaxHealth * 0.05);
                if (v.Shells < v.Model.MaxShells && Tick % ((v.Model.Fixed ? 12 : 3) * TicksPerSecond) == 0) v.Shells++;
                v.Belt = Math.Min(v.Model.MaxBelt, v.Belt + 80);
            }
        }

        public bool AtDepot(Vehicle v)
        {
            return Distance(v.X, v.Y, v.HomeX, v.HomeY) < DepotReach || World.SafeZones.Length > 0 && World.SafeZoneAt(v.X, v.Y, v.Side) != null;
        }

        private void ReturnHome(Vehicle v, double x, double y, double heading)
        {
            World.SetParked(v, false);
            v.X = x;
            v.Y = y;
            v.Heading = heading;
            v.Speed = v.Steer = 0.0;
            v.UsedTick = Tick;
            v.TripStuck = v.TripRetries = v.TripReverseUntil = 0;
            v.Restore();
        }

        // ---- zonas de salida ----

        /// <summary>A salvo en su zona de salida: dentro y sin haber disparado hace poco.</summary>
        public bool Sheltered(Soldier s)
        {
            return World.SafeZones.Length > 0 && Tick - s.LastShotTick > ShelterTicks && World.SafeZoneAt(s.X, s.Y, s.Side) != null;
        }

        /// <summary>A pie no se entra en la zona del otro bando: se bordea.</summary>
        private void KeepOut(Soldier s, double startX, double startY)
        {
            double[] z = World.SafeZoneAt(s.X, s.Y, 1 - s.Side);
            if (z == null) return;
            double before = Distance(startX, startY, z[0], z[1]), now = Distance(s.X, s.Y, z[0], z[1]);
            if (now >= before) return;
            double keep = Math.Min(z[2], before), x = now < 0.01 ? startX : z[0] + (s.X - z[0]) / now * keep, y = now < 0.01 ? startY : z[1] + (s.Y - z[1]) / now * keep;
            bool free = !Collides(x, y);
            s.X = free ? x : startX;
            s.Y = free ? y : startY;
        }

        /// <summary>Un vehículo en tierra puede estar ahí: no es la zona de salida del otro bando, o al menos no se mete más.</summary>
        private bool EntersZone(Vehicle v, double x, double y)
        {
            if (World.SafeZones.Length == 0) return true;
            double[] z = World.SafeZoneAt(x, y, 1 - v.Side);
            return z == null || Distance(x, y, z[0], z[1]) >= Distance(v.X, v.Y, z[0], z[1]);
        }

        // ---- árboles y atropellos ----

        /// <summary>Lista propia: si el golpe revienta el vehículo, la explosión busca árboles a su vez.</summary>
        private readonly List<int> inWay = new List<int>();

        /// <summary>Un tronco para a un vehículo ligero; uno pesado lo tumba. A la IA que va por su camino no le estorban.</summary>
        private bool TreeStops(Vehicle v, double x, double y, double heading)
        {
            if (World.Trees.Length == 0 || v.Trip == TripDriving && !v.Model.Tracked) return false;
            VehicleModel m = v.Model;
            World.TreesNear(x, y, m.Length / 2.0 + m.Width / 2.0 + 0.8, inWay);
            bool stops = false;
            foreach (int i in inWay)
            {
                double tx = World.Trees[i][0], ty = World.Trees[i][1], trunk = World.Trunk(World.Trees[i][2]), d = v.DistanceTo(x, y, heading, tx, ty);
                if (d > trunk || d >= v.DistanceTo(v.X, v.Y, v.Heading, tx, ty) - 1e-6 && d > 0.0) continue;
                double speed = Math.Abs(v.Speed), way = v.Speed >= 0.0 ? 0.0 : Math.PI;
                if (m.Tracked || m.Heavy && speed > 3.0 || m.Engine && World.Trees[i][2] < 1.3 && speed > 4.0)
                {
                    Fell(i, Wrap(heading + way + (i % 7 - 3) * 0.08));
                    v.Speed *= m.Tracked ? 0.85 : 0.45;
                    if (!m.Tracked) Hurt(v, 12.0, v.Driver);
                    continue;
                }
                stops = true;
                if (speed > 6.0 && m.Engine) Hurt(v, speed * 3.0, v.Driver);
            }
            return stops;
        }

        /// <summary>Embiste lo que tiene delante. Devuelve si algo ha cedido.</summary>
        private bool Ram(Vehicle v, double speed)
        {
            double ahead = v.Model.Length / 2.0 * Math.Sign(speed);
            return SmashLoose(v.X + v.ForwardX * ahead, v.Y + v.ForwardY * ahead, v.Model.Width / 2.0 + 0.5, 700.0, v.Driver);
        }

        /// <summary>El tanque no se para por un enemigo a pie: lo arrolla.</summary>
        private void Crush(Vehicle v)
        {
            if (Math.Abs(v.Speed) < 1.5) return;
            foreach (Soldier s in Soldiers)
            {
                if (!s.Alive || s.Riding >= 0 || s.Side == v.Side || v.Driver < 0 || DistanceSquared(s.X, s.Y, v.X, v.Y) > 12.0 || v.DistanceTo(s.X, s.Y) > 0.15) continue;
                s.PendingDamage += 200.0;
                s.PendingFrom = v.Driver;
            }
        }

        // ---- armas de a bordo ----

        /// <summary>Lo que hace con sus armas quien va dentro de un tanque o un avión.</summary>
        private void Man(Soldier s, Vehicle v)
        {
            if (v.Wrecked) return;
            Intent intent = s.Intent;
            double slope = intent.HasAimSlope ? intent.AimSlope : 0.0;
            if (v.Model.Flies)
            {
                if (s.Seat != 0) return;
                double tilt = Math.Tan(v.Pitch);
                if (intent.Fire && v.Belt > 0 && Tick >= v.NextGunTick && v.Speed > 1.0)
                {
                    v.NextGunTick = Tick + 2;
                    v.Belt = Math.Max(0, v.Belt - 2);
                    double z = World.Ground(v.X, v.Y) + v.Lift + 1.6;
                    Strafe(s, v, v.X + v.ForwardX * 3.0, v.Y + v.ForwardY * 3.0, z, v.ForwardX, v.ForwardY, tilt, 0.008, 45.0, 75.0, 380.0);
                }
                // Apuntar suelta una bomba: hay que ir en el aire.
                if (intent.Aim && v.Lift > 8.0 && v.Shells > 0 && Tick >= v.NextShellTick)
                {
                    v.NextShellTick = Tick + BombTicks;
                    v.Shells--;
                    double z = World.Ground(v.X, v.Y) + v.Lift - 0.3;
                    Launch(BlastKind.Bomb, s, v.Id, v.X, v.Y, z, v.ForwardX, v.ForwardY, tilt, v.Speed);
                    Events.Add(new GameEvent(Tick, GameEvent.BombDropped, s.Id, v.Id, v.X, v.Y));
                }
                return;
            }
            double ux = Math.Cos(v.Turret), uy = Math.Sin(v.Turret), ground = World.Ground(v.X, v.Y);
            if (s.Seat == 0)
            {
                if (intent.Fire && v.Shells > 0 && Tick >= v.NextShellTick)
                {
                    v.NextShellTick = Tick + ReloadOf(v);
                    v.Shells--;
                    s.LastShotTick = Tick;
                    double e = rng.NextCentered() * ((v.Model.Fixed ? 0.0015 : 0.004) + 0.012 * Math.Min(1.0, Math.Abs(v.Speed) / 3.0));
                    double dx = ux - uy * e, dy = uy + ux * e, n = Math.Sqrt(dx * dx + dy * dy);
                    // La boca del cañón, o pegada al casco si hay un muro delante.
                    double ahead = Math.Max(0.4, Math.Min(2.4, World.Reach(v.X, v.Y, ux, uy, 2.6) - 0.3));
                    Launch(BlastKind.Cannon, s, v.Id, v.X + ux * ahead, v.Y + uy * ahead, ground + MouthHeight(v.Model) + v.GunSlope * ahead, dx / n, dy / n, v.GunSlope, v.Model.ShellSpeed);
                    perception.Hear(s, Soldiers, Tick);
                    Metrics.Shots++;
                    Events.Add(new GameEvent(Tick, GameEvent.CannonFired, s.Id, v.Id, v.X + ux * 2.4, v.Y + uy * 2.4));
                }
                if (intent.Aim && !v.Model.Fixed && Tick >= v.NextGunTick)
                {
                    v.NextGunTick = Tick + 2;
                    s.LastShotTick = Tick;
                    Strafe(s, v, v.X + ux * 1.4, v.Y + uy * 1.4, ground + 1.7, ux, uy, v.GunSlope, 0.014, 30.0, 55.0, 170.0);
                }
                return;
            }
            if (v.Model.Fixed) return;
            // El ayudante lleva la del casco: hacia donde mira, sin salirse de lo que ve por delante.
            if (!intent.Fire || Tick < s.NextShotTick) return;
            if (s.LookX * v.ForwardX + s.LookY * v.ForwardY < 0.5) return;
            s.NextShotTick = Tick + 2;
            s.LastShotTick = Tick;
            Strafe(s, v, v.X + v.ForwardX * 1.6, v.Y + v.ForwardY * 1.6, ground + 1.2, s.LookX, s.LookY, slope, 0.016, 30.0, 55.0, 150.0);
        }

        /// <summary>Bala de una ametralladora de a bordo: una recta en el aire que para en lo primero que toca.</summary>
        private void Strafe(Soldier s, Vehicle from, double x, double y, double z, double ux, double uy, double slope, double spread, double least, double most, double range)
        {
            double e = rng.NextCentered() * spread;
            slope += rng.NextCentered() * spread * 0.6;
            if (s.ControllerId == Soldier.AiController) e *= 1.0 + AiError(s);
            double dx = ux - uy * e, dy = uy + ux * e, n = Math.Sqrt(dx * dx + dy * dy);
            ux = dx / n;
            uy = dy / n;
            double reach = range;
            for (double d = 0.5; d < range; d += 0.5)
            {
                double px = x + ux * d, py = y + uy * d;
                if (px < 0.5 || py < 0.5 || px > World.Width - 0.5 || py > World.Height - 0.5) { reach = d; break; }
                double above = z + slope * d - World.Ground(px, py);
                if (above > 0.0 && (above > 40.0 || !World.SolidAt(px, py, above))) continue;
                reach = d;
                break;
            }
            Vehicle struck = null;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v == from || v.Side == s.Side || v.Wrecked) continue;
                double d = v.Enter(x, y, ux, uy, reach, 0.0);
                if (d < 0.0 || !AtHeight(v, z + slope * d)) continue;
                reach = d;
                struck = v;
            }
            Soldier victim = null;
            foreach (Soldier t in Soldiers)
            {
                if (t.Side == s.Side || !t.Alive || t.Enclosed) continue;
                double tx = t.X - x, ty = t.Y - y, along = tx * ux + ty * uy;
                if (along < 0.0 || along > reach + 0.3) continue;
                double across = Math.Abs(tx * uy - ty * ux);
                if (across > 3.0) continue;
                double feet = Feet(t), height = z + slope * along;
                if (height < feet - 2.0 || height > feet + 4.0) continue;
                t.Suppression = Math.Min(1.0, t.Suppression + 0.16);
                if (across > 0.42 || height < feet - 0.2 || height > feet + BodyHeight(t.Crouched, t.Prone) + 0.2 || along > reach) continue;
                reach = along;
                victim = t;
            }
            Metrics.Shots++;
            if (Tick % 6 < 2) perception.Hear(s, Soldiers, Tick);
            Events.Add(new GameEvent(Tick, GameEvent.VehicleGun, s.Id, from.Id, x + ux * reach, y + uy * reach));
            double damage = least + rng.NextDouble() * (most - least);
            if (victim != null)
            {
                Metrics.Hits++;
                victim.PendingDamage += damage;
                victim.PendingFrom = s.Id;
                Events.Add(new GameEvent(Tick, GameEvent.Hit, victim.Id, s.Id, victim.X, victim.Y));
            }
            else if (struck != null && !struck.Model.Armoured) Hurt(struck, damage * 0.35, s.Id);
        }

        private bool AtHeight(Vehicle v, double height)
        {
            double low = World.Ground(v.X, v.Y) + v.Lift - 0.3;
            return height >= low && height <= low + v.Model.Height + 0.6;
        }

        /// <summary>Primer vehículo enemigo que para esta bala de a pie, o null. La IA no apunta a una altura.</summary>
        private Vehicle InTheWay(Soldier s, double ux, double uy, double limit, out double at)
        {
            Vehicle best = null;
            at = limit;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Side == s.Side || v.Wrecked || !v.Model.Armed && v.FreeSeats() == v.Seats.Length) continue;
                if (v.Flying && (s.ControllerId == Soldier.AiController ? s.AimVehicle != v.Id : !s.Intent.HasAimSlope)) continue;
                double d = v.Enter(s.X, s.Y, ux, uy, at, v.Model.Flies ? 0.8 : 0.0);
                if (d < 0.0 || d >= at) continue;
                if ((s.ControllerId != Soldier.AiController || v.Flying) && s.Intent.HasAimSlope && !AtHeight(v, Eyes(s) + s.Intent.AimSlope * d)) continue;
                if (!v.Flying && !World.LineOfSight(s.X, s.Y, s.X + ux * d, s.Y + uy * d)) continue;
                best = v;
                at = d;
            }
            return best;
        }

        private void HitVehicle(Soldier s, Weapon weapon, Vehicle v, double damage)
        {
            if (weapon.AntiTank)
            {
                double facing = s.LookX * v.ForwardX + s.LookY * v.ForwardY;
                Hurt(v, v.Model.Armoured ? (facing > 0.6 ? 190.0 : 120.0) : 160.0, s.Id);
            }
            else if (!v.Model.Armoured) Hurt(v, damage * (v.Model.Flies ? 0.35 : 0.22), s.Id);
            else return;
            Events.Add(new GameEvent(Tick, GameEvent.VehicleHit, v.Id, s.Id, v.X, v.Y));
        }

        /// <summary>
        /// Punto que hay bajo la mira desde una altura: el primer vehículo enemigo, muro o suelo. Lo usa la vista de a
        /// bordo para llevar el arma a lo que se ve. Devuelve la distancia en planta.
        /// </summary>
        public double SightReach(int side, double x, double y, double z, double ux, double uy, double slope, double range)
        {
            double reach = range;
            for (double d = 1.0; d < range; d += 1.0)
            {
                double px = x + ux * d, py = y + uy * d;
                if (px < 0.5 || py < 0.5 || px > World.Width - 0.5 || py > World.Height - 0.5) return d;
                double above = z + slope * d - World.Ground(px, py);
                if (above > 0.0 && (above > 40.0 || !World.SolidAt(px, py, above))) continue;
                reach = d;
                break;
            }
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Side == side || v.Wrecked) continue;
                double d = v.Enter(x, y, ux, uy, reach, 0.0);
                if (d >= 0.0 && AtHeight(v, z + slope * d)) reach = d;
            }
            return reach;
        }

        /// <summary>Pendiente con la que un proyectil de esa velocidad llega a un punto.</summary>
        public static double Ballistic(double distance, double rise, double speed, double gravity)
        {
            return (rise + 0.5 * gravity * distance * distance / (speed * speed)) / Math.Max(0.5, distance);
        }

        // ---- elegir vehículo al desplegar ----

        /// <summary>
        /// Mete al soldado del jugador en un vehículo de su bando, al volante si está libre. Devuelve "" o por qué no.
        /// </summary>
        public string TakeVehicle(int controllerId, int soldierId, int vehicleId)
        {
            Soldier s = Soldiers[soldierId];
            if (controllerId == Soldier.AiController || s.ControllerId != controllerId || !s.Alive) return "no controlas a ese soldado";
            if (vehicleId < 0 || vehicleId >= World.Vehicles.Length) return "ese vehículo no existe";
            string why = VehicleFor(s.Side, vehicleId);
            if (why.Length > 0) return why;
            Vehicle v = World.Vehicles[vehicleId];
            // Si la IA iba hacia él, se lo cede.
            if (v.Trip != NoTrip) EndTrip(v);
            if (s.Riding >= 0) Vacate(s);
            Undeploy(s);
            s.JumpTick = -1000;
            s.ChuteZ = 0.0;
            s.ReloadUntil = 0;
            Mount(s, v);
            s.LookX = v.ForwardX;
            s.LookY = v.ForwardY;
            v.UsedTick = Tick;
            return "";
        }

        /// <summary>Por qué ese bando no puede salir en ese vehículo; "" si puede.</summary>
        public string VehicleFor(int side, int vehicleId)
        {
            Vehicle v = World.Vehicles[vehicleId];
            if (v.Side != side) return "es del otro bando";
            if (v.Wrecked) return "vuelve en " + Math.Max(1, (v.WreckedTick + v.Model.RestoreSeconds * TicksPerSecond - Tick + TicksPerSecond - 1) / TicksPerSecond) + " s";
            if (v.FreeSeats() < v.Seats.Length) return "ocupado";
            if (v.Flying || Math.Abs(v.Speed) > 0.5) return "en marcha";
            foreach (Soldier s in Soldiers)
                if (s.Alive && s.Side != side && Distance(s.X, s.Y, v.X, v.Y) < 40.0) return "enemigos cerca";
            return "";
        }

        // ---- la IA y los vehículos de combate ----

        /// <summary>Vehículo enemigo que este soldado ve: ocupado, a esa distancia y sin nada en medio.</summary>
        private Vehicle Spotted(Soldier s, double range, bool flying)
        {
            Vehicle best = null;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Side == s.Side || v.Wrecked || v.Flying != flying || v.FreeSeats() == v.Seats.Length) continue;
                double d = Distance(s.X, s.Y, v.X, v.Y);
                if (d >= range || !flying && !World.LineOfSight(s.X, s.Y, v.X, v.Y)) continue;
                if (World.SafeZones.Length > 0 && World.SafeZoneAt(v.X, v.Y, v.Side) != null) continue;
                range = d;
                best = v;
            }
            return best;
        }

        /// <summary>
        /// Tras decidir, el bot que tiene un vehículo enemigo a la vista hace lo que puede: el ingeniero le lanza un cohete
        /// y los demás disparan al avión que pasa bajo. Contra un tanque, un fusil no sirve y se sigue con lo suyo.
        /// </summary>
        private void FightVehicles(Soldier s)
        {
            if (s.Surrendered || s.Riding >= 0) { s.AimVehicle = -1; return; }
            bool rockets = s.HasSidearm && s.Secondary.Rocket && (s.Slot == 1 ? s.Rounds : s.OtherRounds) + s.Rockets > 0;
            Vehicle target = rockets ? Spotted(s, 75.0, false) : null;
            if (target != null && target.DistanceTo(s.X, s.Y) < 7.0) target = null;
            if (target == null && !(s.Weapon.Rocket || s.Weapon.Special) && !(s.Mind.Target >= 0 && s.Knowledge.Visible[s.Mind.Target])) target = Spotted(s, 140.0, true);
            Intent intent = s.Intent;
            if (target == null)
            {
                if (s.AimVehicle >= 0) { intent.HasAimSlope = false; s.AimVehicle = -1; }
                if (s.HasSidearm && s.Secondary.Rocket && s.Slot == 1 && Tick - s.SwitchTick > 2 * TicksPerSecond) intent.SwitchWeapon = true;
                return;
            }
            s.AimVehicle = target.Id;
            double dx = target.X - s.X, dy = target.Y - s.Y, d = Math.Sqrt(dx * dx + dy * dy), speed = target.Flying ? 400.0 : RocketSpeed;
            // Tira por delante de lo que se mueve.
            double time = d / speed;
            dx += target.ForwardX * target.Speed * time;
            dy += target.ForwardY * target.Speed * time;
            d = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
            intent.MoveX = intent.MoveY = 0.0;
            intent.Run = false;
            intent.LookX = dx / d;
            intent.LookY = dy / d;
            intent.Aim = true;
            intent.Bandage = false;
            intent.HasAimSlope = true;
            double rise = World.Ground(target.X, target.Y) + target.Lift + target.Model.Height * 0.5 - Eyes(s);
            bool aligned = s.LookX * intent.LookX + s.LookY * intent.LookY > 0.998;
            if (target.Flying)
            {
                intent.AimSlope = rise / d;
                intent.Fire = aligned;
                s.Mind.Reason = "dispara al avión";
                return;
            }
            intent.AimSlope = Ballistic(d, rise, RocketSpeed, 4.0);
            intent.Crouch = false;
            if (s.Slot == 0) intent.SwitchWeapon = Tick - s.SwitchTick > TicksPerSecond;
            intent.Fire = s.Slot == 1 && aligned && s.Steady > 0.8 && !FriendAhead(s, dx / d, dy / d, d);
            s.Mind.Reason = "apunta el lanzacohetes " + target.Model.To;
        }

        private bool FriendAhead(Soldier s, double ux, double uy, double range)
        {
            foreach (Soldier t in Soldiers)
            {
                if (t == s || !t.Alive || t.Side != s.Side || t.Riding >= 0) continue;
                double dx = t.X - s.X, dy = t.Y - s.Y, along = dx * ux + dy * uy;
                if (along > 0.0 && along < range + 3.0 && Math.Abs(dx * uy - dy * ux) < 1.0) return true;
            }
            return false;
        }

        /// <summary>Con un jugador en el bando, su tanque lo coge la IA solo si lleva este rato sin usarlo nadie.</summary>
        public const int CrewPatience = 75 * TicksPerSecond;
        private const double CrewReach = 420.0;

        private void UpdateTanks()
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (!v.Model.Tracked && !v.Model.Flies && !v.Model.Turret || v.Wrecked) continue;
                if (v.Trip == TripBoarding) BoardTank(v);
                else if (v.Trip == TripDriving && v.Model.Flies) FlyPlane(v);
                else if (v.Trip == TripDriving) FightTank(v);
                else if (v.Trip == NoTrip && (Tick < 3 * TicksPerSecond || (Tick + v.Id) % (2 * TicksPerSecond) == 0) && v.FreeSeats() == v.Seats.Length) CrewTank(v);
            }
        }

        private bool HumanOn(int side)
        {
            if (humanSide == side) return true;
            foreach (Soldier s in Soldiers) if (s.Side == side && s.ControllerId != Soldier.AiController) return true;
            return false;
        }

        private void CrewTank(Vehicle v)
        {
            if (v.Health < v.Model.MaxHealth * 0.5 || HumanOn(v.Side) && Tick - v.UsedTick < CrewPatience) return;
            for (int seat = 0; seat < v.Seats.Length; seat++)
            {
                Soldier best = null;
                double nearest = CrewReach;
                foreach (Soldier s in Soldiers)
                {
                    if (!s.Alive || s.Side != v.Side || s.ControllerId != Soldier.AiController || s.Riding >= 0 || s.Surrendered || s.Suppression > 0.2 || Planted(s)
                        || s.Role == Role.Leader || s.Kind == Arsenal.Engineer || s.Kind == Arsenal.Medic || s.Kind == Arsenal.Heavy) continue;
                    double d = Distance(s.X, s.Y, v.X, v.Y);
                    Squad q = SquadOf(s);
                    if (d >= nearest || q.TruckPhase != NoTransport || q.Following || q.Holding || q.SectorIndex < 0 || Array.IndexOf(v.Booked, s.Id) >= 0 || TripOf(s) != null || Threatened(s)) continue;
                    nearest = d;
                    best = s;
                }
                if (best == null) break;
                v.Booked[seat] = best.Id;
            }
            if (v.Booked[0] < 0) return;
            v.Trip = TripBoarding;
            v.TripTick = Tick;
            v.TripStuck = v.TripRetries = v.TripReverseUntil = 0;
        }

        /// <summary>
        /// Los refuerzos entran por el frente y nadie vuelve a pasar por la explanada: el bot que reaparece con un tanque o un avión
        /// de su bando libre sale ya dentro, como puede hacer el jugador. Hasta dos por oleada.
        /// </summary>
        public bool DeployInTank(Soldier s)
        {
            if (s.ControllerId != Soldier.AiController || s.Role == Role.Leader || s.Kind == Arsenal.Engineer || s.Kind == Arsenal.Medic || s.Kind == Arsenal.Heavy) return false;
            foreach (Vehicle v in World.Vehicles)
            {
                if (!v.Model.Armed || v.Side != s.Side || v.Wrecked || !AtDepot(v)) continue;
                // Al cañón no se cae uno tras otro: hay un rato para quedarse con él.
                if (v.Model.Fixed && Tick - v.UsedTick < GunIdleTicks) continue;
                bool mate = !v.Model.Flies && v.Trip == TripDriving && v.TripTick == Tick && v.Booked[1] < 0 && v.FreeSeats() > 0;
                if (!mate && (v.Trip != NoTrip || v.Health < v.Model.MaxHealth * 0.9 || HumanOn(v.Side) && Tick - v.UsedTick < CrewPatience || VehicleFor(s.Side, v.Id).Length > 0)) continue;
                Mount(s, v);
                s.LookX = v.ForwardX;
                s.LookY = v.ForwardY;
                v.Booked[mate ? 1 : 0] = s.Id;
                if (mate) return true;
                v.Trip = TripDriving;
                v.TripTick = v.UsedTick = Tick;
                v.TripStuck = v.TripRetries = v.TripReverseUntil = 0;
                Metrics.RidesStarted++;
                return true;
            }
            return false;
        }

        private void BoardTank(Vehicle v)
        {
            Soldier driver = Soldiers[v.Booked[0]];
            if (!StillGoing(driver, v) || v.Driver >= 0 && v.Driver != driver.Id || Tick - v.TripTick > 180 * TicksPerSecond)
            {
                EndTrip(v);
                foreach (int id in v.Seats) if (id >= 0 && Soldiers[id].ControllerId == Soldier.AiController) Soldiers[id].Intent.Use = true;
                return;
            }
            bool ready = Approach(v, driver, 0, true);
            if (v.Booked.Length > 1 && v.Booked[1] >= 0)
            {
                Soldier mate = Soldiers[v.Booked[1]];
                if (!StillGoing(mate, v)) v.Booked[1] = -1;
                else if (!Approach(v, mate, 1, ready)) ready &= Distance(mate.X, mate.Y, v.X, v.Y) > 60.0;
            }
            if (!ready) return;
            if (v.Booked.Length > 1 && v.Booked[1] >= 0 && Soldiers[v.Booked[1]].Riding != v.Id) v.Booked[1] = -1;
            v.Trip = TripDriving;
            v.TripTick = Tick;
            Metrics.RidesStarted++;
        }

        private void FightTank(Vehicle v)
        {
            Soldier driver = v.Driver >= 0 ? Soldiers[v.Driver] : null;
            if (driver == null || driver.ControllerId != Soldier.AiController || driver.Id != v.Booked[0])
            {
                // Ha caído el conductor o lo ha cogido un jugador: el ayudante se queda dentro.
                Unbook(v);
                return;
            }
            Soldier mate = v.Seats.Length > 1 && v.Seats[1] >= 0 ? Soldiers[v.Seats[1]] : null;
            Vehicle foe = null;
            foreach (Vehicle o in World.Vehicles)
                if (o.Side != v.Side && !o.Wrecked && !o.Flying && o.FreeSeats() < o.Seats.Length && (o.Model.Engine || o.Model.Fixed) && Distance(o.X, o.Y, v.X, v.Y) < 130.0 && World.LineOfSight(v.X, v.Y, o.X, o.Y)) foe = o;
            Soldier known = Prey(v, driver) ?? (mate != null ? Prey(v, mate) : null);
            double tx = 0.0, ty = 0.0, rise = 0.0;
            bool aims = foe != null || known != null, cannon = false;
            if (foe != null)
            {
                tx = foe.X + foe.ForwardX * foe.Speed * Distance(foe.X, foe.Y, v.X, v.Y) / ShellSpeed;
                ty = foe.Y + foe.ForwardY * foe.Speed * Distance(foe.X, foe.Y, v.X, v.Y) / ShellSpeed;
                rise = World.Ground(foe.X, foe.Y) + 1.0;
                cannon = true;
            }
            else if (known != null)
            {
                tx = known.X;
                ty = known.Y;
                rise = World.Ground(tx, ty) + 0.5;
                cannon = Distance(tx, ty, v.X, v.Y) > 14.0;
            }
            driver.Intent.Stop();
            driver.Mind.Reason = "conduce " + v.Model.Name;
            if (!aims || Math.Abs(v.Speed) > 0.4 && !aims || v.Health < v.Model.MaxHealth * 0.3 || v.Shells == 0) TankRoute(v, driver);
            else
            {
                // Se para a tirar: el cañón no acierta en marcha.
                driver.Intent.Drive = v.Speed > 0.4 ? -1.0 : v.Speed < -0.4 ? 1.0 : 0.0;
                driver.Intent.Turn = 0.0;
                driver.Mind.Reason = "dispara desde " + v.Model.Name;
            }
            if (aims)
            {
                double dx = tx - v.X, dy = ty - v.Y, d = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy)), error = AiError(driver) * 0.012 * Math.Sin(Tick * 0.05 + v.Id);
                driver.Intent.LookX = (dx - dy * error) / d;
                driver.Intent.LookY = (dy + dx * error) / d;
                driver.Intent.HasAimSlope = true;
                driver.Intent.AimSlope = Ballistic(d, rise - World.Ground(v.X, v.Y) - 1.75, ShellSpeed, 9.81);
                bool aligned = Math.Abs(Wrap(Math.Atan2(dy, dx) - v.Turret)) < 0.03 && Math.Abs(v.GunSlope - driver.Intent.AimSlope) < 0.02;
                driver.Intent.Fire = aligned && cannon && !FriendAhead(driver, dx / d, dy / d, d);
                driver.Intent.Aim = aligned && (foe == null || !foe.Model.Armoured) && (Tick / 14) % 3 != 0 && !FriendAhead(driver, dx / d, dy / d, d);
            }
            else
            {
                // Sin nadie a la vista, la torre va barriendo.
                double a = v.Heading + Math.Sin(Tick * 0.012 + v.Id) * 0.9;
                driver.Intent.LookX = Math.Cos(a);
                driver.Intent.LookY = Math.Sin(a);
            }
            if (mate == null || mate.ControllerId != Soldier.AiController) return;
            mate.Intent.Stop();
            mate.Mind.Reason = "va en " + v.Model.Name;
            Soldier near = Prey(v, mate);
            double mx = v.ForwardX, my = v.ForwardY;
            if (near != null)
            {
                double d = Math.Max(1.0, Distance(near.X, near.Y, v.X, v.Y));
                mx = (near.X - v.X) / d;
                my = (near.Y - v.Y) / d;
                mate.Intent.HasAimSlope = true;
                mate.Intent.AimSlope = (World.Ground(near.X, near.Y) + 0.8 - World.Ground(v.X, v.Y) - 1.2) / d;
                mate.Intent.Fire = mate.LookX * mx + mate.LookY * my > 0.998 && (Tick / 10) % 3 != 0 && !FriendAhead(mate, mx, my, d);
            }
            mate.Intent.LookX = mx;
            mate.Intent.LookY = my;
        }

        /// <summary>El enemigo a pie más cercano que él mismo ve ahora mismo.</summary>
        private Soldier Prey(Vehicle v, Soldier s)
        {
            Soldier best = null;
            double nearest = 110.0;
            for (int e = 0; e < s.Knowledge.Tick.Length; e++)
            {
                if (!s.Knowledge.Visible[e]) continue;
                double d = Distance(s.Knowledge.X[e], s.Knowledge.Y[e], v.X, v.Y);
                if (d >= nearest) continue;
                nearest = d;
                best = Soldiers[e];
            }
            return best;
        }

        private void TankRoute(Vehicle v, Soldier driver)
        {
            Squad q = SquadOf(driver);
            Sector best = null;
            double nearest = 1e18;
            // Tocado o sin proyectiles, a su explanada, y no vuelve a salir hasta estar repuesto.
            bool home = AtDepot(v), spent = v.Health < v.Model.MaxHealth * 0.3 || v.Shells == 0;
            if (home && (v.Health < v.Model.MaxHealth * 0.9 || v.Shells < v.Model.MaxShells * 2 / 3))
            {
                driver.Intent.Drive = v.Speed > 0.4 ? -1.0 : 0.0;
                driver.Mind.Reason = "repone " + v.Model.Name;
                return;
            }
            // Si no, al objetivo más cercano que no es suyo.
            foreach (Sector s in World.Sectors)
            {
                if (!s.Active || s.Owner == v.Side) continue;
                double d = Distance(s.X, s.Y, v.X, v.Y) + (q.SectorIndex >= 0 && World.Sectors[q.SectorIndex] == s ? -150.0 : 0.0);
                if (d >= nearest) continue;
                nearest = d;
                best = s;
            }
            // Quien defiende no tiene nada que tomar: aguanta en el sector que ahora se disputa.
            if (best == null)
                foreach (Sector s in World.Sectors)
                {
                    double d = Distance(s.X, s.Y, v.X, v.Y);
                    if (!s.Active || d >= nearest) continue;
                    nearest = d;
                    best = s;
                }
            if (best == null && !spent) return;
            double goalX = spent ? v.HomeX : best.X, goalY = spent ? v.HomeY : best.Y;
            RoadField roads = RoadsFor(v.Model);
            RoadRoute cost = roads.To(goalX, goalY);
            int cell = roads.Near(World.CellAt(v.X, v.Y), cost);
            double left = Distance(v.X, v.Y, goalX, goalY), shy = spent ? 4.0 : Math.Max(14.0, best.Radius * 0.8);
            if (cell < 0 || cost[cell] == 0 || left < shy)
            {
                driver.Intent.Drive = v.Speed > 0.4 ? -1.0 : 0.0;
                driver.Mind.Reason = "aguanta con " + v.Model.Name;
                return;
            }
            Follow(v, driver, roads, cost, cell, left - shy);
            if (v.TripRetries > 8 && Tick - v.TripReverseUntil > 15 * TicksPerSecond) v.TripRetries = 0;
        }
    }
}
