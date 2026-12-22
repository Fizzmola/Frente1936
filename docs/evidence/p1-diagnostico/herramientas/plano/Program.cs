using System;
using System.Globalization;
using System.IO;
using System.Text;
using Frente.Core;

// P1-03: plano SVG de la Vega · Ofensiva con obstáculos, objetivos, posiciones de los soldados en el
// segundo indicado (semilla fija) y los puntos de atasco del informe 'stuck'. Solo lectura.
public static class Program
{
    static string F(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

    public static void Main(string[] args)
    {
        string path = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(path);
        int seed = int.Parse(args[1]);
        int second = int.Parse(args[2]);
        string stuckFile = args[3];
        string output = args[4];
        ScenarioResult read = Scenario.Read(File.ReadAllText(path), rel => File.ReadAllText(Path.Combine(folder, rel)));
        read.Scenario.Config.Seed = seed;
        Simulation sim = read.Scenario.Start();
        while (!sim.Finished && sim.Tick < second * Simulation.TicksPerSecond) sim.Step();
        World w = sim.World;
        double k = 5.0;
        var sb = new StringBuilder();
        sb.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' width='" + F(w.Width * k) + "' height='" + F(w.Height * k + 60) + "' font-family='Segoe UI,Arial' font-size='13'>");
        sb.AppendLine("<rect width='100%' height='100%' fill='#d8cba8'/>");
        foreach (Obstacle o in w.Obstacles)
        {
            string fill = o.Water ? "#4a7a94" : o.Tall ? "#4a3b2c" : "#8c7652";
            sb.AppendLine("<rect x='" + F(o.X0 * k) + "' y='" + F(o.Y0 * k) + "' width='" + F(Math.Max(0.4, o.X1 - o.X0) * k) + "' height='" + F(Math.Max(0.4, o.Y1 - o.Y0) * k) + "' fill='" + fill + "'/>");
        }
        foreach (Sector s in w.Sectors)
        {
            sb.AppendLine("<circle cx='" + F(s.X * k) + "' cy='" + F(s.Y * k) + "' r='" + F(s.Radius * k) + "' fill='white' fill-opacity='0.25' stroke='white' stroke-width='2'/>");
            sb.AppendLine("<text x='" + F(s.X * k) + "' y='" + F(s.Y * k + 5) + "' text-anchor='middle' font-weight='bold' fill='#222'>" + s.Name + "</text>");
        }
        foreach (Soldier so in sim.Soldiers)
        {
            if (!so.Alive) continue;
            string c = so.Side == 0 ? "#7b3fb5" : "#d08a1c";
            sb.AppendLine("<circle cx='" + F(so.X * k) + "' cy='" + F(so.Y * k) + "' r='4' fill='" + c + "' stroke='black' stroke-width='0.6'/>");
        }
        int rank = 0;
        foreach (string line in File.ReadAllLines(stuckFile))
        {
            string[] p = line.Split(';');
            if (p.Length < 14 || !int.TryParse(p[0], out int weight)) continue;
            rank++;
            double x = double.Parse(p[6], CultureInfo.InvariantCulture), y = double.Parse(p[7], CultureInfo.InvariantCulture);
            double r = 4 + Math.Sqrt(weight) / 3.0;
            sb.AppendLine("<circle cx='" + F(x * k) + "' cy='" + F(y * k) + "' r='" + F(r) + "' fill='red' fill-opacity='0.35' stroke='red' stroke-width='2'/>");
            sb.AppendLine("<text x='" + F(x * k + r + 2) + "' y='" + F(y * k + 4) + "' fill='#900' font-weight='bold'>A" + rank + "</text>");
        }
        sb.AppendLine("<text x='10' y='" + F(w.Height * k + 22) + "'>Vega · Ofensiva · semilla " + seed + " · segundo " + sim.Tick / Simulation.TicksPerSecond + " · fase " + (sim.Offensive.Current + 1)
            + " · morado = República (ataca), ocre = defensa · rojo = puntos de atasco A1..A" + rank + " (semillas 57–62)</text>");
        sb.AppendLine("<text x='10' y='" + F(w.Height * k + 44) + "'>Obstáculo alto = marrón oscuro · bajo = marrón claro · agua = azul · 1 m = " + F(k) + " px · huella " + sim.Checksum() + "</text>");
        sb.AppendLine("</svg>");
        File.WriteAllText(output, sb.ToString());
        Console.WriteLine("escrito " + output);
    }
}
