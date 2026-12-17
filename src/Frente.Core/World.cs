using System;

namespace Frente.Core
{
    public sealed class Obstacle
    {
        public readonly double X0;
        public readonly double Y0;
        public readonly double X1;
        public readonly double Y1;
        /// <summary>Alto: tapa la vista. Bajo: solo protege.</summary>
        public readonly bool Tall;

        public Obstacle(double x0, double y0, double x1, double y1, bool tall)
        {
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            Tall = tall;
        }

        /// <summary>Fracción del segmento en la que entra en la caja, o 2 si no la toca.</summary>
        public double Enter(double ax, double ay, double bx, double by)
        {
            return Enter(ax, ay, bx, by, 0.0);
        }

        public double Enter(double ax, double ay, double bx, double by, double margin)
        {
            double left = X0 - margin;
            double right = X1 + margin;
            double top = Y0 - margin;
            double bottom = Y1 + margin;
            // La mayoría de las cajas están lejos: se descartan sin dividir.
            if ((ax < left && bx < left) || (ax > right && bx > right) || (ay < top && by < top) || (ay > bottom && by > bottom)) return 2.0;
            double dx = bx - ax;
            double dy = by - ay;
            double t0 = 0.0;
            double t1 = 1.0;
            if (Math.Abs(dx) < 1e-9)
            {
                if (ax < left || ax > right) return 2.0;
            }
            else
            {
                double p = (left - ax) / dx;
                double q = (right - ax) / dx;
                t0 = Math.Max(t0, Math.Min(p, q));
                t1 = Math.Min(t1, Math.Max(p, q));
            }
            if (Math.Abs(dy) < 1e-9)
            {
                if (ay < top || ay > bottom) return 2.0;
            }
            else
            {
                double p = (top - ay) / dy;
                double q = (bottom - ay) / dy;
                t0 = Math.Max(t0, Math.Min(p, q));
                t1 = Math.Min(t1, Math.Max(p, q));
            }
            return t0 <= t1 ? t0 : 2.0;
        }
    }

    public sealed class Sector
    {
        public readonly string Name;
        public readonly double X;
        public readonly double Y;
        public readonly double Radius;
        /// <summary>-1 neutral, 0 o 1 según el bando.</summary>
        public int Owner = -1;
        /// <summary>De -1 (bando 0) a 1 (bando 1).</summary>
        public double Control = 0.0;
        /// <summary>Si ahora se puede disputar. En una ofensiva, solo los de la fase actual.</summary>
        public bool Active = true;

        public Sector(string name, double x, double y, double radius)
        {
            Name = name;
            X = x;
            Y = y;
            Radius = radius;
        }

        public bool Contains(double x, double y)
        {
            double dx = x - X;
            double dy = y - Y;
            return dx * dx + dy * dy <= Radius * Radius;
        }
    }

    /// <summary>Escenario plano: geometría, sectores y consultas. No conoce a los soldados.</summary>
    public sealed class World
    {
        public const double CellSize = 2.0;
        public const double BodyRadius = 0.4;

        public readonly double Width;
        public readonly double Height;
        public readonly Obstacle[] Obstacles;
        public readonly Sector[] Sectors;
        /// <summary>Solo los que tapan la vista.</summary>
        private readonly Obstacle[] tall;
        /// <summary>Obstáculos cercanos a cada zona del mapa, para no recorrerlos todos.</summary>
        private readonly Obstacle[][] zones;
        private const double ZoneSize = 8.0;
        private readonly int zoneColumns;
        private readonly int zoneRows;
        /// <summary>Posición de la base de cada bando. Puede cambiar entre fases.</summary>
        public readonly double[] BaseX;
        public readonly int Columns;
        public readonly int Rows;
        private readonly bool[] blocked;
        private readonly bool[] nearObstacle;
        /// <summary>Calle: suelo libre entre edificios, sin nada al lado que proteja. Es geometría del mapa, la conoce todo el mundo.</summary>
        private readonly bool[] street;
        private const double StreetReach = 10.0;

