using System;
using System.IO;
using Frente.Core;

// Observador externo (P1-03): no cambia decisiones ni azar; solo lee el estado tras cada Step().
// Por fase: segundo de inicio, primera llegada de un atacante vivo al radio del objetivo,
// primer segundo con el objetivo en manos del atacante y segundo en que avanza la fase.
public static class Program
{
    public static void Main(string[] args)
    {
        string path = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(path);
        int first = int.Parse(args[1]);
        int count = int.Parse(args[2]);
        int tps = Simulation.TicksPerSecond;
        Console.WriteLine("semilla;fase;objetivo;inicio_s;primera_llegada_s;llegada_tras_inicio_s;tomado_s;avance_s;fin_s;ganador;motivo;huella");
        for (int seed = first; seed < first + count; seed++)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), rel => File.ReadAllText(Path.Combine(folder, rel)));
            read.Scenario.Config.Seed = seed;
            Simulation sim = read.Scenario.Start();
            OffensiveRule off = sim.Offensive;
            int attacker = off.Attacker;
            int phases = off.Phases.Length;
            int[] start = new int[phases], arrive = new int[phases], taken = new int[phases], advance = new int[phases];
            for (int p = 0; p < phases; p++) { start[p] = arrive[p] = taken[p] = advance[p] = -1; }
            start[0] = sim.Tick;
            int current = off.Current;
            while (!sim.Finished)
            {
                sim.Step();
                if (off.Current != current)
                {
                    advance[current] = sim.Tick;
                    current = off.Current;
                    start[current] = sim.Tick;
                }
                foreach (int idx in off.Phases[current].Sectors)
                {
                    Sector s = sim.World.Sectors[idx];
                    if (taken[current] < 0 && s.Owner == attacker) taken[current] = sim.Tick;
                    if (arrive[current] >= 0) continue;
                    foreach (Soldier so in sim.Soldiers)
                    {
                        if (!so.Alive || so.Side != attacker) continue;
                        double dx = so.X - s.X, dy = so.Y - s.Y;
                        if (dx * dx + dy * dy <= s.Radius * s.Radius) { arrive[current] = sim.Tick; break; }
                    }
                }
            }
            for (int p = 0; p < phases; p++)
            {
                string name = "";
                foreach (int idx in off.Phases[p].Sectors) name += sim.World.Sectors[idx].Name;
                Func<int, string> sec = t => t < 0 ? "-" : (t / tps).ToString();
                string rel = start[p] < 0 || arrive[p] < 0 ? "-" : ((arrive[p] - start[p]) / tps).ToString();
                Console.WriteLine(seed + ";" + (p + 1) + ";" + name + ";" + sec(start[p]) + ";" + sec(arrive[p]) + ";" + rel + ";" + sec(taken[p]) + ";" + sec(advance[p])
                    + ";" + sim.Tick / tps + ";" + sim.Winner + ";" + sim.EndReason + ";" + sim.Checksum());
            }
        }
    }
}
