using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>
    /// Agrupa los puntos de atasco que ya detecta Simulation.Think. Solo se suscribe a la
    /// notificación opcional: no vuelve a decidir, no escribe intenciones y no toca el azar.
    /// </summary>
    public static class StuckReport
    {
        private sealed class Record
        {
            public int Weight;
            public int Samples;
            public int Seed;
            public int Tick;
            public int Soldier;
            public int Action;
            public double X, Y, GoalX, GoalY;
            public string Reason;
            public string Obstacle;
            public int BlockingCell;
            public bool Truck;
        }

        private static string F(double value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture);
        }

        public static void Run(string[] args)
        {
            string path = Path.GetFullPath(args[1]);
            string folder = Path.GetDirectoryName(path);
            int firstSeed = args.Length > 2 ? int.Parse(args[2]) : 57;
            int count = args.Length > 3 ? int.Parse(args[3]) : 12;
            int top = args.Length > 4 ? int.Parse(args[4]) : 24;
            Dictionary<string, Record> points = new Dictionary<string, Record>();
            bool verbose = args.Length > 5 && args[5].Equals("verbose");
            long totalTravel = 0, totalStuck = 0;
            Console.WriteLine("Diagnóstico observacional; no cambia semilla, decisiones ni colisiones.");
            for (int seed = firstSeed; seed < firstSeed + count; seed++)
            {
                ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(folder, relative)));
                if (read.Scenario == null)
                {
                    Console.WriteLine("Escenario no válido: " + read.Error);
                    return;
                }
                read.Scenario.Config.Seed = seed;
                Simulation sim = read.Scenario.Start();
                sim.StuckSample += soldier => Collect(sim, soldier, points, seed, verbose);
                while (!sim.Finished) sim.Step();
                totalTravel += sim.Metrics.TravelDecisions;
                totalStuck += sim.Metrics.StuckDecisions;
                Console.WriteLine("semilla " + seed + " completada; huella " + sim.Checksum());
            }
            Console.WriteLine("peso;muestras;semilla;tic;soldado;accion;x;y;destino_x;destino_y;obstaculo;camion;casilla_bloqueada;motivo");
            List<Record> sorted = new List<Record>(points.Values);
            sorted.Sort((a, b) => b.Weight.CompareTo(a.Weight));
            for (int i = 0; i < Math.Min(top, sorted.Count); i++)
            {
                Record r = sorted[i];
                Console.WriteLine(r.Weight + ";" + r.Samples + ";" + r.Seed + ";" + r.Tick + ";" + r.Soldier + ";" + ((BotAction)r.Action)
                    + ";" + F(r.X) + ";" + F(r.Y) + ";" + F(r.GoalX) + ";" + F(r.GoalY) + ";" + r.Obstacle + ";" + (r.Truck ? 1 : 0) + ";" + r.BlockingCell + ";" + r.Reason);
            }
            Console.WriteLine("batallas " + count + "; decisiones de viaje " + totalTravel + "; peso atasco " + totalStuck
                + "; " + (100.0 * totalStuck / Math.Max(1, totalTravel)).ToString("0.00", CultureInfo.InvariantCulture) + " %");
        }

        private static void Collect(Simulation sim, Soldier s, Dictionary<string, Record> points, int seed, bool verbose)
        {
            string key = ((int)Math.Floor(s.X / 6.0)) + ":" + ((int)Math.Floor(s.Y / 6.0));
            Record r;
            if (!points.TryGetValue(key, out r))
            {
                r = new Record();
                points.Add(key, r);
            }
            r.Weight += 10;
            r.Samples++;
            // Conserva el ejemplo más reciente del mismo sector de 6 × 6 m.
            r.Seed = seed;
            r.Tick = sim.Tick;
            r.Soldier = s.Id;
            r.Action = (int)s.Mind.Action;
            r.X = s.X;
            r.Y = s.Y;
            r.GoalX = s.Mind.GoalX;
            r.GoalY = s.Mind.GoalY;
            if (verbose)
            {
                Console.WriteLine("muestra semilla=" + seed + " tic=" + sim.Tick + " bot=" + s.Id + " p=" + F(s.X) + "," + F(s.Y)
                    + " mov=" + F(s.Intent.MoveX) + "," + F(s.Intent.MoveY) + " ruta=" + s.Mind.PathIndex + "/" + s.Mind.Path.Length + Route(sim.World, s)
                    + " meta=" + r.GoalX + "," + r.GoalY);
            }
            r.Reason = (s.Mind.Reason ?? "").Replace(';', ',');
            Obstacle near = NearbyBlock(sim.World, s);
            r.Obstacle = near == null ? "ninguno a 0,8 m" : (near.Tall ? "alto" : "bajo")
                + " [" + F(near.X0) + "," + F(near.Y0) + "-" + F(near.X1) + "," + F(near.Y1) + "]";
            r.BlockingCell = sim.World.IsFree(sim.World.CellAt(s.X, s.Y)) ? 0 : 1;
            r.Truck = false;
            foreach (Vehicle v in sim.World.Vehicles)
            {
                if (v.DistanceTo(s.X, s.Y) < 1.0) r.Truck = true;
            }
        }

        /// <summary>Casilla de salida y los puntos de paso siguientes de la ruta.</summary>
        private static string Route(World world, Soldier s)
        {
            int stand = world.StandCell(s.X, s.Y, s.Side == 0 ? 1 : -1);
            string text = " pie=" + F(world.CellX(stand)) + "," + F(world.CellY(stand)) + (world.IsFree(stand) ? "" : "x");
            for (int i = s.Mind.PathIndex; i < Math.Min(s.Mind.Path.Length, s.Mind.PathIndex + 3); i++)
                text += " >" + F(world.CellX(s.Mind.Path[i])) + "," + F(world.CellY(s.Mind.Path[i]));
            return text;
        }

        private static Obstacle NearbyBlock(World world, Soldier s)
        {
            Obstacle at = world.Blocking(s.X, s.Y);
            if (at != null) return at;
            double length = Math.Sqrt(s.Intent.MoveX * s.Intent.MoveX + s.Intent.MoveY * s.Intent.MoveY);
            if (length < 0.01) return null;
            double dx = s.Intent.MoveX / length * 0.8, dy = s.Intent.MoveY / length * 0.8;
            at = world.Blocking(s.X + dx, s.Y);
            return at ?? world.Blocking(s.X, s.Y + dy);
        }
    }
}
