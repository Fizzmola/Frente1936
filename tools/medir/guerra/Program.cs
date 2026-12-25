using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Frente.Core;

// Escribe aren_guerra.inc: el pueblo ya castigado al empezar. Coordenadas de Arén pequeño; el grande lo corre con 'desplaza'.
// Uso: dotnet run --project tools/medir/guerra -- game/Assets/StreamingAssets/Scenarios/aren_real.scenario > .../aren_guerra.inc
public static class Guerra
{
    private static World w;
    private static Random dice = new Random(1936);
    private static readonly List<double[]> taken = new List<double[]>();
    private static string N(double v) { return Math.Round(v, 2).ToString(CultureInfo.InvariantCulture); }

    // Rectángulo libre, a cielo abierto y sin nada en el margen.
    private static bool Clear(double x, double y, double ux, double uy, double w2, double d2)
    {
        for (double a = -w2; a <= w2 + 0.01; a += 0.5)
            for (double b = -d2; b <= d2 + 0.01; b += 0.5)
            {
                double px = x + ux * a - uy * b, py = y + uy * a + ux * b;
                if (px < 3 || py < 3 || px > w.Width - 3 || py > w.Height - 3 || !w.IsFree(w.CellAt(px, py)) || w.InsideHouse(px, py) || !w.OpenGround(px, py)) return false;
            }
        return true;
    }

    private static bool Far(double x, double y, double d) { return taken.All(t => (t[0] - x) * (t[0] - x) + (t[1] - y) * (t[1] - y) > (d + t[2]) * (d + t[2])); }

