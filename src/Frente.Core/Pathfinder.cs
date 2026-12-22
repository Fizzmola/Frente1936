using System;

namespace Frente.Core
{
    /// <summary>A* sobre la rejilla del escenario. Reutiliza memoria entre búsquedas.</summary>
    public sealed class Pathfinder
    {
        private readonly World world;
        private readonly double[] cost;
        private readonly double[] estimate;
        private readonly int[] parent;
        private readonly int[] stamp;
        private readonly int[] heap;
        private readonly int[] place;
        private int size;
        private int search;
        /// <summary>Rejilla de camiones (F03-026): casillas con más holgura y sin recargo de calle.</summary>
        private readonly bool truck;

        public Pathfinder(World world, bool truck = false)
        {
            this.world = world;
            this.truck = truck;
            int n = world.Columns * world.Rows;
            cost = new double[n];
            estimate = new double[n];
            parent = new int[n];
            stamp = new int[n];
            heap = new int[n + 1];
            place = new int[n];
            floodQueue = new int[n];
        }

        /// <summary>Celdas desde el origen (excluido) al destino, o un arreglo vacío si no hay camino. El reflejo
        /// (1 o -1) hace que los empates se resuelvan igual para los dos bandos.</summary>
        /// <summary>Recargo por casilla de calle. El mínimo sigue siendo 1, así que la estimación es válida. Con 1,8 los atacantes de Ofensiva daban demasiado rodeo (de 109-91 a 65-135).</summary>
        public const double StreetCost = 1.3;

        public int[] Find(int start, int goal, int mirror)
        {
            int columns = world.Columns;
            // Sin camino posible, A* recorría todo lo alcanzable (decenas de miles de casillas) para acabar
            // devolviendo vacío. Con las zonas conectadas a mano se responde lo mismo al momento.
            if (goal != start && !Reachable(start, goal)) return new int[0];
            search++;
            size = 0;
            Open(start, -1, 0.0, goal);
            while (size > 0)
            {
                int current = Pop();
                if (current == goal) return Trace(start, goal);
                int cx = current % columns;
                int cy = current / columns;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx * mirror;
                        int ny = cy + dy * mirror;
                        if (nx < 0 || ny < 0 || nx >= columns || ny >= world.Rows) continue;
                        int next = ny * columns + nx;
                        if (!Free(next)) continue;
                        bool diagonal = dx != 0 && dy != 0;
                        // Sin cortar esquinas.
                        if (!truck && world.Fine)
                        {
                            if (!world.Linked(current, dx * mirror, dy * mirror)) continue;
                        }
                        else if (diagonal && (!Free(cy * columns + nx) || !Free(ny * columns + cx))) continue;
                        // Cruzar calle abierta cuesta más que ir pegado a las fachadas (F02-013).
                        double g = cost[current] + (diagonal ? 1.41421356 : 1.0) * (!truck && world.IsStreet(next) ? StreetCost : 1.0);
                        if (stamp[next] != search || g < cost[next] - 1e-9) Open(next, current, g, goal);
                    }
                }
            }
            return new int[0];
        }

        private int[] region;
        private int regionVersion = -1;
        private readonly int[] floodQueue;

        /// <summary>Si el destino está en alguna zona libre que toca el origen (8 vecinas, sin mirar esquinas: nunca
        /// dice que no cuando A* encontraría camino).</summary>
        private bool Reachable(int start, int goal)
        {
            if (!Free(goal)) return false;
            if (regionVersion != world.Version) Flood();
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

        private void Flood()
        {
            int columns = world.Columns, rows = world.Rows, n = columns * rows;
            if (region == null) region = new int[n];
            for (int i = 0; i < n; i++) region[i] = -1;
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
            regionVersion = world.Version;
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
            double dx = Math.Abs(cell % world.Columns - goal % world.Columns);
            double dy = Math.Abs(cell / world.Columns - goal / world.Columns);
            estimate[cell] = g + Math.Max(dx, dy) + 0.41421356 * Math.Min(dx, dy);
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
}
