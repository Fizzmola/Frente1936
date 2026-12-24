using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Frente.Core;

/// <summary>Una batalla entera por semilla: cada dos minutos, de quién es cada bandera, cuánta gente hay cerca y cuántos van montados. Solo observa.</summary>
public static class Batalla
{
    public static void Main(string[] a)
    {
        string path = Path.GetFullPath(a[0]);
        int seconds = int.Parse(a[1]);
        long[] seeds = a.Length > 2 ? Array.ConvertAll(a[2..], long.Parse) : new long[] { 7, 21, 33, 48 };
        string[] rows = new string[seeds.Length];
        Parallel.For(0, seeds.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, k => rows[k] = One(path, seconds, seeds[k]));
        foreach (string r in rows) Console.WriteLine(r);
    }

    private static string One(string path, int seconds, long seed)
    {
        ScenarioResult read = Scenario.Read(File.ReadAllText(path), n => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), n)));
        read.Scenario.Config.Seed = seed;
        Simulation sim = read.Scenario.Start();
        StringBuilder o = new StringBuilder("== semilla " + seed + ": ");
        foreach (Sector s in sim.World.Sectors) o.Append(s.Name).Append(" | ");
        o.AppendLine("(dueño, cerca de cada bando) · montados · bajas");
        System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
        while (!sim.Finished && sim.Tick < seconds * Simulation.TicksPerSecond)
        {
            sim.Step();
            if (sim.Tick % (120 * Simulation.TicksPerSecond) != 0) continue;
            o.Append((sim.Tick / Simulation.TicksPerSecond / 60).ToString().PadLeft(3)).Append(" min ");
            foreach (Sector s in sim.World.Sectors)
            {
                int[] near = new int[2];
                foreach (Soldier m in sim.Soldiers) if (m.Alive && Math.Sqrt((m.X - s.X) * (m.X - s.X) + (m.Y - s.Y) * (m.Y - s.Y)) < 120) near[m.Side]++;
                o.Append(s.Owner < 0 ? "  -" : s.Owner == 0 ? "  R" : "  N").Append(' ').Append(near[0]).Append('/').Append(near[1]).Append(" |");
            }
            int[] ride = new int[2], dead = new int[2];
            foreach (Soldier m in sim.Soldiers) { if (m.Alive && m.Riding >= 0) ride[m.Side]++; dead[m.Side] += m.Deaths; }
            o.AppendLine(" montados " + ride[0] + "/" + ride[1] + " bajas " + dead[0] + "/" + dead[1]);
        }
        o.AppendLine("   acaba en el minuto " + (sim.Tick / Simulation.TicksPerSecond / 60) + (sim.Finished ? " (terminada, gana " + sim.Winner + ")" : "") + ", " + (w.Elapsed.TotalMilliseconds / sim.Tick).ToString("0.00") + " ms por paso");
        return o.ToString();
    }
}
