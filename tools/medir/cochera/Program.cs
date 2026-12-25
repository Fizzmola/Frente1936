using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;

// Propone líneas 'vehicle' para un escenario: cerca de cada base, en llano, con sitio y con carretera hasta todos los sectores.
public static class Cochera
{
    public static int Main(string[] args)
    {
        ScenarioResult r = Scenario.Read(File.ReadAllText(args[0]), n => File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[0]), n)));
        if (r.Error.Length > 0) { Console.Error.WriteLine(r.Error); return 1; }
        // Con una flota pedida a mano, lo que ya está aparcado se queda y se le deja sitio.
        List<double[]> parked = args.Length > 1 ? new List<double[]>(r.Scenario.Fleet) : new List<double[]>();
        r.Scenario.Fleet.Clear();
        Simulation sim = r.Scenario.Start();
        World w = sim.World;
        string[] fleet = args.Length > 1 ? args[1].Split(',') : new[] { "camion", "coche", "coche", "moto", "moto", "moto", "bici", "bici", "bici", "bici" };
        // Tercer argumento opcional, "x,y": otro sitio de paso, camino del frente, para la flota del bando 0 (su base está pegada al pueblo).
        double[] stop = args.Length > 2 ? Array.ConvertAll(args[2].Split(','), double.Parse) : null;
        for (int side = 0; side < (stop == null ? 2 : 1); side++)
        {
            double bx = 0, by = 0; int n = 0;
            foreach (Soldier s in sim.Soldiers) if (s.Side == side) { bx += s.X; by += s.Y; n++; }
            bx /= n; by /= n;
            if (stop != null) { bx = stop[0]; by = stop[1]; }
            foreach (string key in new[] { "camion", "coche" })
            {
                RoadField f = sim.RoadsFor(VehicleModel.All[VehicleModel.Find(key)]);
                foreach (Sector q in w.Sectors)
                {
                    RoadRoute cost = f.To(q.X, q.Y); int near = int.MaxValue, seen = 0;
                    for (int c = 0; c < cost.Length; c++) { if (cost[c] == RoadField.Unreachable) continue; seen++; double dx = (c % w.Columns + .5) * 2 - bx, dy = (c / w.Columns + .5) * 2 - by; if (dx * dx + dy * dy < 4900) near = Math.Min(near, cost[c]); }
                    Console.Error.WriteLine("# bando " + side + " base " + (int)bx + " " + (int)by + " " + key + " a " + q.Name + ": " + (near == int.MaxValue ? "NO LLEGA" : near.ToString()) + " (" + seen + " casillas)");
                }
            }
            List<double[]> put = parked.ConvertAll(p => new[] { p[0], p[1], VehicleModel.Every[(int)p[4]].Length });
            foreach (string kind in fleet)
            {
                VehicleModel m = VehicleModel.Every[VehicleModel.Find(kind)];
                RoadField f = sim.RoadsFor(m);
                double best = 1e18, X = 0, Y = 0, H = 0, away = 0; bool clear = false;
                for (double y = Math.Round(Math.Max(6, by - 150)); y < Math.Min(w.Height - 6, by + 150); y += 1)
                    for (double x = Math.Round(Math.Max(6, bx - 150)); x < Math.Min(w.Width - 6, bx + 150); x += 1)
                    {
                        int cell = w.CellAt(x, y);
                        if (!f.Free(cell) || RoadField.Paved(w, x, y)) continue;
                        double gx = w.Ground(x + 2, y) - w.Ground(x - 2, y), gy = w.Ground(x, y + 2) - w.Ground(x, y - 2), slope = Math.Sqrt(gx * gx + gy * gy) / 4;
                        if (slope > 0.2) continue;
                        bool reach = true; long far = 0;
                        foreach (Sector s in w.Sectors) { int c = f.To(s.X, s.Y)[cell]; reach &= c != RoadField.Unreachable; if (reach) far += c; }
                        if (!reach) continue;
                        // Distancia al que aparece más cerca: es quien lo cogerá.
                        double d = stop == null ? 1e9 : Math.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by));
                        foreach (Soldier s in sim.Soldiers) if (s.Side == side) d = Math.Min(d, Math.Sqrt((x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y)));
                        int nextCell = cell; for (int k = 0; k < 6; k++) nextCell = f.Next(f.To(w.Sectors[0].X, w.Sectors[0].Y), nextCell);
                        double h = Math.Atan2((nextCell / w.Columns + .5) * 2 - y, (nextCell % w.Columns + .5) * 2 - x);
                        h = Math.Round(h * 180 / Math.PI) * Math.PI / 180;
                        if (Vehicle.Blocked(w, x, y, h, m)) continue;
                        // En un claro: bajo una copa ni se ve ni se encuentra.
                        bool open = true;
                        foreach (double[] t in r.Scenario.Trees) if (Math.Abs(t[0] - x) < 12 && Math.Abs(t[1] - y) < 12) open &= Math.Sqrt((t[0] - x) * (t[0] - x) + (t[1] - y) * (t[1] - y)) > t[2] + m.Length * 0.4;
                        bool apart = true;
                        foreach (double[] p in put) apart &= Math.Sqrt((p[0] - x) * (p[0] - x) + (p[1] - y) * (p[1] - y)) > p[2] / 2 + m.Length / 2 + (p[2] > 5 && m.Length > 5 ? 5 : 1.8);
                        if (!apart) continue;
                        double score = d + slope * 60 + (open ? 0 : 45) + Math.Max(0, d - 26) * 0.5 + far / 5.0 / w.Sectors.Length * 0.1; // lo último, para no salir dando un rodeo
                        // Cerca de la carretera, para no salir campo a través.
                        for (double q = 0; q < 6.28; q += 0.7) if (RoadField.Paved(w, x + Math.Cos(q) * 5, y + Math.Sin(q) * 5)) { score -= 12; break; }
                        if (score < best) { best = score; X = x; Y = y; H = h; clear = open; away = d; }
                    }
                if (best > 1e17) { Console.Error.WriteLine("sin sitio: " + kind + " bando " + side); continue; }
                Console.Error.WriteLine("@ " + kind + " bando " + side + " a " + (int)away + " m de la base, " + (clear ? "claro" : "BAJO ÁRBOL"));
                put.Add(new[] { X, Y, m.Length });
                double deg = Math.Atan2(Math.Cos(H), Math.Sin(H)) * 180 / Math.PI;
                Console.WriteLine("vehicle " + kind + " " + X + " " + Y + " " + (int)Math.Round((deg + 360) % 360) + " " + side);
            }
        }
        return 0;
    }
}
