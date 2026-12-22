using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Frente.Core;

// P1 · atasco de la Plaza. Cada muestra que la métrica cuenta como atasco se clasifica por la distancia del
// bot a su destino y por si tiene un compañero pegado. Solo escucha StuckSample: no cambia la partida.
// Uso: atasco escenario semillas(57,58,...)
public static class Program
{
    static string F(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

    public static int Main(string[] args)
    {
        string path = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(path);
        long[] seeds = args[1].Split(',').Select(long.Parse).ToArray();
        string[] names = { "llegado (<0,5 m del destino)", "casi (0,5-1,5 m)", "lejos (>1,5 m)" };
        long[] all = new long[3], plaza = new long[3], crowdAll = new long[3], crowdPlaza = new long[3];
        long travel = 0, stuck = 0;
        foreach (long seed in seeds)
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText(path), rel => File.ReadAllText(Path.Combine(folder, rel)));
            r.Scenario.Config.Seed = seed;
            Simulation sim = r.Scenario.Start();
            Sector p = sim.World.Sectors.First(s => s.Name == "Plaza");
            sim.StuckSample += s =>
            {
                double d = Math.Sqrt((s.X - s.Mind.GoalX) * (s.X - s.Mind.GoalX) + (s.Y - s.Mind.GoalY) * (s.Y - s.Mind.GoalY));
                int k = d < 0.5 ? 0 : d < 1.5 ? 1 : 2;
                bool crowd = sim.Soldiers.Any(o => o != s && o.Alive && o.Side == s.Side && (o.X - s.X) * (o.X - s.X) + (o.Y - s.Y) * (o.Y - s.Y) < 1.4 * 1.4);
                bool inPlaza = p.Contains(s.X, s.Y);
                all[k]++;
                if (crowd) crowdAll[k]++;
                if (inPlaza) { plaza[k]++; if (crowd) crowdPlaza[k]++; }
            };
            while (!sim.Finished && sim.Tick < 40 * 60 * Simulation.TicksPerSecond) sim.Step();
            travel += sim.Metrics.TravelDecisions;
            stuck += sim.Metrics.StuckDecisions;
            Console.WriteLine("semilla " + seed + ": atasco " + F(100.0 * sim.Metrics.StuckDecisions / Math.Max(1, sim.Metrics.TravelDecisions)) + " % · huella " + sim.Checksum());
        }
        long n = all.Sum(), np = plaza.Sum();
        Console.WriteLine("atasco total " + F(100.0 * stuck / Math.Max(1, travel)) + " % · muestras " + n + " · en la Plaza " + np);
        Console.WriteLine("clase;todas;%;con_compañero_a_1,4m;en_plaza;%;plaza_con_compañero");
        for (int k = 0; k < 3; k++)
            Console.WriteLine(names[k] + ";" + all[k] + ";" + F(100.0 * all[k] / Math.Max(1, n)) + ";" + crowdAll[k] + ";" + plaza[k] + ";" + F(100.0 * plaza[k] / Math.Max(1, np)) + ";" + crowdPlaza[k]);
        return 0;
    }
}
