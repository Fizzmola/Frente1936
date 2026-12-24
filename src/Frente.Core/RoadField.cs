using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>
    /// Lo que falta desde cada casilla hasta un destino. Cada 64 casillas seguidas guardan su menor valor y, por casilla, dos
    /// bytes con lo que se pasa de él: exacto y en la mitad de memoria. Un tramo donde no quepa se guarda entero.
    /// </summary>
    public sealed class RoadRoute
    {
        private const int Run = 6, Size = 1 << Run;
        private readonly ushort[] over;
        private readonly int[] least;
        private readonly Dictionary<int, int[]> whole;

        internal RoadRoute(int[] cost)
        {
            over = new ushort[cost.Length];
            least = new int[(cost.Length >> Run) + 1];
            for (int from = 0; from < cost.Length; from += Size)
            {
                int to = Math.Min(cost.Length, from + Size), low = RoadField.Unreachable, high = 0;
                for (int i = from; i < to; i++)
                {
                    int c = cost[i];
                    if (c == RoadField.Unreachable) continue;
                    if (c < low) low = c;
                    if (c > high) high = c;
                }
                if (low != RoadField.Unreachable && high - low >= ushort.MaxValue)
                {
                    int[] copy = new int[to - from];
                    Array.Copy(cost, from, copy, 0, copy.Length);
                    if (whole == null) whole = new Dictionary<int, int[]>();
                    whole[from >> Run] = copy;
                    least[from >> Run] = -1;
                    continue;
                }
                least[from >> Run] = low;
                for (int i = from; i < to; i++) over[i] = cost[i] == RoadField.Unreachable ? ushort.MaxValue : (ushort)(cost[i] - low);
            }
        }

        public int Length { get { return over.Length; } }

        public int this[int cell]
        {
            get
            {
                int low = least[cell >> Run];
                if (low < 0) return whole[cell >> Run][cell & (Size - 1)];
                int v = over[cell];
                return v == ushort.MaxValue ? RoadField.Unreachable : low + v;
            }
        }
    }

    /// <summary>
    /// Por dónde se va en coche: lo que falta desde cada casilla hasta un destino, prefiriendo carretera y pista, sin cuestas
    /// que no se suben ni pasos donde no cabe. Se calcula una vez por destino y sirve a todos los conductores.
    /// </summary>
    public sealed class RoadField
    {
        public const int Unreachable = int.MaxValue;
        private const int Road = 10, Field = 27, MaxStep = 130;
        /// <summary>Campo a través no se suben cuestas de más del 38 %.</summary>
        private const double MaxSlope = 0.38;
        private readonly World world;
        /// <summary>Coste de entrar en cada casilla; 0, no se puede.</summary>
        private readonly byte[] step;
        /// <summary>Por dónde se pasa dentro de la casilla, en décimas de metro desde su centro: los callejones no siguen la rejilla.</summary>
        private readonly sbyte[] shiftX, shiftY;
        /// <summary>A cuáles de las ocho vecinas se pasa sin rozar nada, un bit cada una.</summary>
        private readonly byte[] links;
        private readonly bool[] main;
        private readonly Dictionary<int, RoadRoute> known = new Dictionary<int, RoadRoute>();
        /// <summary>Hoja de cálculo de To, para no pedir otra por cada destino.</summary>
        private int[] sheet;
        private static readonly int[] DX = { 1, 1, 0, -1, -1, -1, 0, 1 }, DY = { 0, 1, 1, 1, 0, -1, -1, -1 };

        public RoadField(World world, VehicleModel model)
        {
            this.world = world;
            int columns = world.Columns, rows = world.Rows, n = columns * rows;
            step = new byte[n];
            links = new byte[n];
            shiftX = new sbyte[n];
            shiftY = new sbyte[n];
            double tight = model.HitRadius + (model.Small ? 0.25 : 0.16);
            bool[] water = Wet(world), wide = new bool[n];
            World.EachRow(0, rows - 1, row =>
            {
                for (int column = 0; column < columns; column++)
                {
                    int cell = row * columns + column;
                    double cx = (column + 0.5) * World.CellSize, cy = (row + 0.5) * World.CellSize;
                    wide[cell] = !world.Touches(cx, cy, tight + 1.45);
                    if (!wide[cell])
                    {
                        double best = -1.0;
                        for (int k = 0; k < 9; k++)
                        {
                            double ox = (k % 3 - 1) * 0.6, oy = (k / 3 - 1) * 0.6, room = -1.0;
                            for (double r = tight; r <= tight + 1.0 && !world.Touches(cx + ox, cy + oy, r); r += 0.25) room = r;
                            room -= (Math.Abs(ox) + Math.Abs(oy)) * 0.05;
                            if (room <= best) continue;
                            best = room;
                            shiftX[cell] = (sbyte)Math.Round(ox * 10.0);
                            shiftY[cell] = (sbyte)Math.Round(oy * 10.0);
                        }
                        if (best < tight - 0.1) continue;
                    }
                    double x = X(cell), y = Y(cell);
                    bool paved = Paved(world, x, y);
                    double sx = world.Ground(x + 2.0, y) - world.Ground(x - 2.0, y), sy = world.Ground(x, y + 2.0) - world.Ground(x, y - 2.0);
                    double slope = Math.Sqrt(sx * sx + sy * sy) / 4.0;
                    if (!paved && (water[cell] || slope > MaxSlope)) continue;
                    step[cell] = (byte)Math.Min(90, (paved ? Road : Field) + (int)(slope * (paved ? 12.0 : 110.0)));
                }
            });
            World.EachRow(0, rows - 1, row =>
            {
            for (int cell = row * columns; cell < (row + 1) * columns; cell++)
            {
                if (step[cell] == 0) continue;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cell % columns + DX[k], ny = cell / columns + DY[k], next = ny * columns + nx;
                    if (nx < 0 || ny < 0 || nx >= columns || ny >= rows || step[next] == 0) continue;
                    if (!(wide[cell] && wide[next]) && !Clear(X(cell), Y(cell), X(next), Y(next), tight - 0.08)) continue;
                    links[cell] |= (byte)(1 << k);
                }
            }
            });
            // La vuelta se anota después: es de otra fila y dos núcleos no pueden escribir en la misma casilla.
            for (int cell = 0; cell < n; cell++)
                for (int k = 0; k < 4; k++)
                    if ((links[cell] & 1 << k) != 0) links[cell + DY[k] * columns + DX[k]] |= (byte)(1 << (k + 4));
            main = Main();
        }

        private bool Clear(double ax, double ay, double bx, double by, double room)
        {
            for (int i = 1; i < 6; i++)
                if (world.Touches(ax + (bx - ax) * i / 6.0, ay + (by - ay) * i / 6.0, room)) return false;
            return true;
        }

        /// <summary>La red más grande: un patio cerrado no vale ni para salir ni para llegar.</summary>
        private bool[] Main()
        {
            int n = step.Length, columns = world.Columns, most = 0, chosen = 0, next = 0;
            int[] group = new int[n], queue = new int[n];
            for (int seed = 0; seed < n; seed++)
            {
                if (step[seed] == 0 || group[seed] != 0) continue;
                int head = 0, tail = 0;
                group[seed] = ++next;
                queue[tail++] = seed;
                while (head < tail)
                {
                    int cell = queue[head++];
                    for (int k = 0; k < 8; k++)
                    {
                        int to = cell + DY[k] * columns + DX[k];
                        if ((links[cell] & 1 << k) == 0 || group[to] != 0) continue;
                        group[to] = next;
                        queue[tail++] = to;
                    }
                }
                if (tail <= most) continue;
                most = tail;
                chosen = next;
            }
            bool[] inside = new bool[n];
            for (int i = 0; i < n; i++) inside[i] = chosen != 0 && group[i] == chosen;
            return inside;
        }

        public double X(int cell) { return (cell % world.Columns + 0.5) * World.CellSize + shiftX[cell] / 10.0; }
        public double Y(int cell) { return (cell / world.Columns + 0.5) * World.CellSize + shiftY[cell] / 10.0; }

        public static bool Paved(World world, double x, double y)
        {
            if (world.Paving == null) return false;
            int w = (int)world.Width, h = (int)world.Height, px = (int)x, py = (int)y;
            return px >= 0 && py >= 0 && px < w && py < h && world.Paving[py * w + px] != 0;
        }

        private static bool[] Wet(World world)
        {
            bool[] wet = new bool[world.Columns * world.Rows];
            foreach (double[] a in world.Arroyos)
                for (int i = 0; i + Scenario.ArroyoCampos <= a.Length; i += Scenario.ArroyoCampos)
                {
                    double r = a[i + 2] + 1.0;
                    for (double y = a[i + 1] - r; y <= a[i + 1] + r; y += World.CellSize)
                        for (double x = a[i] - r; x <= a[i] + r; x += World.CellSize)
                            if (x >= 0 && y >= 0 && x < world.Width && y < world.Height) wet[world.CellAt(x, y)] = true;
                }
            return wet;
        }

        public bool Free(int cell) { return main[cell]; }

        /// <summary>Coste hasta ese punto desde cada casilla (10 por metro y medio de carretera llana, más o menos).</summary>
        public RoadRoute To(double x, double y)
        {
            int key = world.CellAt(x, y);
            RoadRoute done;
            if (known.TryGetValue(key, out done)) return done;
            int columns = world.Columns, rows = world.Rows;
            int[] cost = sheet ?? (sheet = new int[step.Length]);
            for (int i = 0; i < cost.Length; i++) cost[i] = Unreachable;
            // Cubos en rueda: los costes son enteros pequeños y así no hace falta ordenar nada.
            List<int>[] wheel = new List<int>[MaxStep];
            for (int i = 0; i < MaxStep; i++) wheel[i] = new List<int>();
            int left = 0;
            // Se da por llegado en la carretera o el descampado que haya junto al destino.
            for (double reach = 6.0; reach <= 240.0 && left == 0; reach += 6.0)
                for (int row = Math.Max(0, (int)((y - reach) / World.CellSize)); row <= Math.Min(rows - 1, (int)((y + reach) / World.CellSize)); row++)
                    for (int column = Math.Max(0, (int)((x - reach) / World.CellSize)); column <= Math.Min(columns - 1, (int)((x + reach) / World.CellSize)); column++)
                    {
                        int cell = row * columns + column;
                        if (!main[cell]) continue;
                        cost[cell] = 0;
                        wheel[0].Add(cell);
                        left++;
                    }
            for (int now = 0; left > 0; now++)
            {
                List<int> bucket = wheel[now % MaxStep];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int cell = bucket[i];
                    left--;
                    if (cost[cell] != now) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        if ((links[cell] & 1 << k) == 0) continue;
                        int next = cell + DY[k] * columns + DX[k], g = now + (k % 2 == 1 ? step[next] * 1414 / 1000 : step[next]);
                        if (g >= cost[next]) continue;
                        cost[next] = g;
                        wheel[g % MaxStep].Add(next);
                        left++;
                    }
                }
                bucket.Clear();
            }
            return known[key] = new RoadRoute(cost);
        }

        /// <summary>Suelta la hoja de cálculo cuando ya no se esperan más destinos.</summary>
        internal void Tidy() { sheet = null; }

        /// <summary>La casilla siguiente hacia el destino, o la misma si ya está o no se puede ir.</summary>
        public int Next(RoadRoute cost, int cell)
        {
            int best = cell;
            for (int k = 0; k < 8; k++)
            {
                if ((links[cell] & 1 << k) == 0) continue;
                int next = cell + DY[k] * world.Columns + DX[k];
                if (cost[next] < cost[best]) best = next;
            }
            return best;
        }

        /// <summary>Casilla por la que se puede circular más cercana, a cuatro casillas como mucho; -1 si no hay.</summary>
        public int Near(int cell, RoadRoute cost)
        {
            if (cost[cell] != Unreachable) return cell;
            int columns = world.Columns, cx = cell % columns, cy = cell / columns, best = -1, nearest = 99;
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int nx = cx + dx, ny = cy + dy, d = dx * dx + dy * dy;
                    if (nx < 0 || ny < 0 || nx >= columns || ny >= world.Rows || d >= nearest || cost[ny * columns + nx] == Unreachable) continue;
                    nearest = d;
                    best = ny * columns + nx;
                }
            return best;
        }
    }
}
