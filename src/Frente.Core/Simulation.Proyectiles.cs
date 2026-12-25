using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Qué ha estallado. Es lo que lleva el suceso Explosion en B, para el dibujo y el sonido.</summary>
    public static class BlastKind
    {
        public const int Hand = -1, Mortar = 1, Rocket = 2, Cannon = 3, Bomb = 4, Wreck = 5, Mine = 6;

        // Por clase, de granada (0) a mina (6): radio de daño pleno, alcance, daño, susto.
        private static readonly double[] full = { Grenade.LethalRadius, Grenade.ShellLethalRadius, 1.8, 2.4, 6.0, 2.5, 2.0 };
        private static readonly double[] edge = { Grenade.Radius, Grenade.ShellRadius, 5.5, 8.0, 20.0, 7.0, 6.0 };
        private static readonly double[] most = { Grenade.MaxDamage, Grenade.ShellMaxDamage, 120.0, 150.0, 260.0, 90.0, 140.0 };
        private static readonly double[] scare = { Grenade.SuppressRadius, Grenade.ShellSuppressRadius, 14.0, 18.0, 40.0, 18.0, 16.0 };
        // Contra blindado, contra lo demás, contra una casa, y radio del hoyo.
        private static readonly double[] armour = { 60.0, 250.0, 380.0, 360.0, 900.0, 120.0, 700.0 };
        private static readonly double[] soft = { 110.0, 300.0, 600.0, 600.0, 1200.0, 160.0, 900.0 };
        private static readonly double[] house = { 30.0, 300.0, 520.0, 620.0, 2600.0, 260.0, 260.0 };
        private static readonly double[] hole = { 0.0, 1.7, 1.1, 1.5, 4.2, 2.0, 2.0 };

        // Contra tapias y trastos: daño, y hasta dónde llega.
        private static readonly double[] loose = { 120.0, 330.0, 480.0, 560.0, 2400.0, 320.0, 360.0 };
        private static readonly double[] sweep = { 2.2, 4.5, 3.5, 4.2, 12.0, 4.5, 4.0 };

        private static int At(int kind) { return Math.Max(0, kind); }
        public static double Full(int kind) { return full[At(kind)]; }
        public static double Edge(int kind) { return edge[At(kind)]; }
        public static double Most(int kind) { return most[At(kind)]; }
        public static double Scare(int kind) { return scare[At(kind)]; }
        public static double Against(int kind, bool armoured) { return armoured ? armour[At(kind)] : soft[At(kind)]; }
        public static double House(int kind) { return house[At(kind)]; }
        public static double Loose(int kind) { return loose[At(kind)]; }
        public static double Sweep(int kind) { return sweep[At(kind)]; }
        public static double Hole(int kind) { return hole[At(kind)]; }
    }

    /// <summary>Cohete, proyectil de cañón o bomba en vuelo. Alturas absolutas, como la cota del suelo.</summary>
    public sealed class Projectile
    {
        public int Kind, Owner, Side, Born;
        /// <summary>Vehículo que lo lanzó, al que no puede darle, o -1.</summary>
        public int From = -1;
        public double X, Y, Z, VX, VY, VZ;

        /// <summary>Lo que cae cada segundo: el cohete empuja un poco y cae menos.</summary>
        public double Gravity { get { return Kind == BlastKind.Rocket ? 4.0 : 9.81; } }

        public void Sync(StateCodec c)
        {
            Kind = c.Whole(Kind);
            Owner = c.Whole(Owner);
            Side = c.Whole(Side);
            Born = c.Whole(Born);
            From = c.Whole(From);
            X = c.Real(X);
            Y = c.Real(Y);
            Z = c.Real(Z);
            VX = c.Real(VX);
            VY = c.Real(VY);
            VZ = c.Real(VZ);
        }
    }

    /// <summary>Mina antitanque enterrada a medias. Solo la pisa un vehículo enemigo; a pie no salta.</summary>
    public sealed class Mine
    {
        public double X, Y;
        public int Side, Owner;

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            Side = c.Whole(Side);
            Owner = c.Whole(Owner);
        }
    }

    /// <summary>Todo lo que vuela y estalla: proyectiles, minas y lo que una explosión hace a casas, árboles y suelo.</summary>
    public sealed partial class Simulation
    {
        public const double RocketSpeed = 80.0, ShellSpeed = 210.0;
        public const int MinesPerLife = 3;
        /// <summary>Minas de un mismo ingeniero a la vez: al poner una más se retira la primera.</summary>
        public const int MinesPlaced = 6;

        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly List<Mine> Mines = new List<Mine>();
        private readonly List<int> trees = new List<int>();

        private void Launch(int kind, Soldier s, int from, double x, double y, double z, double ux, double uy, double slope, double speed)
        {
            double n = Math.Sqrt(1.0 + slope * slope);
            Projectiles.Add(new Projectile { Kind = kind, Owner = s.Id, Side = s.Side, Born = Tick, From = from, X = x, Y = y, Z = z, VX = ux * speed / n, VY = uy * speed / n, VZ = slope * speed / n });
        }

        /// <summary>Cohete del ingeniero, desde el hombro.</summary>
        private void FireRocket(Soldier s)
        {
            Weapon weapon = s.Weapon;
            s.NextShotTick = Tick + weapon.IntervalTicks;
            s.LastShotTick = Tick;
            s.Rounds--;
            double spread = weapon.Spread + 0.03 * (1.0 - s.Steady) + 0.05 * s.Suppression;
            if (s.ControllerId == Soldier.AiController) spread += AiError(s) * 0.02;
            double side = rng.NextCentered() * spread, up = rng.NextCentered() * spread * 0.5;
            double ux = s.LookX - s.LookY * side, uy = s.LookY + s.LookX * side, n = Math.Sqrt(ux * ux + uy * uy);
            ux /= n;
            uy /= n;
            double slope = (s.Intent.HasAimSlope ? s.Intent.AimSlope : 0.0) + up;
            // Sale medio metro por delante, si no hay un muro pegado.
            double ahead = Math.Min(0.6, World.Reach(s.X, s.Y, ux, uy, 0.6));
            Launch(BlastKind.Rocket, s, -1, s.X + ux * ahead, s.Y + uy * ahead, Eyes(s) - 0.08, ux, uy, slope, RocketSpeed);
            s.Steady = 0.0;
            Metrics.Shots++;
            perception.Hear(s, Soldiers, Tick);
            Events.Add(new GameEvent(Tick, GameEvent.RocketFired, s.Id, -1, s.X, s.Y));
        }

        private void MoveProjectiles()
        {
            const double dt = 1.0 / TicksPerSecond;
            for (int i = 0; i < Projectiles.Count; i++)
            {
                Projectile p = Projectiles[i];
                double length = Math.Sqrt(p.VX * p.VX + p.VY * p.VY + p.VZ * p.VZ) * dt;
                int steps = Math.Max(1, (int)Math.Ceiling(length / 0.5));
                bool gone = false;
                for (int k = 0; k < steps && !gone; k++)
                {
                    double x = p.X + p.VX * dt / steps, y = p.Y + p.VY * dt / steps, z = p.Z + p.VZ * dt / steps;
                    if (x < 1.0 || y < 1.0 || x > World.Width - 1.0 || y > World.Height - 1.0) { gone = true; break; }
                    double above = z - World.Ground(x, y);
                    Vehicle hit = Struck(p, x, y, z);
                    if (above > 0.0 && hit == null && !World.SolidAt(x, y, above) && !StrikesBody(p, x, y, above))
                    {
                        p.X = x;
                        p.Y = y;
                        p.Z = z;
                        continue;
                    }
                    gone = true;
                    // Estalla donde aún estaba libre: dentro del muro, la onda no llegaría a nadie.
                    Burst(new Grenade { Kind = p.Kind, Owner = p.Owner, Side = p.Side, X = p.X, Y = p.Y, High = Math.Max(0.0, above), Struck = hit, FlyX = p.VX, FlyY = p.VY });
                }
                p.VZ -= p.Gravity * dt;
                if (gone || Tick - p.Born > 20 * TicksPerSecond)
                {
                    Projectiles.RemoveAt(i);
                    i--;
                }
            }
        }

        private Vehicle Struck(Projectile p, double x, double y, double z)
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Id == p.From || Math.Abs(v.X - x) + Math.Abs(v.Y - y) > 12.0) continue;
                double low = World.Ground(v.X, v.Y) + v.Lift - 0.2;
                if (z < low || z > low + v.Model.Height + 0.4) continue;
                // El avión es más ancho que su fuselaje: también se le da en las alas.
                if (v.DistanceTo(x, y) < (v.Model.Flies ? 1.0 : 0.12)) return v;
            }
            return null;
        }

        private bool StrikesBody(Projectile p, double x, double y, double above)
        {
            if (above > 2.0) return false;
            foreach (Soldier t in Soldiers)
                if (t.Alive && t.Riding < 0 && t.Id != p.Owner && t.Side != p.Side && DistanceSquared(t.X, t.Y, x, y) < 0.16 && above < BodyHeight(t.Crouched, t.Prone) + 0.1) return true;
            return false;
        }

        /// <summary>Una explosión de cualquier clase: soldados, parapetos, vehículos, casas, árboles y suelo.</summary>
        private void Burst(Grenade g)
        {
            int kind = g.Class;
            Events.Add(new GameEvent(Tick, GameEvent.Explosion, g.Owner, kind, g.X, g.Y));
            // Un proyectil que cae sobre una casa estalla en el tejado: dentro llega mucho menos.
            bool roof = kind == BlastKind.Mortar && World.Covered(g.X, g.Y);
            foreach (Soldier t in Soldiers)
            {
                if (!t.Alive || t.Enclosed) continue;
                double dx = t.X - g.X;
                double dy = t.Y - g.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (g.High > 2.0) d += (g.High - 2.0) * 0.7;
                // El que baja en paracaídas está tan lejos como alto va.
                if (t.ChuteZ > 0.0) d = Math.Sqrt(dx * dx + dy * dy + (t.ChuteZ - g.High) * (t.ChuteZ - g.High));
                if (d > g.ScareRadius || !World.LineOfSight(g.X, g.Y, t.X, t.Y)) continue;
                t.Suppression = Math.Min(1.0, t.Suppression + 0.6);
                double damage = g.Damage(d);
                if (roof) damage *= 0.3;
                if (damage <= 0.0) continue;
                // Pegado al suelo tras un parapeto o en un hoyo, la metralla pasa por encima.
                if ((t.Crouched || t.Prone) && d > g.FullRadius && (World.CoverAgainst(t.X, t.Y, g.X, g.Y) > 0 || World.InCrater(t.X, t.Y))) damage *= 0.35;
                t.PendingDamage += damage;
                t.PendingFrom = g.Owner >= 0 ? g.Owner : t.Id;
                Metrics.GrenadeHits++;
                if (t.Side == g.Side) Metrics.GrenadeFriendlyHits++;
                Events.Add(new GameEvent(Tick, GameEvent.Hit, t.Id, g.Owner, t.X, t.Y));
            }
            Blast(g);
            BlastVehicles(g, kind);
            BlastHouses(g, kind);
            if (g.High < 4.0) SmashLoose(g.X, g.Y, BlastKind.Sweep(kind), BlastKind.Loose(kind), g.Owner);
            if (Modern) BlastRallies(g.X, g.Y, BlastKind.Full(kind) + 1.0);
            if (kind == BlastKind.Hand) return;
            BlastTrees(g.X, g.Y, BlastKind.Edge(kind) * 0.6, g.High);
            if (g.High < 1.2 && g.Struck == null && !World.InsideHouse(g.X, g.Y)) Dig(g.X, g.Y, BlastKind.Hole(kind));
            for (int i = Mines.Count - 1; i >= 0; i--)
                if (DistanceSquared(Mines[i].X, Mines[i].Y, g.X, g.Y) < 4.0) Mines.RemoveAt(i);
        }

        private void BlastVehicles(Grenade g, int kind)
        {
            double reach = BlastKind.Edge(kind) * 0.6;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Wrecked) continue;
                double d = v == g.Struck ? 0.0 : v.DistanceTo(g.X, g.Y);
                if (d > reach) continue;
                if (v != g.Struck) d += Math.Max(0.0, Math.Abs(v.Lift - g.High) - 1.5);
                double share = d < 0.8 ? 1.0 : Math.Max(0.0, 1.0 - (d - 0.8) / (reach - 0.8));
                // Cerca pero sin tocarlo, a un blindado la metralla apenas le hace nada.
                if (v.Model.Armoured && v != g.Struck && kind != BlastKind.Mine) share *= 0.5;
                double damage = BlastKind.Against(kind, v.Model.Armoured) * share;
                if (v == g.Struck && v.Model.Armoured)
                {
                    // Por detrás es más blando, y de frente aguanta mejor.
                    double n = Math.Sqrt(g.FlyX * g.FlyX + g.FlyY * g.FlyY), facing = n < 1e-6 ? 0.0 : (g.FlyX * v.ForwardX + g.FlyY * v.ForwardY) / n;
                    damage *= facing > 0.6 ? 1.6 : facing < -0.7 ? 0.8 : 1.0;
                }
                Hurt(v, damage, g.Owner);
            }
        }

        private void BlastHouses(Grenade g, int kind)
        {
            double power = BlastKind.House(kind), reach = BlastKind.Edge(kind) * 0.55;
            for (int i = 0; i < World.Plantas.Length && i < World.PlantaRuined.Length; i++)
            {
                Planta p = World.Plantas[i];
                if (World.PlantaRuined[i] || g.X < p.X0 - reach || g.X > p.X1 + reach || g.Y < p.Y0 - reach || g.Y > p.Y1 + reach) continue;
                double d = p.Contains(g.X, g.Y) ? 0.0 : Polygon.Distance(p.Points, g.X, g.Y);
                if (d > reach || g.High > p.Eaves + 5.0) continue;
                HurtHouse(i, power * (d < 1.5 ? 1.0 : 1.0 - (d - 1.5) / Math.Max(0.1, reach - 1.5)), g.Owner, true, g.X, g.Y);
                // En los mapas v2, lo que abre el tejado deja a veces la casa ardiendo.
                if (Modern && kind != BlastKind.Hand && kind != BlastKind.Mine && World.PlantaHurt[i] && !World.PlantaRuined[i] && rng.NextDouble() < (kind == BlastKind.Bomb || kind == BlastKind.Wreck ? 0.6 : 0.3)) Kindle(i, g.Owner);
            }
        }

        /// <summary>Daño a una casa: a los dos quintos pierde el tejado y al llegar al total se viene abajo.</summary>
        private void HurtHouse(int i, double damage, int owner, bool blast, double x = 0.0, double y = 0.0)
        {
            Planta p = World.Plantas[i];
            if (!blast) { x = (p.X0 + p.X1) / 2.0; y = (p.Y0 + p.Y1) / 2.0; }
            World.PlantaDamage[i] += damage;
            if (World.PlantaDamage[i] < World.PlantaHealth(i))
            {
                if (World.PlantaDamage[i] >= World.PlantaHealth(i) * 0.4 && !World.PlantaHurt[i])
                {
                    World.PlantaHurt[i] = true;
                    Events.Add(new GameEvent(Tick, GameEvent.HouseHurt, i, owner, x, y));
                }
                return;
            }
            World.RuinPlanta(i);
            Metrics.StructureChanges++;
            Events.Add(new GameEvent(Tick, GameEvent.HouseCollapsed, i, owner, (p.X0 + p.X1) / 2.0, (p.Y0 + p.Y1) / 2.0));
            // Al que estaba dentro se le cae encima.
            foreach (Soldier t in Soldiers)
            {
                if (!t.Alive || t.Riding >= 0 || !p.Contains(t.X, t.Y)) continue;
                t.PendingDamage += 85.0;
                t.PendingFrom = owner >= 0 ? owner : t.Id;
            }
            MapChanged();
        }

        private readonly List<int> smashed = new List<int>();

        /// <summary>Tapias y trastos hechos pedazos. Devuelve si algo ha cedido. Solo se abren pasos: nadie tiene que buscar otro camino.</summary>
        private bool SmashLoose(double x, double y, double reach, double power, int by)
        {
            World.HurtLoose(x, y, reach, power, smashed);
            foreach (int i in smashed)
            {
                Metrics.StructureChanges++;
                Events.Add(new GameEvent(Tick, GameEvent.LooseBroken, i, by, x, y));
            }
            return smashed.Count > 0;
        }

        private void BlastTrees(double x, double y, double reach, double high)
        {
            if (high > 6.0) return;
            World.TreesNear(x, y, reach, trees);
            foreach (int i in trees) Fell(i, Math.Atan2(World.Trees[i][1] - y, World.Trees[i][0] - x));
        }

        /// <summary>Un árbol se parte y cae hacia ese rumbo.</summary>
        private void Fell(int tree, double heading)
        {
            World.Fallen[tree] = heading;
            Metrics.TreesFelled++;
            Events.Add(new GameEvent(Tick, GameEvent.TreeFallen, tree, (int)Math.Round(heading * 1000.0), World.Trees[tree][0], World.Trees[tree][1]));
        }

        private void Dig(double x, double y, double radius)
        {
            if (radius <= 0.0 || World.SolidAt(x, y, 0.1)) return;
            foreach (Crater k in World.Craters)
            {
                // Dos en el mismo sitio hacen uno algo mayor.
                if (DistanceSquared(k.X, k.Y, x, y) > k.Radius * k.Radius * 0.5) continue;
                k.Radius = Math.Min(5.5, Math.Max(k.Radius, radius) + 0.3);
                World.SinkCraters();
                return;
            }
            if (World.Craters.Count >= Crater.Most) World.Craters.RemoveAt(0);
            World.Craters.Add(new Crater { X = x, Y = y, Radius = radius });
            World.SinkCraters();
        }

        // ---- minas ----

        public bool CanMine(Soldier s)
        {
            return s.Alive && s.Kind == Arsenal.Engineer && s.Mines > 0 && s.Riding < 0 && s.Speed < 0.5 && !Airborne(s) && !World.InsideHouse(s.X, s.Y);
        }

        private void PlaceMine(Soldier s)
        {
            if (!CanMine(s)) return;
            double x = s.X + s.LookX * 0.8, y = s.Y + s.LookY * 0.8;
            if (World.SolidAt(x, y, 0.1)) { x = s.X; y = s.Y; }
            int own = 0, first = -1;
            for (int i = 0; i < Mines.Count; i++)
                if (Mines[i].Owner == s.Id) { own++; if (first < 0) first = i; }
            if (own >= MinesPlaced) Mines.RemoveAt(first);
            Mines.Add(new Mine { X = x, Y = y, Side = s.Side, Owner = s.Id });
            s.Mines--;
            Events.Add(new GameEvent(Tick, GameEvent.MinePlaced, s.Id, -1, x, y));
        }

        private void CheckMines()
        {
            for (int i = 0; i < Mines.Count; i++)
            {
                Mine m = Mines[i];
                foreach (Vehicle v in World.Vehicles)
                {
                    if (v.Side == m.Side || v.Wrecked || v.Flying || v.Model == VehicleModel.Bicycle || Math.Abs(v.Speed) < 0.3) continue;
                    if (v.DistanceTo(m.X, m.Y) > 0.15) continue;
                    Mines.RemoveAt(i);
                    i--;
                    Burst(new Grenade { Kind = BlastKind.Mine, Owner = m.Owner, Side = m.Side, X = m.X, Y = m.Y, Struck = v });
                    break;
                }
            }
        }

        private void SyncProjectiles(StateCodec c)
        {
            int flying = c.Whole(Projectiles.Count), buried = c.Whole(Mines.Count);
            if (!c.Writing())
            {
                Projectiles.Clear();
                Mines.Clear();
                for (int i = 0; i < flying && i < 4096; i++) Projectiles.Add(new Projectile());
                for (int i = 0; i < buried && i < 4096; i++) Mines.Add(new Mine());
            }
            foreach (Projectile p in Projectiles) p.Sync(c);
            foreach (Mine m in Mines) m.Sync(c);
        }
    }
}
