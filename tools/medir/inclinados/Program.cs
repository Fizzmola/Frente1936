using System;
using System.IO;
using Frente.Core;

// Mide cuánto se inclina y cuánto se hunde cada vehículo aparcado de un escenario y, para los que pasan del tope, propone el sitio llano más cercano.
public static class Inclinados
{
    // Cuesta a lo largo y a lo ancho (tangente) y cuánto se aparta el suelo del plano de las ruedas, en metros.
    static double[] Mide(World w, double x, double y, double h, VehicleModel m)
    {
        double fx = Math.Cos(h), fy = Math.Sin(h), l = m.Length * 0.42, a = m.Width * 0.5;
        Func<double, double, double> g = (u, v) => w.Ground(x + fx * u - fy * v, y + fy * u + fx * v);
        double largo = (g(l, a) + g(l, -a) - g(-l, a) - g(-l, -a)) / (4 * l), ancho = (g(l, a) - g(l, -a) + g(-l, a) - g(-l, -a)) / (4 * a), medio = (g(l, a) + g(l, -a) + g(-l, a) + g(-l, -a)) / 4, peor = 0;
        for (double u = -1; u <= 1; u += 0.25) for (double v = -1; v <= 1; v += 0.5) peor = Math.Max(peor, Math.Abs(g(u * l, v * a) - medio - u * l * largo - v * a * ancho));
        return new[] { largo, ancho, peor };
    }

    static bool Mal(double[] q, double tope) { return Math.Abs(q[0]) > tope || Math.Abs(q[1]) > tope * 0.8 || q[2] > 0.18; }

    public static int Main(string[] args)
    {
        ScenarioResult r = Scenario.Read(File.ReadAllText(args[0]), n => File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[0]), n)));
        if (r.Error.Length > 0) { Console.Error.WriteLine(r.Error); return 1; }
        Simulation sim = r.Scenario.Start();
        World w = sim.World;
        foreach (Vehicle v in w.Vehicles)
        {
            if (v.Model.Flies || v.Model == VehicleModel.Cannon) continue;
            double[] q = Mide(w, v.X, v.Y, v.Heading, v.Model);
            bool mal = !v.Model.Small && Mal(q, 0.14);
            Console.WriteLine((mal ? "MAL " : "bien ") + v.Model.Key + " " + v.X + " " + v.Y + " largo " + q[0].ToString("0.00") + " ancho " + q[1].ToString("0.00") + " hundido " + q[2].ToString("0.00"));
            if (!mal) continue;
            RoadField f = sim.RoadsFor(v.Model);
            double mejor = 1e9; string linea = "sin sitio";
            for (double y = v.Y - 80; y <= v.Y + 80; y += 1) for (double x = v.X - 80; x <= v.X + 80; x += 1)
            {
                double d = Math.Sqrt((x - v.X) * (x - v.X) + (y - v.Y) * (y - v.Y));
                if (d > 80 || d > mejor || x < 6 || y < 6 || x > w.Width - 6 || y > w.Height - 6) continue;
                int cell = w.CellAt(x, y);
                if (!f.Free(cell) || RoadField.Paved(w, x, y)) continue;
                bool sirve = true;
                foreach (Sector s in w.Sectors) sirve &= f.To(s.X, s.Y)[cell] != RoadField.Unreachable;
                foreach (Vehicle o in w.Vehicles) if (o != v) sirve &= Math.Sqrt((o.X - x) * (o.X - x) + (o.Y - y) * (o.Y - y)) > o.Model.Length / 2 + v.Model.Length / 2 + 1.2;
                foreach (double[] t in r.Scenario.Trees) if (Math.Abs(t[0] - x) < 12 && Math.Abs(t[1] - y) < 12) sirve &= Math.Sqrt((t[0] - x) * (t[0] - x) + (t[1] - y) * (t[1] - y)) > t[2] + v.Model.Length * 0.4;
                if (!sirve) continue;
                for (int k = 0; k < 24; k++)
                {
                    double h = k * Math.PI / 12, coste = d + Math.Abs(Math.IEEERemainder(h - v.Heading, Math.PI * 2)) * 4;
                    if (coste >= mejor || Mal(Mide(w, x, y, h, v.Model), 0.12) || Vehicle.Blocked(w, x, y, h, v.Model)) continue;
                    mejor = coste;
                    int deg = ((int)Math.Round(Math.Atan2(Math.Cos(h), Math.Sin(h)) * 180 / Math.PI) + 360) % 360;
                    linea = "vehicle " + v.Model.Key + " " + x + " " + y + " " + deg + " " + v.Side + "   (a " + d.ToString("0") + " m)";
                }
            }
            Console.WriteLine("     -> " + linea);
        }
        return 0;
    }
}
