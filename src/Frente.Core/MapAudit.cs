using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Un hallazgo del auditor. 'Grave' impide jugar bien esa zona; lo demás conviene mirarlo.</summary>
    public sealed class MapIssue
    {
        public readonly bool Grave;
        /// <summary>Comprobación que lo encontró: solape, cota, puerta, interior, patio, calle, puente, acequia, sector, fase, aparicion, colision, pendiente o desaparecido.</summary>
        public readonly string Check;
        public readonly double X, Y;
        public readonly string Text;

        public MapIssue(bool grave, string check, double x, double y, string text)
        {
            Grave = grave;
            Check = check;
            X = x;
            Y = y;
            Text = text;
        }

        internal static string Short(double v)
        {
            return v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        public override string ToString()
        {
            return (Grave ? "GRAVE " : "aviso ") + Check + " en " + Short(X) + " " + Short(Y) + ": " + Text;
        }
    }

    /// <summary>
    /// Auditor común de mapas. Usa el mismo mundo, las mismas colisiones y el mismo buscador de caminos que la partida:
    /// inunda el mapa a pasos de 0,25 m con el cuerpo de un soldado y compara lo que se alcanza con lo que el mapa promete.
    /// </summary>
    public sealed class MapAudit
    {
        private const double Step = 0.25;
        /// <summary>Un recinto menor no es un patio: cámaras entre dos muros y rincones de los modelos.</summary>
        private const double SmallestYard = 6.0;
        /// <summary>45 grados: a partir de ahí un soldado subiría una pared.</summary>
        private const double SteepSlope = 1.0;

        public readonly List<MapIssue> Issues = new List<MapIssue>();
        public readonly World World;
        private readonly Scenario scenario;
        private readonly int nx, ny;
        /// <summary>Zona conectada de cada punto; 0 si un cuerpo no cabe.</summary>
        private readonly int[] zone;
        private readonly List<int> sizes = new List<int> { 0 };
        private int main;

        public int Graves { get { return Issues.FindAll(i => i.Grave).Count; } }

        public static MapAudit Run(Scenario scenario)
        {
            MapAudit a = new MapAudit(scenario);
            a.Buildings();
            a.Yards();
            a.Streets();
            a.Water();
            a.Routes();
            a.Spawns();
            a.Bodies();
            a.Slopes();
            return a;
        }

        private MapAudit(Scenario scenario)
        {
            this.scenario = scenario;
            World = scenario.CreateWorld();
            nx = (int)(World.Width / Step);
            ny = (int)(World.Height / Step);
            zone = new int[nx * ny];
            Flood();
        }

        private void Add(bool grave, string check, double x, double y, string text)
        {
            Issues.Add(new MapIssue(grave, check, x, y, text));
        }

        private int At(double x, double y)
        {
            int c = (int)(x / Step), r = (int)(y / Step);
            return c < 0 || r < 0 || c >= nx || r >= ny ? -1 : r * nx + c;
        }

        private static double Mid(int i) { return (i + 0.5) * Step; }

        /// <summary>
        /// Se llega andando a ese punto desde la salida del bando 0. Vale también la casilla de al lado: quien roza un
        /// muro cabe de verdad aunque el centro de su casilla no quepa.
        /// </summary>
        public bool Reached(double x, double y)
        {
            return Beside(x, y) >= 0;
        }

        /// <summary>Casilla alcanzable más próxima al punto, o -1.</summary>
        private int Beside(double x, double y)
        {
            int i = At(x, y);
            if (i < 0 || zone[i] == main) return i;
            int c = i % nx, r = i / nx;
            for (int b = Math.Max(0, r - 1); b <= Math.Min(ny - 1, r + 1); b++)
                for (int a = Math.Max(0, c - 1); a <= Math.Min(nx - 1, c + 1); a++)
                    if (zone[b * nx + a] == main) return b * nx + a;
            return -1;
        }

        /// <summary>Para el plano: 0 no cabe un cuerpo, 1 calle o campo, 2 bajo techo, 3 patio, 4 sin salida, 5 cuesta de más de 45 grados.</summary>
        public int Mark(double x, double y)
        {
            int i = At(x, y);
            if (i < 0 || zone[i] <= 0) return 0;
            if (zone[i] != main) return sizes[zone[i]] * Step * Step < 1.0 ? 0 : 4;
            Recinto r = World.RecintoAt(x, y);
            return r == Recinto.Exterior || r == Recinto.Ruina ? (Steep(x, y) ? 5 : 1) : r == Recinto.Patio ? 3 : 2;
        }

        private bool Steep(double x, double y)
        {
            double dx = World.Ground(x + 0.5, y) - World.Ground(x - 0.5, y), dy = World.Ground(x, y + 0.5) - World.Ground(x, y - 0.5);
            return dx * dx + dy * dy > SteepSlope * SteepSlope;
        }

        private void Flood()
        {
            // Cuatro centímetros de menos: con muestras cada 25 cm, un vano justo de una persona salía cerrado sin estarlo.
            const double body = World.BodyRadius - 0.04;
            for (int r = 0; r < ny; r++)
                for (int c = 0; c < nx; c++)
                    if (Mid(c) < body || Mid(r) < body || Mid(c) > World.Width - body || Mid(r) > World.Height - body) zone[r * nx + c] = -1;
            foreach (Obstacle o in World.Obstacles)
            {
                if (o.Open || o.PedestrianOnly) continue;
                int c0 = Math.Max(0, (int)((o.X0 - body) / Step)), c1 = Math.Min(nx - 1, (int)((o.X1 + body) / Step));
                int r0 = Math.Max(0, (int)((o.Y0 - body) / Step)), r1 = Math.Min(ny - 1, (int)((o.Y1 + body) / Step));
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                        if (zone[r * nx + c] == 0 && o.Near(Mid(c), Mid(r), body)) zone[r * nx + c] = -1;
            }
            int[] queue = new int[zone.Length];
            for (int seed = 0; seed < zone.Length; seed++)
            {
                if (zone[seed] != 0) continue;
                int id = sizes.Count, head = 0, tail = 0;
                queue[tail++] = seed;
                zone[seed] = id;
                while (head < tail)
                {
                    int i = queue[head++], c = i % nx;
                    if (c > 0 && zone[i - 1] == 0) { zone[i - 1] = id; queue[tail++] = i - 1; }
                    if (c < nx - 1 && zone[i + 1] == 0) { zone[i + 1] = id; queue[tail++] = i + 1; }
                    if (i >= nx && zone[i - nx] == 0) { zone[i - nx] = id; queue[tail++] = i - nx; }
                    if (i < zone.Length - nx && zone[i + nx] == 0) { zone[i + nx] = id; queue[tail++] = i + nx; }
                }
                sizes.Add(tail);
            }
            int start = World.NearestFree(World.BaseX[0], World.BaseMiddle(0), 1, true);
            int at = At(World.CellX(start), World.CellY(start));
            main = at >= 0 && zone[at] > 0 ? zone[at] : 1;
        }

        /// <summary>De un punto al otro sin salir de la caja: una puerta o un puente se cruzan de verdad, no dando un rodeo.</summary>
        private bool Through(double ax, double ay, double bx, double by, double x0, double y0, double x1, double y1)
        {
            int from = Beside(ax, ay), to = Beside(bx, by);
            if (from < 0 || to < 0) return false;
            int c0 = Math.Max(0, (int)(x0 / Step)), c1 = Math.Min(nx - 1, (int)(x1 / Step)), r0 = Math.Max(0, (int)(y0 / Step)), r1 = Math.Min(ny - 1, (int)(y1 / Step));
            HashSet<int> seen = new HashSet<int> { from };
            Queue<int> queue = new Queue<int>(seen);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (i == to) return true;
                int c = i % nx, r = i / nx;
                if (c > c0 && zone[i - 1] > 0 && seen.Add(i - 1)) queue.Enqueue(i - 1);
                if (c < c1 && zone[i + 1] > 0 && seen.Add(i + 1)) queue.Enqueue(i + 1);
                if (r > r0 && zone[i - nx] > 0 && seen.Add(i - nx)) queue.Enqueue(i - nx);
                if (r < r1 && zone[i + nx] > 0 && seen.Add(i + nx)) queue.Enqueue(i + nx);
            }
            return false;
        }

        // ---- Edificios: solapes, asiento, puertas e interiores ------------------------------------------------

        private void Buildings()
        {
            Edificio[] all = World.Edificios;
            for (int i = 0; i < all.Length; i++)
                for (int j = i + 1; j < all.Length; j++)
                {
                    double shared = Shared(all[i], all[j]);
                    if (shared > 1.0) Add(shared > 4.0, "solape", (Math.Max(all[i].X0, all[j].X0) + Math.Min(all[i].X1, all[j].X1)) / 2.0, (Math.Max(all[i].Y0, all[j].Y0) + Math.Min(all[i].Y1, all[j].Y1)) / 2.0,
                        all[i].Name + " y " + all[j].Name + " comparten " + MapIssue.Short(shared) + " m2");
                }
            foreach (Edificio e in all)
            {
                Seat(e);
                foreach (double[] d in e.Doors) Doorway(e, d);
                Rooms(e);
            }
        }

        private static double Shared(Edificio a, Edificio b)
        {
            // Un pasadizo vuela sobre la calle y apoya en las casas de los lados.
            if (a.Kind == Recinto.Pasadizo || b.Kind == Recinto.Pasadizo) return 0.0;
            double x0 = Math.Max(a.X0, b.X0), x1 = Math.Min(a.X1, b.X1), y0 = Math.Max(a.Y0, b.Y0), y1 = Math.Min(a.Y1, b.Y1);
            if (x1 - x0 < 0.05 || y1 - y0 < 0.05) return 0.0;
            if (a.Points == null && b.Points == null) return (x1 - x0) * (y1 - y0);
            int hits = 0;
            for (double y = y0 + Step / 2.0; y < y1; y += Step)
                for (double x = x0 + Step / 2.0; x < x1; x += Step)
                    if (a.Contains(x, y) && b.Contains(x, y)) hits++;
            return hits * Step * Step;
        }

        /// <summary>El modelo se apoya en una sola cota: si el suelo varía bajo él, por un lado flota y por el otro se hunde.</summary>
        private void Seat(Edificio e)
        {
            // Una planta maciza se dibuja desde el terreno: no tiene suelo que cuadrar.
            if (e.Points != null && e.Kind == Recinto.Macizo || e.Kind == Recinto.Pasadizo) return;
            double low = double.MaxValue, high = double.MinValue;
            for (int i = 0; i <= 8; i++)
                for (int j = 0; j <= 8; j++)
                {
                    double x = e.X0 + (e.X1 - e.X0) * (0.02 + 0.12 * i), y = e.Y0 + (e.Y1 - e.Y0) * (0.02 + 0.12 * j);
                    if (!e.Contains(x, y)) continue;
                    low = Math.Min(low, World.Ground(x, y));
                    high = Math.Max(high, World.Ground(x, y));
                }
            if (high - low > 0.4) Add(high - low > 1.2, "cota", (e.X0 + e.X1) / 2.0, (e.Y0 + e.Y1) / 2.0, e.Name + ": el suelo varía " + MapIssue.Short(high - low) + " m bajo el edificio");
        }

        private void Doorway(Edificio e, double[] d)
        {
            double ox = d[0] + d[2] * 0.7, oy = d[1] + d[3] * 0.7, ix = d[0] - d[2] * 1.2, iy = d[1] - d[3] * 1.2;
            if (!Reached(ox, oy)) Add(true, "puerta", d[0], d[1], e.Name + ": tapada por fuera");
            else if (!Reached(ix, iy)) Add(true, "puerta", d[0], d[1], e.Name + ": tapada por dentro");
            else if (!Through(ox, oy, ix, iy, d[0] - 2.5, d[1] - 2.5, d[0] + 2.5, d[1] + 2.5)) Add(true, "puerta", d[0], d[1], e.Name + ": no se cruza");
        }

        /// <summary>Bajo techo: qué parte se pisa y si la rejilla de los bots llega.</summary>
        private void Rooms(Edificio e)
        {
            if (e.Kind != Recinto.Interior && e.Kind != Recinto.Patio) return;
            int free = 0, reached = 0;
            for (double y = e.Y0 + Step / 2.0; y < e.Y1; y += Step)
                for (double x = e.X0 + Step / 2.0; x < e.X1; x += Step)
                {
                    int i = At(x, y);
                    if (i < 0 || zone[i] <= 0 || e.At(x, y) != Recinto.Interior) continue;
                    free++;
                    if (zone[i] == main) reached++;
                }
            double mx = (e.X0 + e.X1) / 2.0, my = (e.Y0 + e.Y1) / 2.0;
            double shut = (free - reached) * Step * Step;
            if (reached * Step * Step >= 1.0 && shut > SmallestYard) Add(false, "interior", mx, my, e.Name + ": habitación cerrada de " + (int)shut + " m2");
            if (free * Step * Step < 3.0) return;
            if (reached * Step * Step < 1.0)
            {
                Add(e.Doors.Length > 0, "interior", mx, my, e.Name + ": no se puede entrar, o el paso es muy justo (" + (int)(free * Step * Step) + " m2 cerrados)");
                return;
            }
            for (int r = (int)(e.Y0 / World.CellSize); r <= (int)(e.Y1 / World.CellSize) && r < World.Rows; r++)
                for (int c = (int)(e.X0 / World.CellSize); c <= (int)(e.X1 / World.CellSize) && c < World.Columns; c++)
                {
                    int cell = r * World.Columns + c;
                    if (World.IsFree(cell) && e.At(World.CellX(cell), World.CellY(cell)) == Recinto.Interior) return;
                }
            Add(false, "interior", mx, my, e.Name + ": el jugador entra, pero los bots no tienen ninguna casilla dentro");
        }

        // ---- Patios y recintos cerrados ------------------------------------------------------------------------

        private void Yards()
        {
            int[] outside = new int[sizes.Count], cliff = new int[sizes.Count];
            double[] sx = new double[sizes.Count], sy = new double[sizes.Count];
            for (int i = 0; i < zone.Length; i++)
            {
                int z = zone[i];
                if (z <= 0 || z == main || sizes[z] * Step * Step < SmallestYard) continue;
                double x = Mid(i % nx), y = Mid(i / nx);
                if (World.InsideHouse(x, y)) continue;
                outside[z]++;
                if (Steep(x, y)) cliff[z]++;
                sx[z] += x;
                sy[z] += y;
            }
            for (int z = 1; z < outside.Length; z++)
            {
                double area = outside[z] * Step * Step;
                // Una ladera cortada: no se sube y no hace falta que se llegue.
                if (area < SmallestYard || World.HasRelief && cliff[z] > 0.4 * outside[z]) continue;
                bool large = area > 400.0;
                Add(large, "patio", sx[z] / outside[z], sy[z] / outside[z], (large ? "zona aislada" : "recinto sin salida") + " de " + (int)area + " m2" + Nearest(z));
            }
        }

        /// <summary>El muro más delgado que separa ese recinto del resto: por ahí se abriría una puerta.</summary>
        private string Nearest(int yard)
        {
            for (int gap = 2; gap <= 8; gap++)
            {
                List<int> found = new List<int>();
                for (int i = 0; i < zone.Length; i++)
                {
                    if (zone[i] != yard) continue;
                    int c = i % nx, r = i / nx;
                    if (c + gap < nx && zone[i + gap] == main || c >= gap && zone[i - gap] == main) found.Add(i);
                    else if (r + gap < ny && zone[i + gap * nx] == main || r >= gap && zone[i - gap * nx] == main) found.Add(i);
                }
                if (found.Count < 6) continue;
                int at = found[found.Count / 2];
                return ", junto a la calle en " + MapIssue.Short(Mid(at % nx)) + " " + MapIssue.Short(Mid(at / nx));
            }
            return "";
        }

        // ---- Calles, puentes y riego ---------------------------------------------------------------------------

        private void Streets()
        {
            List<StreetSegment> roads = new List<StreetSegment>();
            foreach (StreetSegment s in World.Streets) if (s.Area.Equals("exterior")) roads.Add(s);
            foreach (StreetSegment s in roads)
            {
                int cut = 0;
                double x = 0.0, y = 0.0;
                for (double t = 0.5; t < s.Length; t += 0.5)
                {
                    double px = s.Ax + (s.Bx - s.Ax) * t / s.Length, py = s.Ay + (s.By - s.Ay) * t / s.Length;
                    if (At(px, py) < 0 || zone[At(px, py)] == main || px < 1 || py < 1 || px > World.Width - 1 || py > World.Height - 1) continue;
                    // Basta con que quepa alguien en algún punto del ancho.
                    double ux = -(s.By - s.Ay) / s.Length, uy = (s.Bx - s.Ax) / s.Length;
                    bool open = false;
                    for (double k = -s.Width / 2.0; k <= s.Width / 2.0 && !open; k += Step) open = Reached(px + ux * k, py + uy * k);
                    if (open) continue;
                    cut++;
                    x = px;
                    y = py;
                }
                if (cut > 0) Add(true, "calle", x, y, "cortada de lado a lado");
            }
            // Red: dos calles se unen si sus calzadas casi se tocan (los ramales arrancan junto a la otra, no encima).
            int[] net = new int[roads.Count];
            int nets = 0, widest = 0, most = 0;
            for (int i = 0; i < net.Length; i++)
            {
                if (net[i] != 0) continue;
                nets++;
                net[i] = nets;
                int count = 0;
                Queue<int> queue = new Queue<int>();
                queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int a = queue.Dequeue();
                    count++;
                    for (int b = 0; b < net.Length; b++)
                        if (net[b] == 0 && Gap(roads[a], roads[b]) < 1.5) { net[b] = nets; queue.Enqueue(b); }
                }
                if (count <= most) continue;
                most = count;
                widest = nets;
            }
            for (int n = 1; n <= nets; n++)
            {
                if (n == widest) continue;
                StreetSegment s = roads[Array.IndexOf(net, n)];
                Add(false, "calle", (s.Ax + s.Bx) / 2.0, (s.Ay + s.By) / 2.0, "camino que no enlaza con el resto de las calles");
            }
            Paved();
        }

        private static double Gap(StreetSegment a, StreetSegment b)
        {
            double best = double.MaxValue;
            double[] pa = { a.Ax, a.Ay, a.Bx, a.By }, pb = { b.Ax, b.Ay, b.Bx, b.By };
            if (Polygon.Enter(new[] { b.Ax, b.Ay, b.Bx, b.By, b.Bx, b.By }, a.Ax, a.Ay, a.Bx, a.By, 0.0) <= 1.0) return 0.0;
            for (int i = 0; i < 4; i += 2)
            {
                best = Math.Min(best, Polygon.Distance(new[] { pb[0], pb[1], pb[2], pb[3] }, pa[i], pa[i + 1]));
                best = Math.Min(best, Polygon.Distance(new[] { pa[0], pa[1], pa[2], pa[3] }, pb[i], pb[i + 1]));
            }
            return best - (a.Width + b.Width) / 2.0;
        }

        /// <summary>Mapas con firme medido (Arén): cada tramo pavimentado al aire libre se tiene que poder pisar.</summary>
        private void Paved()
        {
            if (World.Paving == null) return;
            int w = (int)World.Width, h = (int)World.Height;
            bool[] lost = new bool[w * h];
            for (int i = 0; i < lost.Length; i++)
            {
                double x = i % w + 0.5, y = i / w + 0.5;
                lost[i] = World.Paving[i] > 0 && World.OpenGround(x, y) && x > 1 && y > 1 && x < w - 1 && y < h - 1 && !World.Touches(x, y, 0.6) && !Reached(x, y);
            }
            Clusters(lost, w, 12, (x, y, n) => Add(n > 60, "calle", x, y, n + " m2 de calle a los que no se llega"));
        }

        private static void Clusters(bool[] marked, int w, int smallest, Action<double, double, int> report)
        {
            Queue<int> queue = new Queue<int>();
            for (int seed = 0; seed < marked.Length; seed++)
            {
                if (!marked[seed]) continue;
                int n = 0;
                double sx = 0.0, sy = 0.0;
                marked[seed] = false;
                queue.Enqueue(seed);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    n++;
                    sx += i % w + 0.5;
                    sy += i / w + 0.5;
                    foreach (int k in new[] { i - 1, i + 1, i - w, i + w })
                    {
                        if (k < 0 || k >= marked.Length || !marked[k] || Math.Abs(k % w - i % w) > 1) continue;
                        marked[k] = false;
                        queue.Enqueue(k);
                    }
                }
                if (n >= smallest) report(sx / n, sy / n, n);
            }
        }

        private void Water()
        {
            List<double[]> ditch = new List<double[]>(), source = new List<double[]>();
            foreach (Obstacle p in scenario.Pieces) if (p.Water) source.Add(new[] { p.X0, p.Y0, p.X1, p.Y1 });
            foreach (Dressing d in scenario.Dresses)
            {
                double[] box = { d.X0, d.Y0, d.X1, d.Y1 };
                if (d.Kind.Equals("azud") || d.Kind.EndsWith("__molino_agua")) source.Add(box);
                else if (d.Kind.Contains("#Huerta_Acequia") || d.Kind.Equals("paso_agua") || d.Kind.Equals("partidor")) ditch.Add(box);
                if (!Scenario.IsBridge(d.Kind) || d.Kind.Equals("railbridge")) continue;
                bool northSouth = true, crosses = false;
                foreach (Obstacle p in scenario.Pieces)
                {
                    bool way;
                    if (!p.Water || !d.Crosses(p, out way)) continue;
                    northSouth = way;
                    crosses = true;
                }
                double mx = (d.X0 + d.X1) / 2.0, my = (d.Y0 + d.Y1) / 2.0;
                double hx = northSouth ? 0.0 : (d.X1 - d.X0) / 2.0 + 0.8, hy = northSouth ? (d.Y1 - d.Y0) / 2.0 + 0.8 : 0.0;
                if (!crosses) Add(true, "puente", mx, my, d.Kind + " no cruza el agua");
                else if (!Reached(mx - hx, my - hy) || !Through(mx - hx, my - hy, mx + hx, my + hy, d.X0 - 2, d.Y0 - 2, d.X1 + 2, d.Y1 + 2)) Add(true, "puente", mx, my, d.Kind + " no se puede cruzar");
            }
            // El riego crece desde el agua: lo que no se toca con ella está suelto.
            List<double[]> wet = new List<double[]>(source);
            for (int i = 0; i < wet.Count; i++)
                for (int j = ditch.Count - 1; j >= 0; j--)
                    if (wet[i][0] < ditch[j][2] + 0.4 && ditch[j][0] < wet[i][2] + 0.4 && wet[i][1] < ditch[j][3] + 0.4 && ditch[j][1] < wet[i][3] + 0.4) { wet.Add(ditch[j]); ditch.RemoveAt(j); }
            if (ditch.Count > 0) Add(false, "acequia", ditch[0][0], ditch[0][1], ditch.Count + " piezas de acequia sin conexión con el agua");
        }

        // ---- Rutas, fases y apariciones ------------------------------------------------------------------------

        private void Routes()
        {
            Pathfinder finder = new Pathfinder(World);
            foreach (Sector s in World.Sectors)
            {
                int free = 0, all = 0;
                for (double y = s.Y - s.Radius; y <= s.Y + s.Radius; y += 1.0)
                    for (double x = s.X - s.Radius; x <= s.X + s.Radius; x += 1.0)
                    {
                        if (!s.Contains(x, y)) continue;
                        all++;
                        if (Reached(x, y)) free++;
                    }
                if (free * 5 < all) Add(free == 0, "sector", s.X, s.Y, s.Name + ": solo se pisa el " + 100 * free / Math.Max(1, all) + " % de la zona");
                for (int side = 0; side < 2; side++) Route(finder, World.BaseX[side], World.BaseMiddle(side), s, "sector", "desde la base " + side);
                foreach (Sector other in World.Sectors)
                    if (other != s) Route(finder, other.X, other.Y, s, "sector", "desde " + other.Name);
            }
            for (int p = 0; p < scenario.Phases.Count; p++)
            {
                Phase phase = scenario.Phases[p];
                for (int side = 0; side < 2; side++)
                {
                    bool own = !double.IsNaN(phase.SpawnX[side]);
                    double x = own ? phase.SpawnX[side] : side == 0 ? phase.Base0 : phase.Base1, y = own ? phase.SpawnY[side] : World.BaseMiddle(side);
                    foreach (int index in phase.Sectors) Route(finder, x, y, World.Sectors[index], "fase", "fase " + (p + 1) + ", bando " + side);
                }
            }
        }

        private void Route(Pathfinder finder, double x, double y, Sector s, string check, string from)
        {
            int start = World.NearestFree(x, y, 1), goal = World.NearestFree(s.X, s.Y, 1);
            if (start == goal) return;
            int[] path = finder.Find(start, goal, 1);
            if (path.Length == 0)
            {
                Add(true, check, s.X, s.Y, s.Name + ": sin ruta " + from);
                return;
            }
            int climb = 0;
            double cx = 0.0, cy = 0.0;
            double walked = 0.0, px = World.CellX(start), py = World.CellY(start), straight = Math.Sqrt((s.X - px) * (s.X - px) + (s.Y - py) * (s.Y - py));
            foreach (int cell in path)
            {
                walked += Math.Sqrt((World.CellX(cell) - px) * (World.CellX(cell) - px) + (World.CellY(cell) - py) * (World.CellY(cell) - py));
                px = World.CellX(cell);
                py = World.CellY(cell);
                if (!World.HasRelief || !Steep(px, py)) continue;
                climb++;
                cx = px;
                cy = py;
            }
            if (climb > 0) Add(false, "pendiente", cx, cy, "la ruta a " + s.Name + " " + from + " sube " + climb + " casillas de más de 45 grados");
            if (straight > 20.0 && walked > 2.2 * straight) Add(false, check, s.X, s.Y, s.Name + ": rodeo de " + (int)walked + " m " + from + " (" + (int)straight + " en línea recta)");
        }

        private void Spawns()
        {
            Simulation sim = scenario.Start();
            Check(sim, sim.Soldiers, "salida");
            if (sim.Offensive != null)
                for (int p = 0; p < scenario.Phases.Count; p++)
                {
                    sim.Offensive.Current = p;
                    sim.World.BaseX[0] = scenario.Phases[p].Base0;
                    sim.World.BaseX[1] = scenario.Phases[p].Base1;
                    foreach (Soldier s in sim.Soldiers) sim.Spawn(s);
                    Check(sim, sim.Soldiers, "fase " + (p + 1));
                }
            if (!sim.ForwardSpawn) return;
            for (int side = 0; side < 2; side++)
                foreach (Sector held in sim.World.Sectors)
                {
                    foreach (Sector s in sim.World.Sectors) s.Owner = s == held ? side : 1 - side;
                    List<Soldier> entering = new List<Soldier>();
                    foreach (Soldier s in sim.Soldiers)
                    {
                        s.Alive = false;
                        if (s.Side == side) entering.Add(s);
                    }
                    foreach (Soldier s in entering)
                    {
                        sim.Spawn(s);
                        sim.Advance(s);
                    }
                    Check(sim, entering.ToArray(), "relevo por " + held.Name);
                }
        }

        private void Check(Simulation sim, Soldier[] soldiers, string moment)
        {
            int[] bad = new int[2];
            double[] x = new double[2], y = new double[2];
            string[] why = { "", "" };
            foreach (Soldier s in soldiers)
            {
                string reason = sim.Collides(s.X, s.Y) ? "dentro de un muro" : !World.OpenGround(s.X, s.Y) ? "dentro de un edificio" : !Reached(s.X, s.Y) ? "en un sitio sin salida" : "";
                if (reason.Length == 0) continue;
                bad[s.Side]++;
                x[s.Side] = s.X;
                y[s.Side] = s.Y;
                why[s.Side] = reason;
            }
            for (int side = 0; side < 2; side++)
                if (bad[side] > 0) Add(true, "aparicion", x[side], y[side], moment + ": " + bad[side] + " soldados del bando " + side + " aparecen " + why[side]);
        }

        // ---- Colisión frente a dibujo, y pendientes ------------------------------------------------------------

        private void Bodies()
        {
            List<Dressing> models = scenario.Dresses.FindAll(d => d.Kind.StartsWith("edificio:", StringComparison.Ordinal) || d.Kind.StartsWith("decorado:", StringComparison.Ordinal));
            int[] walls = new int[models.Count];
            int ghosts = 0;
            double gx = 0.0, gy = 0.0;
            foreach (Obstacle o in scenario.Pieces)
            {
                if (!o.Unseen) continue;
                double x = (o.X0 + o.X1) / 2.0, y = (o.Y0 + o.Y1) / 2.0;
                bool drawn = false;
                for (int i = 0; i < models.Count; i++)
                {
                    Dressing d = models[i];
                    if (x < d.X0 - 0.6 || x > d.X1 + 0.6 || y < d.Y0 - 0.6 || y > d.Y1 + 0.6) continue;
                    drawn = true;
                    walls[i]++;
                }
                if (drawn) continue;
                ghosts++;
                gx = x;
                gy = y;
            }
            if (ghosts > 0) Add(true, "colision", gx, gy, ghosts + " muros invisibles: ningún modelo los dibuja");
            for (int i = 0; i < models.Count; i++)
                if (models[i].Hollow && walls[i] == 0) Add(true, "colision", (models[i].X0 + models[i].X1) / 2.0, (models[i].Y0 + models[i].Y1) / 2.0, models[i].Kind + " se ve pero no tiene paredes");
        }

        private void Slopes()
        {
            if (!World.HasRelief) return;
            int w = (int)World.Width, h = (int)World.Height;
            bool[] steep = new bool[w * h];
            for (int i = 0; i < steep.Length; i++)
            {
                double x = i % w + 0.5, y = i / w + 0.5;
                steep[i] = Reached(x, y) && Steep(x, y);
            }
            Clusters(steep, w, 6, (x, y, n) => Add(false, "pendiente", x, y, n + " m2 transitables con más de 45 grados"));
        }

        // ---- Comparación con una revisión anterior -------------------------------------------------------------

        /// <summary>
        /// Edificios que estaban en 'before' y ya no están. Si el mapa se amplió y todo se corrió, primero se busca el
        /// desplazamiento común: el que más edificios de la misma medida hace coincidir.
        /// </summary>
        public static List<MapIssue> Missing(Scenario before, Scenario now)
        {
            Edificio[] old = before.CreateWorld().Edificios, all = now.CreateWorld().Edificios;
            Dictionary<(int, int), int> votes = new Dictionary<(int, int), int>();
            (int, int) shift = (0, 0);
            int most = 0;
            foreach (Edificio a in old)
                foreach (Edificio b in all)
                {
                    if (Math.Abs(a.X1 - a.X0 - b.X1 + b.X0) > 0.11 || Math.Abs(a.Y1 - a.Y0 - b.Y1 + b.Y0) > 0.11) continue;
                    (int, int) k = ((int)Math.Round((b.X0 - a.X0) * 2.0), (int)Math.Round((b.Y0 - a.Y0) * 2.0));
                    int n;
                    votes.TryGetValue(k, out n);
                    votes[k] = n + 1;
                    if (n + 1 > most || (n + 1 == most && k == (0, 0))) { most = n + 1; shift = k; }
                }
            List<MapIssue> lost = new List<MapIssue>();
            foreach (Edificio a in old)
            {
                // Al menos una cuarta parte de su huella sigue edificada.
                int kept = 0, points = 0;
                for (int i = 0; i < 8; i++)
                    for (int j = 0; j < 8; j++)
                    {
                        double x = a.X0 + (a.X1 - a.X0) * (i + 0.5) / 8.0, y = a.Y0 + (a.Y1 - a.Y0) * (j + 0.5) / 8.0;
                        if (!a.Contains(x, y)) continue;
                        points++;
                        if (Array.Exists(all, b => b.Contains(x + shift.Item1 / 2.0, y + shift.Item2 / 2.0))) kept++;
                    }
                if (kept * 4 < points) lost.Add(new MapIssue(false, "desaparecido", a.X0 + shift.Item1 / 2.0, a.Y0 + shift.Item2 / 2.0, a.Name + " de " + (int)(a.X1 - a.X0) + " x " + (int)(a.Y1 - a.Y0) + " m ya no está"));
            }
            return lost;
        }
    }
}