    public static int Main(string[] args)
    {
        ScenarioResult r = Scenario.Read(File.ReadAllText(args[0]), n => File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[0]), n)));
        if (r.Error.Length > 0) { Console.Error.WriteLine(r.Error); return 1; }
        Simulation sim = r.Scenario.Start();
        w = sim.World;
        foreach (Vehicle v in w.Vehicles) taken.Add(new[] { v.X, v.Y, 6.0 });
        // Los cañones que añaden los v2 (tools/aren_v2.py): sitio despejado delante y alrededor.
        foreach (double[] c in new[] { new[] { 334.6, 388.0 }, new[] { 760, 485.0 }, new[] { 894, 594.0 }, new[] { 617, 426.0 }, new[] { 644, 493.0 }, new[] { 947, 591.0 }, new[] { 291, 66.0 } }) taken.Add(new[] { c[0], c[1], 7.0 });
        foreach (Soldier s in sim.Soldiers) taken.Add(new[] { s.X, s.Y, 5.0 });
        Console.WriteLine("# Generado por tools/medir/guerra: no editar a mano. Daños inventados, no documentados.");
        double cx = 300, cy = 300;
        List<double[]> ruins = new List<double[]>();
        int down = 0, hurt = 0;
        foreach (Planta p in w.Plantas.OrderBy(q => dice.Next()))
        {
            double x = (p.X0 + p.X1) / 2, y = (p.Y0 + p.Y1) / 2, area = Math.Abs(Polygon.SignedArea(p.Points));
            if (p.Kind != "casa" && p.Kind != "solar" || p.Style == "silleria" || p.Style == "campanario" || area < 35 || area > 330) continue;
            if (Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) > 330) continue;
            // Las dos plazas conservan sus fachadas.
            if (w.Sectors.Any(s => (s.Name == "Mayor" || s.Name == "Iglesia") && Math.Abs(s.X - x) + Math.Abs(s.Y - y) < 24)) continue;
            if (!Far(x, y, 10) || ruins.Any(q => Math.Abs(q[0] - x) + Math.Abs(q[1] - y) < 12) || !p.Contains(x, y)) continue;
            bool caida = down < 46 && (hurt >= 60 || dice.Next(5) < 2);
            if (!caida && hurt >= 60) continue;
            Console.WriteLine("guerra " + (caida ? "casa" : "tocada") + " " + N(x) + " " + N(y));
            ruins.Add(new[] { x, y });
            if (caida) down++; else hurt++;
            // Escombros en la calle, pegados a la fachada.
            for (int e = 0, puestos = 0; e < p.Sides && puestos < 3; e++)
            {
                double[] s = p.Side(e);
                if (s[4] < 4) continue;
                for (int k = 0; k < 6; k++)
                {
                    double d = 1.5 + dice.NextDouble() * (s[4] - 3), mx = s[0] + s[2] * d, my = s[1] + s[3] * d, side = p.Contains(mx - s[3] * 0.5, my + s[2] * 0.5) ? 1 : -1;
                    double ox = mx + s[3] * side * 1.5, oy = my - s[2] * side * 1.5;
                    if (!Far(ox, oy, 2.5) || !Clear(ox, oy, s[2], s[3], 1.6, 0.6) || !Clear(ox + s[3] * side * 2.6, oy - s[2] * side * 2.6, s[2], s[3], 1.6, 1.6)) continue;
                    Console.WriteLine("mueble escombros " + N(ox) + " " + N(oy) + " " + N(2.4 + dice.NextDouble() * 1.4) + " " + N(1.1 + dice.NextDouble() * 0.4) + " " + N(Math.Atan2(s[3], s[2]) * 180 / Math.PI));
                    taken.Add(new[] { ox, oy, 1.8 });
                    puestos++;
                    break;
                }
            }
        }
        int bags = 0;
        foreach (Sector s in w.Sectors)
        {
            int here = 0;
            for (int t = 0; t < 6000 && here < 8; t++)
            {
                double a = dice.NextDouble() * Math.PI * 2, d = s.Radius * 0.45 + dice.NextDouble() * 32, x = s.X + Math.Cos(a) * d, y = s.Y + Math.Sin(a) * d, ux = -Math.Sin(a), uy = Math.Cos(a);
                double len = 2.8 + dice.NextDouble() * 1.4;
                if (!Far(x, y, 7) || !Clear(x, y, ux, uy, len / 2 + 0.3, 0.8)) continue;
                // Que por un lado siga cabiendo un camión.
                bool pasa = false;
                foreach (int lado in new[] { -1, 1 }) pasa |= Clear(x + ux * lado * (len / 2 + 2.2), y + uy * lado * (len / 2 + 2.2), ux, uy, 1.9, 1.5);
                if (!pasa) continue;
                double giro = Math.Atan2(uy, ux) * 180 / Math.PI;
                Console.WriteLine("mueble sacos " + N(x) + " " + N(y) + " " + N(len) + " 0.8 " + N(giro));
                taken.Add(new[] { x, y, 2.5 });
                double bx = x - Math.Cos(a) * 1.5 + ux * 0.9, by = y - Math.Sin(a) * 1.5 + uy * 0.9;
                if (here % 2 == 0 && Clear(bx, by, ux, uy, 0.7, 0.5)) Console.WriteLine("mueble cajas " + N(bx) + " " + N(by) + " 1.1 0.8 " + N(giro + 12));
                here++; bags++;
            }
        }
        int holes = 0;
        for (int t = 0; t < 40000 && holes < 56; t++)
        {
            bool town = holes < 34;
            double a = dice.NextDouble() * Math.PI * 2, d = (town ? 20 : 120) + dice.NextDouble() * (town ? 210 : 330), x = cx + Math.Cos(a) * d * 1.2, y = cy + Math.Sin(a) * d, rad = 1.1 + dice.NextDouble() * (town ? 1.1 : 1.9);
            if (!Far(x, y, rad + 1.5) || !Clear(x, y, 1, 0, rad + 0.6, rad + 0.6) || w.SafeZones.Any(z => (z[0] - x) * (z[0] - x) + (z[1] - y) * (z[1] - y) < (z[2] + 5) * (z[2] + 5))) continue;
            Console.WriteLine("guerra hoyo " + N(x) + " " + N(y) + " " + N(rad));
            taken.Add(new[] { x, y, rad });
            holes++;
        }
        Console.Error.WriteLine("caídas " + down + ", tocadas " + hurt + ", parapetos " + bags + ", hoyos " + holes);
        return 0;
    }
}