        public World(double width, double height, Obstacle[] obstacles, Sector[] sectors)
        {
            Width = width;
            Height = height;
            Obstacles = obstacles;
            Sectors = sectors;
            BaseX = new double[] { 10.0, width - 10.0 };
            Columns = (int)(width / CellSize);
            Rows = (int)(height / CellSize);
            int tallCount = 0;
            foreach (Obstacle o in obstacles)
            {
                if (o.Tall) tallCount++;
            }
            tall = new Obstacle[tallCount];
            int next = 0;
            foreach (Obstacle o in obstacles)
            {
                if (!o.Tall) continue;
                tall[next] = o;
                next++;
            }
            zoneColumns = (int)(width / ZoneSize) + 1;
            zoneRows = (int)(height / ZoneSize) + 1;
            zones = new Obstacle[zoneColumns * zoneRows][];
            for (int z = 0; z < zones.Length; z++) zones[z] = NearZone(z % zoneColumns, z / zoneColumns);
            blocked = new bool[Columns * Rows];
            nearObstacle = new bool[Columns * Rows];
            for (int cell = 0; cell < blocked.Length; cell++)
            {
                double x = CellX(cell);
                double y = CellY(cell);
                foreach (Obstacle o in obstacles)
                {
                    if (Inside(o, x, y, 0.9)) blocked[cell] = true;
                    if (Inside(o, x, y, 2.6)) nearObstacle[cell] = true;
                }
            }
            street = new bool[Columns * Rows];
            for (int cell = 0; cell < street.Length; cell++)
            {
                if (blocked[cell] || nearObstacle[cell]) continue;
                double x = CellX(cell);
                double y = CellY(cell);
                foreach (Obstacle o in tall)
                {
                    if (Inside(o, x, y, StreetReach))
                    {
                        street[cell] = true;
                        break;
                    }
                }
            }
        }

        private static bool Inside(Obstacle o, double x, double y, double margin)
        {
            return x > o.X0 - margin && x < o.X1 + margin && y > o.Y0 - margin && y < o.Y1 + margin;
        }

        public int CellAt(double x, double y)
        {
            int cx = Math.Max(0, Math.Min(Columns - 1, (int)(x / CellSize)));
            int cy = Math.Max(0, Math.Min(Rows - 1, (int)(y / CellSize)));
            return cy * Columns + cx;
        }

        public double CellX(int cell)
        {
            return (cell % Columns + 0.5) * CellSize;
        }

        public double CellY(int cell)
        {
            return (cell / Columns + 0.5) * CellSize;
        }

        public bool IsFree(int cell)
        {
            return !blocked[cell];
        }

        public bool IsCoverCell(int cell)
        {
            return !blocked[cell] && nearObstacle[cell];
        }

        public bool IsStreet(int cell)
        {
            return street[cell];
        }

        public bool Collides(double x, double y)
        {
            if (x < BodyRadius || y < BodyRadius || x > Width - BodyRadius || y > Height - BodyRadius) return true;
            foreach (Obstacle o in Obstacles)
            {
                if (Inside(o, x, y, BodyRadius)) return true;
            }
            return false;
        }

        /// <summary>Distancia hasta el primer muro en una dirección, con un máximo.</summary>
        public double Reach(double x, double y, double ux, double uy, double limit)
        {
            double nearest = 1.0;
            foreach (Obstacle o in Obstacles)
            {
                if (o.Tall) nearest = Math.Min(nearest, o.Enter(x, y, x + ux * limit, y + uy * limit, 0.0));
            }
            return nearest * limit;
        }

        public bool LineOfSight(double ax, double ay, double bx, double by)
        {
            foreach (Obstacle o in tall)
            {
                if (o.Enter(ax, ay, bx, by) <= 1.0) return false;
            }
            return true;
        }

        /// <summary>Protección de 'p' frente a 't' en sus 3 m más próximos: 0 ninguna, 1 baja, 2 alta.</summary>
        private int Zone(double x, double y)
        {
            int column = Math.Max(0, Math.Min(zoneColumns - 1, (int)(x / ZoneSize)));
            int row = Math.Max(0, Math.Min(zoneRows - 1, (int)(y / ZoneSize)));
            return row * zoneColumns + column;
        }

        private Obstacle[] NearZone(int column, int row)
        {
            int count = 0;
            for (int pass = 0; ; pass++)
            {
                Obstacle[] list = new Obstacle[count];
                count = 0;
                foreach (Obstacle o in Obstacles)
                {
                    if (o.X1 < column * ZoneSize - 3.1 || o.X0 > (column + 1) * ZoneSize + 3.1) continue;
                    if (o.Y1 < row * ZoneSize - 3.1 || o.Y0 > (row + 1) * ZoneSize + 3.1) continue;
                    if (pass > 0) list[count] = o;
                    count++;
                }
                if (pass > 0) return list;
            }
        }

