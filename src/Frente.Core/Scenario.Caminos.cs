using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>
    /// Caminos de tierra trazados sobre un mapa ya hecho: 'camino semiancho pendiente x y x y ...'. Se aplica al leerlo, encima de
    /// lo que haya antes en el fichero: modera la cuesta con desmontes y terraplenes, pinta el firme y despeja lo que estorba.
    /// Donde cruza un arroyo lo pasa por encima, con sus dos bocas de puente. Lo que se guarda es ya el resultado.
    /// </summary>
    public sealed partial class Scenario
    {
        /// <summary>Cotas de los caminos ya hechos: el siguiente se les empalma, no se las lleva por delante.</summary>
        private readonly HashSet<int> graded = new HashSet<int>();
        private const double RoadStep = 1.0, BridgeRise = 2.3;

        private string ReadCamino(string[] w)
        {
            if (w.Length < 7 || w.Length % 2 == 0 || !Numbers(w, 1, w.Length - 1) || At(w, 1) < 1.0 || At(w, 1) > 6.0 || At(w, 2) < 0.03 || At(w, 2) > 0.4)
                return "se esperaba: camino semiancho(1 a 6) pendiente(0,03 a 0,4) x y x y ...";
            if (Terreno.Levels.Count < 2) return "un camino necesita el relieve antes";
            double half = At(w, 1), steep = At(w, 2);
            List<double[]> way = Densify(Coordinates(w, 3));
            if (way.Count < 3) return "camino demasiado corto";
            foreach (double[] q in way)
            {
                if (q[0] < 0 || q[1] < 0 || q[0] > Width || q[1] > Height) return "el camino se sale del mapa";
                foreach (Planta p in Plantas)
                    if (q[0] > p.X0 - half && q[0] < p.X1 + half && q[1] > p.Y0 - half && q[1] < p.Y1 + half && Polygon.Distance(p.Points, q[0], q[1]) < half)
                        return "el camino pisa una casa en " + (int)q[0] + " " + (int)q[1];
            }
            double[] level = Grade(way, steep);
            Bridge(way, level, half, steep);
            Shape(way, level, half);
            Clear(way, half);
            return "";
        }

        /// <summary>Un punto cada metro, con las esquinas redondeadas para que quepa el giro de un camión.</summary>
        private static List<double[]> Densify(double[] route)
        {
            List<double[]> p = new List<double[]>();
            for (int i = 0; i + 1 < route.Length; i += 2) p.Add(new[] { route[i], route[i + 1] });
            for (int round = 0; round < 3; round++)
            {
                List<double[]> soft = new List<double[]> { p[0] };
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    double[] a = p[i], b = p[i + 1];
                    if (i > 0) soft.Add(new[] { a[0] * 0.75 + b[0] * 0.25, a[1] * 0.75 + b[1] * 0.25 });
                    if (i + 2 < p.Count) soft.Add(new[] { a[0] * 0.25 + b[0] * 0.75, a[1] * 0.25 + b[1] * 0.75 });
                }
                soft.Add(p[p.Count - 1]);
                p = soft;
            }
            List<double[]> way = new List<double[]>();
            double left = 0.0;
            for (int i = 0; i + 1 < p.Count; i++)
            {
                double dx = p[i + 1][0] - p[i][0], dy = p[i + 1][1] - p[i][1], l = Math.Sqrt(dx * dx + dy * dy), t = left;
                for (; t < l; t += RoadStep) way.Add(new[] { p[i][0] + dx * t / l, p[i][1] + dy * t / l });
                left = t - l;
            }
            way.Add(p[p.Count - 1]);
            return way;
        }

        private double LevelAt(double x, double y)
        {
            int rows = Terreno.Levels.Count, columns = Terreno.Levels[0].Length;
            double u = Math.Max(0.0, Math.Min(columns - 1.001, x / Width * (columns - 1))), v = Math.Max(0.0, Math.Min(rows - 1.001, y / Height * (rows - 1)));
            int c = (int)u, r = (int)v;
            int[] a = Terreno.Levels[r], b = Terreno.Levels[r + 1];
            u -= c;
            v -= r;
            return ((a[c] * (1 - u) + a[c + 1] * u) * (1 - v) + (b[c] * (1 - u) + b[c + 1] * u) * v) / 10.0;
        }

        /// <summary>Rasante sin cuestas de más de 'steep', a medio camino entre rellenar y excavar y con los extremos donde estaban.</summary>
        private double[] Grade(List<double[]> way, double steep)
        {
            int n = way.Count;
            double[] h = new double[n], up = new double[n], low = new double[n];
            for (int i = 0; i < n; i++) h[i] = up[i] = low[i] = LevelAt(way[i][0], way[i][1]);
            double first = h[0], last = h[n - 1], most = Math.Max(steep, Math.Abs(last - first) / (n - 1) * 1.02);
            for (int i = 1; i < n; i++) { up[i] = Math.Max(up[i], up[i - 1] - most); low[i] = Math.Min(low[i], low[i - 1] + most); }
            for (int i = n - 2; i >= 0; i--) { up[i] = Math.Max(up[i], up[i + 1] - most); low[i] = Math.Min(low[i], low[i + 1] + most); }
            for (int i = 0; i < n; i++)
            {
                double a = Math.Max(first - most * i, last - most * (n - 1 - i)), b = Math.Min(first + most * i, last + most * (n - 1 - i));
                h[i] = Math.Max(a, Math.Min(b, (up[i] + low[i]) / 2.0));
            }
            for (int round = 0; round < 60; round++)
            {
                double before = h[0];
                for (int i = 1; i + 1 < n; i++)
                {
                    double now = h[i];
                    h[i] = (before + 2.0 * now + h[i + 1]) / 4.0;
                    before = now;
                }
            }
            return h;
        }

        /// <summary>Quita el agua de debajo, sube el tablero lo justo y pone las dos bocas con su pretil.</summary>
        private void Bridge(List<double[]> way, double[] level, double half, double steep)
        {
            foreach (double[] bed in Arroyos.ToArray())
            {
                int points = bed.Length / ArroyoCampos, cut = -1, at = -1;
                double nearest = 3.0 * 3.0;
                for (int k = 0; k < points; k++)
                    for (int i = 0; i < way.Count; i++)
                    {
                        double d = Squared(bed[k * ArroyoCampos] - way[i][0], bed[k * ArroyoCampos + 1] - way[i][1]);
                        if (d >= nearest) continue;
                        nearest = d;
                        cut = k;
                        at = i;
                    }
                if (cut < 0) continue;
                int o = cut * ArroyoCampos;
                double water = bed[o + 3] > 0.0 ? bed[o + 3] : LevelAt(bed[o], bed[o + 1]), deck = Math.Max(level[at], water + BridgeRise);
                for (int i = 0; i < way.Count; i++)
                {
                    double ends = Math.Min(1.0, Math.Min(i, way.Count - 1 - i) / 8.0);
                    level[i] = Math.Max(level[i], level[i] + (deck - Math.Abs(i - at) * steep * 0.9 - level[i]) * ends);
                }
                // Bajo el terraplén el agua no se ve: el arroyo se parte en dos.
                double under = half + 1.0;
                List<double> piece = new List<double>();
                int where = Arroyos.IndexOf(bed);
                Arroyos.RemoveAt(where);
                for (int k = 0; k <= points; k++)
                {
                    bool gap = k == points;
                    if (!gap)
                    {
                        double best = double.MaxValue;
                        foreach (double[] q in way) best = Math.Min(best, Squared(bed[k * ArroyoCampos] - q[0], bed[k * ArroyoCampos + 1] - q[1]));
                        gap = best < under * under;
                    }
                    if (!gap) { for (int f = 0; f < ArroyoCampos; f++) piece.Add(bed[k * ArroyoCampos + f]); continue; }
                    if (piece.Count >= 2 * ArroyoCampos) Arroyos.Insert(where++, piece.ToArray());
                    piece.Clear();
                }
                double ux = way[Math.Min(way.Count - 1, at + 2)][0] - way[Math.Max(0, at - 2)][0], uy = way[Math.Min(way.Count - 1, at + 2)][1] - way[Math.Max(0, at - 2)][1], l = Math.Sqrt(ux * ux + uy * uy);
                ux /= l;
                uy /= l;
                foreach (int side in new[] { -1, 1 })
                {
                    double x = way[at][0] - uy * side * (half + 1.0), y = way[at][1] + ux * side * (half + 1.0);
                    Muebles.Add(new Mueble("boveda", x, y, 7.6, 0.6, Math.Atan2(uy, ux) * 180.0 / Math.PI));
                    Tapias.Add(new Tapia(0.7, new[] { x - ux * 3.8, y - uy * 3.8, x + ux * 3.8, y + uy * 3.8 }));
                }
            }
        }

        /// <summary>Mueve la tierra: calzada llana de lado a lado y taludes tanto más largos cuanto más se mueve.</summary>
        private void Shape(List<double[]> way, double[] level, double half)
        {
            const double reach = 18.0;
            int rows = Terreno.Levels.Count, columns = Terreno.Levels[0].Length;
            double stepX = Width / (columns - 1), stepY = Height / (rows - 1);
            Dictionary<int, double[]> near = new Dictionary<int, double[]>();
            for (int i = 0; i < way.Count; i++)
                for (int r = Math.Max(0, (int)((way[i][1] - reach) / stepY)); r <= Math.Min(rows - 1, (int)((way[i][1] + reach) / stepY) + 1); r++)
                    for (int c = Math.Max(0, (int)((way[i][0] - reach) / stepX)); c <= Math.Min(columns - 1, (int)((way[i][0] + reach) / stepX) + 1); c++)
                    {
                        double d = Squared(c * stepX - way[i][0], r * stepY - way[i][1]);
                        double[] had;
                        if (d < reach * reach && (!near.TryGetValue(r * columns + c, out had) || d < had[0])) near[r * columns + c] = new[] { d, level[i] };
                    }
            foreach (KeyValuePair<int, double[]> cell in near)
            {
                int r = cell.Key / columns, c = cell.Key % columns;
                double x = c * stepX, y = r * stepY, now = Terreno.Levels[r][c] / 10.0, move = cell.Value[1] - now;
                double bank = Math.Max(3.0, Math.Min(13.0, Math.Abs(move) * 1.5)), t = 1.0 - (Math.Sqrt(cell.Value[0]) - half - 1.2) / bank;
                if (t <= 0.0 || graded.Contains(cell.Key)) continue;
                t = t >= 1.0 ? 1.0 : t * t * (3.0 - 2.0 * t);
                // Lo ya pavimentado y el pie de las casas no se mueven.
                if (PavedAt(x, y) > 2 || HouseNear(x, y, 2.5)) continue;
                Terreno.Levels[r][c] = Math.Max(0, (int)Math.Round((now + move * t) * 10.0));
            }
            foreach (KeyValuePair<int, double[]> cell in near) if (cell.Value[0] < (half + 0.6) * (half + 0.6)) graded.Add(cell.Key);
            Dictionary<int, double> track = new Dictionary<int, double>();
            for (int i = 0; i < way.Count; i++)
                for (int y = Math.Max(0, (int)(way[i][1] - half - 1)); y <= Math.Min(Terreno.Paving.Count - 1, (int)(way[i][1] + half + 1)); y++)
                    for (int x = Math.Max(0, (int)(way[i][0] - half - 1)); x <= Math.Min((int)Width - 1, (int)(way[i][0] + half + 1)); x++)
                    {
                        double d = Squared(x + 0.5 - way[i][0], y + 0.5 - way[i][1]), had;
                        if (d < half * half && (!track.TryGetValue(y * (int)Width + x, out had) || d < had)) track[y * (int)Width + x] = d;
                    }
            Pave(track.Keys, 2);
        }

        /// <summary>
        /// 'explanada desnivel talud firme x y x y ...': allana ese contorno a la cota que tiene su primera esquina más el desnivel, con
        /// el talud en metros alrededor, y pinta el firme (0, ninguno) donde no lo hay.
        /// </summary>
        private string ReadExplanada(string[] w)
        {
            if (w.Length < 10 || w.Length % 2 != 0 || !Numbers(w, 1, w.Length - 1) || Math.Abs(At(w, 1)) > 6.0 || At(w, 2) < 0.0 || At(w, 2) > 12.0 || At(w, 3) < 0 || At(w, 3) > 3)
                return "se esperaba: explanada desnivel(-6 a 6) talud(0 a 12) firme(0 a 3) x y x y x y ...";
            if (Terreno.Levels.Count < 2) return "una explanada necesita el relieve antes";
            double[] ring = Coordinates(w, 4);
            double x0 = double.MaxValue, y0 = double.MaxValue, x1 = 0.0, y1 = 0.0, bank = At(w, 2);
            for (int i = 0; i < ring.Length; i += 2)
            {
                if (ring[i] < 0 || ring[i + 1] < 0 || ring[i] > Width || ring[i + 1] > Height) return "la explanada se sale del mapa";
                x0 = Math.Min(x0, ring[i]);
                x1 = Math.Max(x1, ring[i]);
                y0 = Math.Min(y0, ring[i + 1]);
                y1 = Math.Max(y1, ring[i + 1]);
            }
            int rows = Terreno.Levels.Count, columns = Terreno.Levels[0].Length;
            double stepX = Width / (columns - 1), stepY = Height / (rows - 1);
            double level = Terreno.Levels[(int)Math.Round(ring[1] / stepY)][(int)Math.Round(ring[0] / stepX)] / 10.0 + At(w, 1);
            for (int r = Math.Max(0, (int)((y0 - bank) / stepY)); r <= Math.Min(rows - 1, (int)((y1 + bank) / stepY) + 1); r++)
                for (int c = Math.Max(0, (int)((x0 - bank) / stepX)); c <= Math.Min(columns - 1, (int)((x1 + bank) / stepX) + 1); c++)
                {
                    double d = Polygon.Distance(ring, c * stepX, r * stepY);
                    if (d > bank || d > 0.0 && HouseNear(c * stepX, r * stepY, 1.0)) continue;
                    double t = d <= 0.0 ? 1.0 : 1.0 - d / bank, now = Terreno.Levels[r][c] / 10.0;
                    Terreno.Levels[r][c] = Math.Max(0, (int)Math.Round((now + (level - now) * t * t * (3.0 - 2.0 * t)) * 10.0));
                }
            if (At(w, 3) < 1) return "";
            List<int> cells = new List<int>();
            for (int y = (int)y0; y <= Math.Min(Terreno.Paving.Count - 1, (int)y1); y++)
                for (int x = (int)x0; x <= Math.Min((int)Width - 1, (int)x1); x++) if (Polygon.Distance(ring, x + 0.5, y + 0.5) <= 0.0) cells.Add(y * (int)Width + x);
            Pave(cells, (byte)At(w, 3));
            return "";
        }

        private void Pave(IEnumerable<int> cells, byte kind)
        {
            Dictionary<int, byte[]> grid = new Dictionary<int, byte[]>();
            foreach (int cell in cells)
            {
                int y = cell / (int)Width, x = cell % (int)Width;
                byte[] row;
                if (!grid.TryGetValue(y, out row)) grid[y] = row = PavingRow(y);
                if (row[x] == 0) row[x] = kind;
            }
            foreach (KeyValuePair<int, byte[]> g in grid)
            {
                List<int> runs = new List<int>();
                for (int x = 1, from = 0; x <= g.Value.Length; x++)
                {
                    if (x < g.Value.Length && g.Value[x] == g.Value[from]) continue;
                    runs.Add(x - from);
                    runs.Add(g.Value[from]);
                    from = x;
                }
                Terreno.Paving[g.Key] = runs.ToArray();
            }
        }

        private byte[] PavingRow(int y)
        {
            byte[] row = new byte[(int)Width];
            int[] runs = Terreno.Paving[y];
            for (int k = 0, x = 0; k + 1 < runs.Length; k += 2)
                for (int n = 0; n < runs[k] && x < Width; n++, x++) row[x] = (byte)runs[k + 1];
            return row;
        }

        private int PavedAt(double x, double y)
        {
            int row = (int)y, at = (int)x;
            if (row < 0 || row >= Terreno.Paving.Count) return 0;
            int[] runs = Terreno.Paving[row];
            for (int k = 0, from = 0; k + 1 < runs.Length; from += runs[k], k += 2) if (at < from + runs[k]) return runs[k + 1];
            return 0;
        }

        private bool HouseNear(double x, double y, double reach)
        {
            foreach (Planta p in Plantas)
                if (x > p.X0 - reach && x < p.X1 + reach && y > p.Y0 - reach && y < p.Y1 + reach && Polygon.Distance(p.Points, x, y) < reach) return true;
            return false;
        }

        /// <summary>Fuera árboles, rocas y muebles de la calzada; las tapias se abren justo donde pasa.</summary>
        private void Clear(List<double[]> way, double half)
        {
            Dictionary<long, List<double[]>> tiles = new Dictionary<long, List<double[]>>();
            foreach (double[] q in way)
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        long key = ((long)(q[0] / 8.0) + i) * 100000L + (long)(q[1] / 8.0) + j;
                        List<double[]> l;
                        if (!tiles.TryGetValue(key, out l)) tiles[key] = l = new List<double[]>();
                        l.Add(q);
                    }
            Func<double, double, double, bool> on = (x, y, room) =>
            {
                List<double[]> l;
                if (!tiles.TryGetValue((long)(x / 8.0) * 100000L + (long)(y / 8.0), out l)) return false;
                foreach (double[] q in l) if (Squared(q[0] - x, q[1] - y) < room * room) return true;
                return false;
            };
            Trees.RemoveAll(t => on(t[0], t[1], half + 1.4));
            Muebles.RemoveAll(m => !m.Crop && !m.Kind.Equals("boveda") && on(m.X, m.Y, half + 0.4 + Math.Min(2.0, Math.Max(m.Width, m.Depth) / 2.0)));
            for (int i = Tapias.Count - 1; i >= 0; i--)
            {
                Tapia t = Tapias[i];
                bool cut = false;
                List<List<double>> pieces = new List<List<double>> { new List<double>() };
                for (int k = 0; k + 3 < t.Points.Length; k += 2)
                {
                    double ax = t.Points[k], ay = t.Points[k + 1], dx = t.Points[k + 2] - ax, dy = t.Points[k + 3] - ay, l = Math.Sqrt(dx * dx + dy * dy);
                    int n = Math.Max(1, (int)Math.Ceiling(l / 0.5));
                    for (int s = k == 0 ? 0 : 1; s <= n; s++)
                    {
                        double x = ax + dx * s / n, y = ay + dy * s / n;
                        List<double> now = pieces[pieces.Count - 1];
                        if (on(x, y, half + 0.5)) { cut = true; if (now.Count > 0) pieces.Add(new List<double>()); continue; }
                        // Los puntos intermedios de una recta sobran: solo cuentan esquinas y cortes.
                        if (s > 1 && now.Count >= 4) { now[now.Count - 2] = x; now[now.Count - 1] = y; }
                        else { now.Add(x); now.Add(y); }
                    }
                }
                if (!cut) continue;
                Tapias.RemoveAt(i);
                foreach (List<double> p in pieces)
                    if (p.Count >= 4 && Squared(p[0] - p[p.Count - 2], p[1] - p[p.Count - 1]) > 0.5) Tapias.Insert(i, new Tapia(t.Height, p.ToArray(), t.Kind, t.Width));
            }
        }

        private static double Squared(double x, double y) { return x * x + y * y; }
    }
}
