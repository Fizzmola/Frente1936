using System;
using System.Globalization;
using System.IO;
using Frente.Core;

// P5-14: segundos de bot parado (episodios de BotWatch) a menos de 1,5 m de un punto, por semilla. Solo lectura.
// Uso: dotnet run --project docs/evidence/p5-bots/herramientas/esquina -c Release -- escenario semilla cantidad x y
public static class Program
{
    public static void Main(string[] a)
    {
        string path = Path.GetFullPath(a[0]);
        string folder = Path.GetDirectoryName(path);
        long first = long.Parse(a[1]);
        int count = int.Parse(a[2]);
        double px = double.Parse(a[3], CultureInfo.InvariantCulture), py = double.Parse(a[4], CultureInfo.InvariantCulture);
        int total = 0, episodes = 0;
        for (long seed = first; seed < first + count; seed++)
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText(path), rel => File.ReadAllText(Path.Combine(folder, rel)));
            r.Scenario.Config.Seed = seed;
            Simulation sim = r.Scenario.Start();
            BotWatch watch = new BotWatch(sim);
            while (!sim.Finished)
            {
                sim.Step();
                watch.Observe();
            }
            watch.Finish();
            int seconds = 0, n = 0;
            foreach (BotWatch.Episode e in watch.Episodes)
            {
                if (e.Kind != "parado" || Math.Abs(e.X - px) >= 1.5 || Math.Abs(e.Y - py) >= 1.5) continue;
                seconds += e.Seconds;
                n++;
            }
            if (n > 0) Console.WriteLine("semilla " + seed + ": " + n + " episodios, " + seconds + " s");
            total += seconds;
            episodes += n;
        }
        Console.WriteLine("total: " + episodes + " episodios, " + total + " s");
    }
}
