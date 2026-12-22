using System;
using System.Globalization;
using System.IO;
using Frente.Core;

// P1-01: arranque de la Ofensiva de la Vega. Apariciones por escuadra, distancia al objetivo de la
// fase 1, primera entrada de cada escuadra en el radio y captura. Solo lee el estado tras cada Step().
// Uso: arranque escenario semilla [lado_humano]   (lado_humano -1 = solo bots, 0 = como el menú con República)
public static class Program
{
    static string F(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

    public static void Main(string[] args)
    {
        string path = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(path);
        long seed = long.Parse(args[1]);
        int human = args.Length > 2 ? int.Parse(args[2]) : -1;
        ScenarioResult read = Scenario.Read(File.ReadAllText(path), rel => File.ReadAllText(Path.Combine(folder, rel)));
        MatchConfig c = read.Scenario.Config;
        c.Seed = seed;
        c.HumanSide = human;
        Simulation sim = read.Scenario.Start();
        OffensiveRule off = sim.Offensive;
        int tps = Simulation.TicksPerSecond;
        Sector era = sim.World.Sectors[off.Phases[0].Sectors[0]];
        Console.WriteLine("semilla " + seed + " · lado humano " + human + " · objetivo " + era.Name + " (" + F(era.X) + ", " + F(era.Y) + ") radio " + F(era.Radius));
        int squads = 0;
        foreach (Soldier s in sim.Soldiers) squads = Math.Max(squads, s.SquadIndex + 1);
        int[] first = new int[squads];
        for (int i = 0; i < squads; i++) first[i] = -1;
        Console.WriteLine("bando;escuadra;soldados;centro_x;centro_y;dist_centro_era;dist_borde_era");
        for (int side = 0; side < 2; side++)
        {
            for (int q = 0; q < squads; q++)
            {
                double sx = 0, sy = 0; int n = 0;
                foreach (Soldier s in sim.Soldiers) if (s.Side == side && s.SquadIndex == q && s.Alive) { sx += s.X; sy += s.Y; n++; }
                if (n == 0) continue;
                sx /= n; sy /= n;
                double d = Math.Sqrt((sx - era.X) * (sx - era.X) + (sy - era.Y) * (sy - era.Y));
                Console.WriteLine(side + ";" + q + ";" + n + ";" + F(sx) + ";" + F(sy) + ";" + F(d) + ";" + F(d - era.Radius));
            }
        }
        int taken = -1, firstEnemyShot = -1;
        while (!sim.Finished && off.Current == 0)
        {
            sim.Step();
            foreach (Soldier s in sim.Soldiers)
            {
                if (!s.Alive || s.Side != off.Attacker || first[s.SquadIndex] >= 0) continue;
                double dx = s.X - era.X, dy = s.Y - era.Y;
                if (dx * dx + dy * dy <= era.Radius * era.Radius) first[s.SquadIndex] = sim.Tick;
            }
            if (taken < 0 && era.Owner == off.Attacker) taken = sim.Tick;
            if (firstEnemyShot < 0 && sim.Metrics.Shots > 0) firstEnemyShot = sim.Tick;
        }
        for (int q = 0; q < squads; q++)
            Console.WriteLine("escuadra atacante " + q + ": primera entrada en " + era.Name + " " + (first[q] < 0 ? "nunca en fase 1" : F(first[q] / (double)tps) + " s"));
        Console.WriteLine("primer disparo de la partida: " + (firstEnemyShot < 0 ? "-" : F(firstEnemyShot / (double)tps) + " s"));
        Console.WriteLine("Era en manos del ataque: " + (taken < 0 ? "-" : F(taken / (double)tps) + " s") + " · fase 2 empieza: " + F(sim.Tick / (double)tps) + " s");
        Console.WriteLine("bajas al acabar la fase 1: " + sim.Metrics.Deaths + " · huella " + sim.Checksum());
    }
}
