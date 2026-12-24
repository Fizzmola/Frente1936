using System;
using System.IO;
using System.Threading.Tasks;
using Frente.Core;

/// <summary>Cuánto giran, cuánto rodean, cuánto miran a una pared y cuánto se atascan los bots. Solo observa.</summary>
public static class Andar
{
    public static void Main(string[] a)
    {
        string path = Path.GetFullPath(a[0]);
        int seconds = int.Parse(a[1]);
        long[] seeds = a.Length > 2 ? Array.ConvertAll(a[2..], long.Parse) : new long[] { 7, 21, 33, 48 };
        string[] rows = new string[seeds.Length];
        Parallel.For(0, seeds.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, k => rows[k] = One(path, seconds, seeds[k]));
        Console.WriteLine("semilla | m andados | giro grados/10 m | volantazos/100 m | quieto mirando pared % | parado s | vueltas s | agrupado s | dentro % | bajas | sectores 0-1 | ms paso");
        foreach (string r in rows) Console.WriteLine(r);
    }

    private static string One(string path, int seconds, long seed)
    {
        ScenarioResult read = Scenario.Read(File.ReadAllText(path), n => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), n)));
        read.Scenario.Config.Seed = seed;
        Simulation sim = read.Scenario.Start();
        BotWatch watch = new BotWatch(sim);
        int n = sim.Soldiers.Length;
        double[] px = new double[n], py = new double[n], hx = new double[n], hy = new double[n];
        bool[] was = new bool[n];
        System.Collections.Generic.List<string[]> trail = new System.Collections.Generic.List<string[]>();
        double worst = 0, metres = 0, turn = 0, jerks = 0, still = 0, wall = 0, inside = 0, alive = 0;
        System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
        while (!sim.Finished && sim.Tick < seconds * Simulation.TicksPerSecond)
        {
            long t0 = w.ElapsedTicks;
            sim.Step();
            worst = Math.Max(worst, (w.ElapsedTicks - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            watch.Observe();
            if (sim.Tick % 20 == 0)
            {
                if (trail.Count == 0) trail.Add(new string[n]);
                string[] row = new string[n];
                foreach (Soldier s in sim.Soldiers) row[s.Id] = $"({s.X:0.0} {s.Y:0.0}) -> ({s.Mind.GoalX:0} {s.Mind.GoalY:0}) ruta {s.Mind.Path.Length - s.Mind.PathIndex} {s.Mind.Reason} cubre {s.Mind.CoverCell}";
                trail.Add(row);
            }
            if (sim.Tick % 5 != 0) continue;
            foreach (Soldier s in sim.Soldiers)
            {
                int i = s.Id;
                if (!s.Alive || s.Riding >= 0) { was[i] = false; continue; }
                alive++;
                if (sim.World.InsideHouse(s.X, s.Y)) inside++;
                double dx = s.X - px[i], dy = s.Y - py[i], d = Math.Sqrt(dx * dx + dy * dy);
                if (was[i] && d > 0.2 && d < 4)
                {
                    metres += d;
                    if (hx[i] != 0 || hy[i] != 0)
                    {
                        double c = Math.Max(-1, Math.Min(1, (dx * hx[i] + dy * hy[i]) / d)), g = Math.Acos(c) * 180 / Math.PI;
                        turn += g;
                        if (g > 60) jerks++;
                    }
                    hx[i] = dx / d;
                    hy[i] = dy / d;
                }
                else if (was[i] && d < 0.02)
                {
                    still++;
                    if (!sim.World.LineOfSight(s.X, s.Y, s.X + s.LookX * 3, s.Y + s.LookY * 3)) wall++;
                }
                px[i] = s.X; py[i] = s.Y; was[i] = true;
            }
        }
        double ms = w.Elapsed.TotalMilliseconds / sim.Tick;
        watch.Finish();
        int[] e = new int[3];
        foreach (BotWatch.Episode q in watch.Episodes) e[Array.IndexOf(BotWatch.KindNames, q.Kind)] += q.Seconds;
        int s0 = 0, s1 = 0;
        foreach (Sector q in sim.World.Sectors) { if (q.Owner == 0) s0++; if (q.Owner == 1) s1++; }
        int dead = 0;
        foreach (Soldier s in sim.Soldiers) dead += s.Deaths;
        // VUELTAS=n: las n vueltas más largas, segundo a segundo (posición, destino y motivo).
        int show;
        if (int.TryParse(Environment.GetEnvironmentVariable("VUELTAS"), out show))
        {
            watch.Episodes.Sort((x, y) => y.Seconds.CompareTo(x.Seconds));
            foreach (BotWatch.Episode q in watch.Episodes)
            {
                if (q.Kind != (Environment.GetEnvironmentVariable("CLASE") ?? "vueltas") || show-- <= 0) continue;
                Console.WriteLine("soldado " + q.Soldier + " · " + q.Reason + " · " + q.Seconds + " s");
                for (int t = q.StartTick / 20; t <= Math.Min(q.EndTick / 20, q.StartTick / 20 + 26) && t < trail.Count; t++) Console.WriteLine("   " + t + " " + trail[t][q.Soldier]);
            }
        }
        return $"{seed} | {metres:0} | {turn / metres * 10:0.0} | {jerks / metres * 100:0.00} | {wall / Math.Max(1, still) * 100:0.0} | {e[0]} | {e[1]} | {e[2]} | {inside / alive * 100:0.0} | {dead} | {s0}-{s1} | {ms:0.00} (peor {worst:0.0})";
    }
}
