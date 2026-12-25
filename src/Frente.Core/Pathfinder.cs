using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>A* sobre la rejilla del escenario. Reutiliza memoria entre búsquedas.</summary>
    public sealed class Pathfinder
    {
        private readonly World world;
        private readonly double[] cost;
        private readonly double[] estimate;
        /// <summary>Lo que falta desde cada casilla hasta el destino: no cambia durante una búsqueda.</summary>
        private readonly double[] ahead;
        private readonly int[] parent;
        private readonly int[] stamp;
        private readonly int[] heap;
        private readonly int[] place;
        private int size;
        private int search;
        private readonly SearchNotebook book;
        /// <summary>Rejilla de camiones (F03-026): casillas con más holgura y sin recargo de calle.</summary>
        private readonly bool truck;

        public Pathfinder(World world, bool truck = false)
        {
            this.world = world;
            this.truck = truck;
            book = world.Notebook;
            cost = book.Cost;
            estimate = book.Estimate;
            ahead = book.Ahead;
            tasteColumns = world.Columns / TasteBlock + 1;
            tasteValue = new double[tasteColumns * (world.Rows / TasteBlock + 1)];
            tasteStamp = new int[tasteValue.Length];
            parent = book.Parent;
            stamp = book.Stamp;
            heap = book.Heap;
            place = book.Place;
            if (!truck && world.HasRelief) level = book.Level(world);
        }

        /// <summary>Altura de cada casilla, o null en terreno llano: a pie se prefiere rodear una cuesta fuerte.</summary>
        private readonly float[] level;
        public const double ClimbCost = 0.6;

        private double Climb(int from, int to)
        {
            return level == null ? 0.0 : ClimbCost * Math.Max(0.0, level[to] - level[from]);
        }

        /// <summary>Celdas desde el origen (excluido) al destino, o un arreglo vacío si no hay camino. El reflejo
        /// (1 o -1) hace que los empates se resuelvan igual para los dos bandos.</summary>
        /// <summary>Recargo por casilla de calle. El mínimo sigue siendo 1, así que la estimación es válida. Con 1,8 los atacantes de Ofensiva daban demasiado rodeo (de 109-91 a 65-135).</summary>
        public const double StreetCost = 1.3;

        /// <summary>Lado, en casillas, de las manzanas que cada soldado prefiere o evita, y el recargo máximo por evitarlas.</summary>
        private const int TasteBlock = 6;
        public const double TasteCost = 0.45;

        /// <summary>
        /// Con gusto propio cada casilla cuesta de media 1,22, no 1: estimar con 1 obligaba a abrir casi todo el mapa en
        /// cada ruta larga. La ruta puede salir hasta un 20 % más cara que la mejor, y sigue siendo la suya.
        /// </summary>
        private const double TastePull = 1.2;
        /// <summary>La vuelta solo se usa en rutas largas o encerradas: tira algo más. Salen de media un 3 % más largas.</summary>
        private const double BackPull = 1.35;
        private double pull = 1.0;

        /// <summary>Gusto de ruta: recargo fijo por manzana, distinto para cada 'taste'. Con el mismo gusto sale siempre
        /// la misma ruta, así que nadie cambia de idea a mitad de camino.</summary>
        private double Taste(int cell, int taste, int mirror)
        {
            // Girado para el otro bando: en un campo simétrico los dos eligen igual.
            if (mirror < 0) cell = world.Columns * world.Rows - 1 - cell;
            uint h = (uint)(cell % world.Columns / TasteBlock * 73856093) ^ (uint)(cell / world.Columns / TasteBlock * 19349663) ^ (uint)(taste * 83492791);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            return 1.0 + TasteCost * (h % 1000) / 1000.0;
        }

        private readonly int tasteColumns;
        private readonly double[] tasteValue;
        private readonly int[] tasteStamp;

        /// <summary>El mismo valor que Taste, calculado una sola vez por manzana y búsqueda.</summary>
        private double TasteAt(int x, int y, int cell, int taste, int mirror)
        {
            if (mirror < 0)
            {
                x = world.Columns - 1 - x;
                y = world.Rows - 1 - y;
            }
            int block = y / TasteBlock * tasteColumns + x / TasteBlock;
            if (tasteStamp[block] != search)
            {
                tasteStamp[block] = search;
                tasteValue[block] = Taste(cell, taste, mirror);
            }
            return tasteValue[block];
        }

        /// <summary>Lo que falta por manzanas de 16 m hasta el destino, en las rutas largas de un mapa enorme.</summary>
        private float[] orienta;
        private const int LongRoute = 120, GuidedLimit = 90000;
        private const double GuidedPull = 1.5;

        /// <summary>Casillas abiertas desde que se creó: mide el trabajo hecho sin mirar el reloj, para poder repartirlo.</summary>
        public long Visited { get; private set; }

        public int[] Find(int start, int goal, int mirror, int taste = 0)
        {
            // Sin camino posible, A* recorría todo lo alcanzable (decenas de miles de casillas) para acabar
            // devolviendo vacío. Con las zonas conectadas a mano se responde lo mismo al momento.
            if (goal != start && !Reachable(start, goal)) return new int[0];
            // Un destino al fondo de un recinto obliga a abrir medio mapa antes de dar con su entrada. Buscando desde el
            // destino se sale por ella enseguida: si la ida se alarga, se deja y se hace la vuelta.
            // Una ruta larga que tropieza con un cortado abría 200.000 casillas buscando por dónde rodearlo.
            Grueso coarse = truck ? null : world.Grueso;
            int columns = world.Columns;
            if (coarse != null && Math.Max(Math.Abs(start % columns - goal % columns), Math.Abs(start / columns - goal / columns)) > LongRoute) orienta = coarse.Hasta(goal);
            int[] path = Forward(start, goal, mirror, taste);
            orienta = null;
            return path ?? Backward(start, goal, mirror, taste);
        }

        private const int ForwardLimit = 30000, VastLimit = 12000;
        /// <summary>Mapas enormes (Arén, 251.000 casillas): la búsqueda se recorta a cambio de rutas algo peores. En los demás no
        /// hace falta, y cambiar sus rutas descompensaba los combates ya ajustados.</summary>
        private const int VastCells = 200000;
        private bool Vast { get { return cost.Length > VastCells; } }

        /// <summary>La misma búsqueda del destino al origen, con el coste de cada paso en su sentido real.</summary>
        private int[] Backward(int start, int goal, int mirror, int taste)
        {
            int columns = world.Columns;
            search = ++book.Search;
            size = 0;
            bool vast = Vast;
            pull = taste > 0 ? vast ? BackPull : TastePull : 1.0;
            Open(goal, -1, 0.0, start);
            while (size > 0)
            {
                int current = Pop();
                Visited++;
                if (current == start)
                {
                    int length = 0;
                    for (int c = start; c != goal; c = parent[c]) length++;
                    int[] path = new int[length];
                    for (int c = start, i = 0; c != goal; i++) path[i] = c = parent[c];
                    return path;
                }
                int cx = current % columns, cy = current / columns;
                double enter = (!truck && world.IsStreet(current) ? StreetCost : 1.0) * (taste > 0 ? TasteAt(cx, cy, current, taste, mirror) : 1.0);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx * mirror, ny = cy + dy * mirror;
                        if (nx < 0 || ny < 0 || nx >= columns || ny >= world.Rows) continue;
                        int next = ny * columns + nx;
                        if (next != start && !Free(next)) continue;
                        bool diagonal = dx != 0 && dy != 0;
                        if (!truck && world.Fine)
                        {
                            if (!world.Linked(next, -dx * mirror, -dy * mirror)) continue;
                        }
                        else if (diagonal && (!Free(cy * columns + nx) || !Free(ny * columns + cx))) continue;
                        double g = cost[current] + (diagonal ? 1.41421356 : 1.0) * enter + Climb(next, current);
                        // Una casilla ya recorrida (place 0) no se reabre: con la estimación aumentada eso llegaba a repasar el mapa
                        // varias veces por una mejora mínima.
                        if (stamp[next] != search || (!vast || place[next] > 0) && g < cost[next] - 1e-9) Open(next, current, g, start);
                    }
            }
            return new int[0];
        }

        /// <summary>A* de ida. Null si pasa del límite sin llegar.</summary>
        private int[] Forward(int start, int goal, int mirror, int taste)
        {
            int columns = world.Columns, rows = world.Rows;
            bool linked = !truck && world.Fine, vast = Vast;
            int limit = orienta != null ? GuidedLimit : vast ? VastLimit : ForwardLimit;
            int opened = 0;
            search = ++book.Search;
            size = 0;
            pull = orienta != null ? GuidedPull : taste > 0 ? TastePull : 1.0;
            Open(start, -1, 0.0, goal);
            while (size > 0)
            {
                int current = Pop();
                Visited++;
                if (current == goal) return Trace(start, goal);
                if (++opened > limit) return null;
                int cx = current % columns;
                int cy = current / columns;
                int links = linked ? world.LinksOf(current) : 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx * mirror;
                        int ny = cy + dy * mirror;
                        if (nx < 0 || ny < 0 || nx >= columns || ny >= rows) continue;
                        if (linked)
                        {
                            int k = (dy * mirror + 1) * 3 + dx * mirror + 1;
                            if ((links & (1 << (k > 4 ? k - 1 : k))) == 0) continue;
                        }
                        int next = ny * columns + nx;
                        bool seen = stamp[next] == search;
                        // Ningún paso cuesta menos que esto: si ni así mejora, no hace falta calcular el resto.
                        if (seen && (vast && place[next] == 0 || cost[current] + 1.0 >= cost[next])) continue;
                        if (!Free(next)) continue;
                        bool diagonal = dx != 0 && dy != 0;
                        // Sin cortar esquinas.
                        if (!linked && diagonal && (!Free(cy * columns + nx) || !Free(ny * columns + cx))) continue;
                        // Cruzar calle abierta cuesta más que ir pegado a las fachadas (F02-013).
                        double g = cost[current] + (diagonal ? 1.41421356 : 1.0) * (!truck && world.IsStreet(next) ? StreetCost : 1.0) * (taste > 0 ? TasteAt(nx, ny, next, taste, mirror) : 1.0) + Climb(current, next);
                        if (!seen || g < cost[next] - 1e-9) Open(next, current, g, goal);
                    }
                }
            }
            return new int[0];
        }

        /// <summary>Mide lo que se anda desde una casilla a las de alrededor, hasta ese límite en casillas. Se consulta con Walk.</summary>
        public void Survey(int start, double limit)
        {
            search = ++book.Search;
            size = 0;
            pull = 1.0;
            Open(start, -1, 0.0, start);
            while (size > 0)
            {
                int current = Pop();
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int next = Step(current, dx, dy);
                        if (next < 0) continue;
                        double g = cost[current] + (dx != 0 && dy != 0 ? 1.41421356 : 1.0);
                        if (g <= limit && (stamp[next] != search || g < cost[next] - 1e-9)) Open(next, current, g, start);
                    }
            }
        }

        /// <summary>Metros andando hasta esa casilla según el último Survey, o -1 si queda fuera de su límite.</summary>
        public double Walk(int cell)
        {
            return stamp[cell] == search ? cost[cell] * World.CellSize : -1.0;
        }

        /// <summary>Casilla vecina a la que se puede dar el paso, o -1.</summary>
        private int Step(int cell, int dx, int dy)
        {
            int nx = cell % world.Columns + dx, ny = cell / world.Columns + dy;
            if (nx < 0 || ny < 0 || nx >= world.Columns || ny >= world.Rows) return -1;
            int next = ny * world.Columns + nx;
            if (!Free(next)) return -1;
            if (!truck && world.Fine) return world.Linked(cell, dx, dy) ? next : -1;
            return dx != 0 && dy != 0 && (!Free(cell + dx) || !Free(cell + dy * world.Columns)) ? -1 : next;
        }

        private int[] region;
        private int regionVersion = -1;

        /// <summary>Si el destino está en alguna zona libre que toca el origen (8 vecinas, sin mirar esquinas: nunca
        /// dice que no cuando A* encontraría camino).</summary>
        private bool Reachable(int start, int goal)
        {
            if (!Free(goal)) return false;
            // En un pueblo de rejilla fina, lo libre es justo lo que se comunica entre sí (World.SealPockets): no hay nada que recorrer.
            if (!truck && world.Fine)
            {
                if (Free(start)) return true;
                for (int k = 0; k < 9; k++)
                {
                    int i = start % world.Columns + k % 3 - 1, j = start / world.Columns + k / 3 - 1;
                    if (i >= 0 && j >= 0 && i < world.Columns && j < world.Rows && Free(j * world.Columns + i)) return true;
                }
                return false;
            }
            if (regionVersion != Changes) Flood();
            int target = region[goal];
            if (Free(start) && region[start] == target) return true;
            int columns = world.Columns;
            int sx = start % columns, sy = start / columns;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = sx + dx, ny = sy + dy;
                    if (nx < 0 || ny < 0 || nx >= columns || ny >= world.Rows) continue;
                    int n = ny * columns + nx;
                    if (Free(n) && region[n] == target) return true;
                }
            return false;
        }

        /// <summary>A un camión solo le importa lo que cambia para los camiones.</summary>
        private int Changes { get { return truck && world.Fine ? world.TruckVersion : world.Version; } }

        /// <summary>Deja hecha la cuenta de zonas, para que no caiga en el primer paso.</summary>
        internal void Warm() { if (regionVersion != Changes) Flood(); }

        private void Flood()
        {
            int columns = world.Columns, rows = world.Rows, n = columns * rows;
            if (region == null) region = new int[n];
            for (int i = 0; i < n; i++) region[i] = -1;
            int[] floodQueue = new int[n];
            int next = 0;
            for (int seed = 0; seed < n; seed++)
            {
                if (region[seed] >= 0 || !Free(seed)) continue;
                int head = 0, tail = 0;
                floodQueue[tail++] = seed;
                region[seed] = next;
                while (head < tail)
                {
                    int c = floodQueue[head++];
                    int cx = c % columns, cy = c / columns;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= columns || ny >= rows) continue;
                            int m = ny * columns + nx;
                            if (region[m] >= 0 || !Free(m)) continue;
                            region[m] = next;
                            floodQueue[tail++] = m;
                        }
                }
                next++;
            }
            regionVersion = Changes;
        }

        private bool Free(int cell)
        {
            return truck ? world.IsTruckFree(cell) : world.IsFree(cell);
        }

        private void Open(int cell, int from, double g, int goal)
        {
            bool known = stamp[cell] == search;
            stamp[cell] = search;
            parent[cell] = from;
            cost[cell] = g;
            if (!known)
            {
                double dx = Math.Abs(cell % world.Columns - goal % world.Columns);
                double dy = Math.Abs(cell / world.Columns - goal / world.Columns);
                double left = Math.Max(dx, dy) + 0.41421356 * Math.Min(dx, dy);
                ahead[cell] = pull * (orienta != null ? Math.Max(left, world.Grueso.Falta(orienta, cell)) : left);
            }
            estimate[cell] = g + ahead[cell];
            if (!known || place[cell] == 0)
            {
                size++;
                heap[size] = cell;
                place[cell] = size;
            }
            Rise(place[cell]);
        }

        private int Pop()
        {
            int top = heap[1];
            place[top] = 0;
            int last = heap[size];
            size--;
            if (size > 0)
            {
                heap[1] = last;
                place[last] = 1;
                Sink(1);
            }
            return top;
        }

        private void Rise(int i)
        {
            int cell = heap[i];
            while (i > 1 && estimate[heap[i / 2]] > estimate[cell])
            {
                heap[i] = heap[i / 2];
                place[heap[i]] = i;
                i = i / 2;
            }
            heap[i] = cell;
            place[cell] = i;
        }

        private void Sink(int i)
        {
            int cell = heap[i];
            while (i * 2 <= size)
            {
                int child = i * 2;
                if (child < size && estimate[heap[child + 1]] < estimate[heap[child]]) child++;
                if (estimate[heap[child]] >= estimate[cell]) break;
                heap[i] = heap[child];
                place[heap[i]] = i;
                i = child;
            }
            heap[i] = cell;
            place[cell] = i;
        }

        private int[] Trace(int start, int goal)
        {
            int length = 0;
            for (int c = goal; c != start; c = parent[c]) length++;
            int[] path = new int[length];
            int at = length - 1;
            for (int c = goal; c != start; c = parent[c])
            {
                path[at] = c;
                at--;
            }
            return path;
        }
    }

    /// <summary>
    /// Las hojas de cálculo de las búsquedas de un mapa. Las comparten todos sus buscadores, que nunca trabajan a la vez: en
    /// el mapa grande cada juego ocupa 130 MB. El número de búsqueda es común, así que nadie lee lo que apuntó otro.
    /// </summary>
    internal sealed class SearchNotebook
    {
        public readonly double[] Cost, Estimate, Ahead;
        public readonly int[] Parent, Stamp, Heap, Place;
        public int Search;
        private float[] level;

        public SearchNotebook(int n)
        {
            Cost = new double[n];
            Estimate = new double[n];
            Ahead = new double[n];
            Parent = new int[n];
            Stamp = new int[n];
            Heap = new int[n + 1];
            Place = new int[n];
        }

        public float[] Level(World world)
        {
            if (level != null) return level;
            float[] made = new float[Place.Length];
            for (int i = 0; i < made.Length; i++) made[i] = (float)world.Soil(world.CellX(i), world.CellY(i));
            return level = made;
        }
    }

    /// <summary>
    /// El mapa por manzanas de 8 casillas: de cuál a cuál se pasa andando. Solo orienta la búsqueda; la ruta la sigue dando el
    /// mapa fino, así que un error aquí cuesta tiempo, no un camino imposible.
    /// </summary>
    internal sealed class Grueso
    {
        private const int Lado = 8, Recuerdo = 96;
        private readonly int columns, wide, high;
        private readonly bool[] right, down;
        private readonly Dictionary<int, float[]> hechas = new Dictionary<int, float[]>();

        public Grueso(World world)
        {
            columns = world.Columns;
            wide = (world.Columns + Lado - 1) / Lado;
            high = (world.Rows + Lado - 1) / Lado;
            right = new bool[wide * high];
            down = new bool[wide * high];
            for (int y = 0; y < world.Rows; y++)
                for (int x = 0; x < world.Columns; x++)
                {
                    int cell = y * world.Columns + x, block = y / Lado * wide + x / Lado;
                    if (!world.IsFree(cell)) continue;
                    if (x % Lado == Lado - 1 && x + 1 < world.Columns && world.IsFree(cell + 1) && (!world.Fine || world.Linked(cell, 1, 0))) right[block] = true;
                    if (y % Lado == Lado - 1 && y + 1 < world.Rows && world.IsFree(cell + world.Columns) && (!world.Fine || world.Linked(cell, 0, 1))) down[block] = true;
                }
        }

        private bool Pasa(int block, int dx, int dy)
        {
            return dx > 0 ? right[block] : dx < 0 ? right[block - 1] : dy > 0 ? down[block] : down[block - wide];
        }

        /// <summary>Distancia en casillas de cada manzana a la del destino. Se guardan las últimas.</summary>
        public float[] Hasta(int goal)
        {
            int target = goal / columns / Lado * wide + goal % columns / Lado;
            float[] far;
            if (hechas.TryGetValue(target, out far)) return far;
            if (hechas.Count >= Recuerdo) hechas.Clear();
            far = new float[wide * high];
            for (int i = 0; i < far.Length; i++) far[i] = float.PositiveInfinity;
            // Cola circular: los costes son casi iguales, así que cada manzana se repasa pocas veces.
            Queue<int> queue = new Queue<int>();
            far[target] = 0f;
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                int at = queue.Dequeue(), x = at % wide, y = at / wide;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0 || x + dx < 0 || y + dy < 0 || x + dx >= wide || y + dy >= high) continue;
                        if (dx == 0 || dy == 0) { if (!Pasa(at, dx, dy)) continue; }
                        // En diagonal, por las dos esquinas.
                        else if (!Pasa(at, dx, 0) || !Pasa(at + dx, 0, dy) || !Pasa(at, 0, dy) || !Pasa(at + dy * wide, dx, 0)) continue;
                        int next = at + dy * wide + dx;
                        float d = far[at] + (dx == 0 || dy == 0 ? Lado : Lado * 1.41421356f);
                        if (d >= far[next] - 0.01f) continue;
                        far[next] = d;
                        queue.Enqueue(next);
                    }
            }
            hechas[target] = far;
            return far;
        }

        /// <summary>Casillas que faltan desde esa, pasando por el centro de la mejor manzana vecina.</summary>
        public double Falta(float[] far, int cell)
        {
            int cx = cell % columns, cy = cell / columns, x = cx / Lado, y = cy / Lado;
            double best = double.PositiveInfinity;
            for (int by = Math.Max(0, y - 1); by <= Math.Min(high - 1, y + 1); by++)
                for (int bx = Math.Max(0, x - 1); bx <= Math.Min(wide - 1, x + 1); bx++)
                {
                    float d = far[by * wide + bx];
                    if (float.IsPositiveInfinity(d)) continue;
                    double dx = Math.Abs(cx - bx * Lado - (Lado - 1) / 2.0), dy = Math.Abs(cy - by * Lado - (Lado - 1) / 2.0);
                    best = Math.Min(best, d + Math.Max(dx, dy) + 0.41421356 * Math.Min(dx, dy));
                }
            return double.IsPositiveInfinity(best) ? 0.0 : best;
        }
    }
}