        public int CoverAgainst(double px, double py, double tx, double ty)
        {
            double dx = tx - px;
            double dy = ty - py;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < 0.01) return 0;
            double reach = Math.Min(1.0, 3.0 / distance);
            int best = 0;
            foreach (Obstacle o in zones[Zone(px, py)])
            {
                if (o.Enter(px, py, px + dx * reach, py + dy * reach) <= 1.0)
                {
                    best = Math.Max(best, o.Tall ? 2 : 1);
                }
            }
            return best;
        }

        /// <summary>Indica si un cuerpo cabe en línea recta entre dos puntos.</summary>
        public bool WalkableLine(double ax, double ay, double bx, double by)
        {
            foreach (Obstacle o in Obstacles)
            {
                if (o.Enter(ax, ay, bx, by, BodyRadius + 0.1) <= 1.0) return false;
            }
            return true;
        }

        /// <summary>Celda libre más próxima, buscando en anillos.</summary>
        public int NearestFree(double x, double y, int mirror)
        {
            int origin = CellAt(x, y);
            int cx = origin % Columns;
            int cy = origin / Columns;
            for (int ring = 0; ring < Columns; ring++)
            {
                int best = -1;
                double bestDistance = 1e18;
                for (int dj = -ring; dj <= ring; dj++)
                {
                    for (int di = -ring; di <= ring; di++)
                    {
                        if (Math.Max(Math.Abs(di), Math.Abs(dj)) != ring) continue;
                        int i = cx + di * mirror;
                        int j = cy + dj * mirror;
                        if (i < 0 || j < 0 || i >= Columns || j >= Rows) continue;
                        int cell = j * Columns + i;
                        if (blocked[cell]) continue;
                        double dx = CellX(cell) - x;
                        double dy = CellY(cell) - y;
                        double d = dx * dx + dy * dy;
                        if (d < bestDistance)
                        {
                            bestDistance = d;
                            best = cell;
                        }
                    }
                }
                if (best >= 0) return best;
            }
            return origin;
        }
    }

    /// <summary>Campo de pruebas abstracto, con simetría de 180 grados para no favorecer a nadie.</summary>
    public static class TestField
    {
        public const double Width = 240.0;
        public const double Height = 160.0;

        public static World Create()
        {
            // x, y, ancho, alto, 1 = muro alto. La otra mitad se obtiene girando 180 grados.
            double[] half = new double[] {
                34, 24, 8, 2, 0,     36, 60, 2, 12, 1,    32, 104, 10, 2, 0,   38, 132, 2, 10, 1,
                54, 14, 2, 10, 1,    52, 40, 12, 2, 0,    56, 78, 2, 8, 1,     50, 92, 2, 10, 0,
                58, 118, 10, 2, 0,   54, 142, 8, 2, 0,    74, 26, 2, 12, 0,    72, 54, 10, 8, 1,
                78, 84, 10, 2, 0,    70, 104, 2, 10, 1,   76, 128, 12, 8, 1,   92, 12, 10, 2, 0,
                94, 36, 2, 10, 1,    96, 66, 2, 10, 0,    94, 96, 8, 2, 0,     98, 112, 2, 10, 0,
                96, 144, 10, 2, 0,   108, 24, 8, 2, 0,    112, 50, 4, 8, 1,    106, 74, 2, 8, 0,
                112, 86, 8, 2, 0,    108, 122, 2, 8, 0,   114, 136, 6, 2, 0,   114, 14, 4, 4, 1,
                // Muros entre sectores: quien ataca uno no recibe fuego de los otros dos.
                100, 54, 12, 2, 1,   126, 54, 14, 2, 1
            };
            int count = half.Length / 5;
            Obstacle[] obstacles = new Obstacle[count * 2];
            for (int i = 0; i < count; i++)
            {
                double x = half[i * 5];
                double y = half[i * 5 + 1];
                double w = half[i * 5 + 2];
                double h = half[i * 5 + 3];
                bool tall = half[i * 5 + 4] > 0.5;
                obstacles[i] = new Obstacle(x, y, x + w, y + h, tall);
                obstacles[count + i] = new Obstacle(Width - x - w, Height - y - h, Width - x, Height - y, tall);
            }
            Sector[] sectors = new Sector[] {
                new Sector("A", 120, 32, 14), new Sector("B", 120, 80, 14), new Sector("C", 120, 128, 14)
            };
            return new World(Width, Height, obstacles, sectors);
        }
    }
}
