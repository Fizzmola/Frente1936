using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>
    /// Edificio con su planta real, girada y con los lados que tenga ('solar', 'casa' y 'pasadizo' del escenario).
    /// Macizo si no tiene puerta. Con puerta es una casa hueca: el núcleo ve sus muros, de 0,4 m hacia dentro.
    /// Un pasadizo solo tiene volumen a la altura del primer piso: se dibuja, pero no estorba.
    /// Un soportal es macizo menos una franja abierta en su fachada, con pilares entre los arcos.
    /// </summary>
    public sealed class Planta
    {
        public const double WallThickness = 0.4;
        /// <summary>Hueco de la puerta: caben dos cuerpos y queda margen para el buscador de caminos.</summary>
        public const double DoorWidth = 1.9;
        public static readonly string[] Styles = { "mamposteria", "revoco", "ocre", "blanco", "silleria", "campanario", "corral", "almagre", "cochera", "escuela", "nave" };
        /// <summary>Lado del pilar de un soportal, en metros a lo largo de la fachada y hacia dentro.</summary>
        public const double Pillar = 0.8;

        /// <summary>solar, casa, pasadizo o soportal.</summary>
        public readonly string Kind;
        public readonly string Style;
        public readonly double Eaves;
        public readonly double[] Points;
        /// <summary>Lado de la puerta (0 a n-1) y metros desde el primer vértice del lado hasta su centro. -1 si es maciza. En un soportal, el lado de los arcos.</summary>
        public readonly int DoorEdge;
        public readonly double DoorOffset;
        /// <summary>Solo en un soportal: arcos de la fachada y fondo de la franja abierta.</summary>
        public readonly int Arches;
        public readonly double Depth;
        /// <summary>Remate de los arcos, que solo cambia el dibujo: "" medio punto, "apuntado" o "dintel" (viga recta).</summary>
        public string Shape = "";
        public static readonly string[] Shapes = { "apuntado", "dintel" };
        public readonly double X0, Y0, X1, Y1;

        public Planta(string style, double eaves, double[] points, int front, int arches, double depth) : this("soportal", style, eaves, points, front, 0.0)
        {
            Arches = arches;
            Depth = depth;
        }

        /// <summary>Los puntos quedan siempre con el interior a la izquierda de cada lado, en ejes x este e y sur.</summary>
        public Planta(string kind, string style, double eaves, double[] points, int doorEdge, double doorOffset)
        {
            Kind = kind;
            Style = style;
            Eaves = eaves;
            Points = points;
            DoorEdge = doorEdge;
            DoorOffset = doorOffset;
            X0 = Y0 = double.MaxValue;
            X1 = Y1 = double.MinValue;
            for (int i = 0; i < points.Length; i += 2)
            {
                X0 = Math.Min(X0, points[i]);
                X1 = Math.Max(X1, points[i]);
                Y0 = Math.Min(Y0, points[i + 1]);
                Y1 = Math.Max(Y1, points[i + 1]);
            }
        }

        public bool Arcade { get { return Kind.Equals("soportal"); } }
        public bool Hollow { get { return DoorEdge >= 0 && !Arcade; } }
        public int Sides { get { return Points.Length / 2; } }

        public bool Contains(double x, double y)
        {
            return x > X0 && x < X1 && y > Y0 && y < Y1 && Polygon.Contains(Points, x, y);
        }

        /// <summary>Extremos de un lado y su dirección unidad: ax, ay, ux, uy, largo.</summary>
        public double[] Side(int i)
        {
            int j = (i + 1) % Sides;
            double ax = Points[i * 2], ay = Points[i * 2 + 1];
            double dx = Points[j * 2] - ax, dy = Points[j * 2 + 1] - ay;
            double l = Math.Sqrt(dx * dx + dy * dy);
            return new[] { ax, ay, dx / l, dy / l, l };
        }

        /// <summary>Punto junto a la puerta: 'depth' metros hacia dentro (o hacia fuera si es negativo).</summary>
        public double[] AtDoor(double depth)
        {
            double[] s = Side(DoorEdge);
            return new[] { s[0] + s[2] * DoorOffset - s[3] * depth, s[1] + s[3] * DoorOffset + s[2] * depth };
        }

        /// <summary>Lo que el núcleo ve: la planta entera, sus muros con el hueco de la puerta, o nada.</summary>
        public Obstacle[] Bodies()
        {
            if (Kind.Equals("pasadizo")) return new Obstacle[0];
            if (Arcade) return ArcadeBodies();
            if (!Hollow) return new[] { new Obstacle(Points, true) };
            List<Obstacle> walls = new List<Obstacle>();
            for (int i = 0; i < Sides; i++)
            {
                double length = Side(i)[4];
                if (i != DoorEdge)
                {
                    walls.Add(Wall(i, 0.0, length));
                    continue;
                }
                double a = DoorOffset - DoorWidth / 2.0, b = DoorOffset + DoorWidth / 2.0;
                if (a > 0.02) walls.Add(Wall(i, 0.0, a));
                if (b < length - 0.02) walls.Add(Wall(i, b, length));
            }
            return walls.ToArray();
        }

        /// <summary>La parte maciza de un soportal: lo que queda por detrás de la franja abierta.</summary>
        public double[] BehindArcade()
        {
            double[] s = Side(DoorEdge);
            return Polygon.Cut(Points, s[0] - s[3] * Depth, s[1] + s[2] * Depth, s[2], s[3]);
        }

        private Obstacle[] ArcadeBodies()
        {
            List<Obstacle> bodies = new List<Obstacle> { new Obstacle(BehindArcade(), true) };
            double[] s = Side(DoorEdge);
            for (int i = 0; i <= Arches; i++)
            {
                double c = Pillar / 2.0 + (s[4] - Pillar) * i / Arches;
                double ax = s[0] + s[2] * (c - Pillar / 2.0), ay = s[1] + s[3] * (c - Pillar / 2.0), bx = ax + s[2] * Pillar, by = ay + s[3] * Pillar;
                double nx = -s[3] * Pillar, ny = s[2] * Pillar;
                bodies.Add(new Obstacle(new[] { ax, ay, bx, by, bx + nx, by + ny, ax + nx, ay + ny }, true));
            }
            // Los dos testeros van cerrados.
            int next = (DoorEdge + 1) % Sides, last = (DoorEdge + Sides - 1) % Sides;
            double after = Side(next)[4], before = Side(last)[4];
            bodies.Add(Wall(next, 0.0, Math.Min(Depth, after)));
            bodies.Add(Wall(last, Math.Max(0.0, before - Depth), before));
            return bodies.ToArray();
        }

        private Obstacle Wall(int side, double from, double to)
        {
            double[] s = Side(side);
            double nx = -s[3] * WallThickness, ny = s[2] * WallThickness;
            double ax = s[0] + s[2] * from, ay = s[1] + s[3] * from, bx = s[0] + s[2] * to, by = s[1] + s[3] * to;
            return new Obstacle(new[] { ax, ay, bx, by, bx + nx, by + ny, ax + nx, ay + ny }, true);
        }
    }

    /// <summary>Tapia de corral o murete: línea quebrada con su altura. Desde 1,5 m tapa la vista; por debajo, solo protege.</summary>
    public sealed class Tapia
    {
        public const double Thickness = 0.45, TallFrom = 1.5;
        public readonly double Height;
        public readonly double[] Points;
        /// <summary>"tapia"; "ruina": muro roto de sillería con su grosor; "cortado": borde de un precipicio, que no se cruza ni tapa ni protege; "cerca": tapia de huerto con pilares y alambre, que solo cambia el dibujo.</summary>
        public readonly string Kind;
        public readonly double Width;

        public Tapia(double height, double[] points) : this(height, points, "tapia", Thickness) { }

        public Tapia(double height, double[] points, string kind, double width)
        {
            Height = height;
            Points = points;
            Kind = kind;
            Width = width;
        }

        public Obstacle[] Bodies()
        {
            List<Obstacle> bodies = new List<Obstacle>();
            for (int i = 0; i + 3 < Points.Length; i += 2)
            {
                // A trozos de unos cuatro metros: una explosión abre un hueco, no tira la tapia entera.
                int n = Pieces(i);
                double dx = (Points[i + 2] - Points[i]) / n, dy = (Points[i + 3] - Points[i + 1]) / n;
                for (int k = 0; k < n; k++)
                {
                    double[] q = Polygon.Strip(Points[i] + dx * k, Points[i + 1] + dy * k, Points[i] + dx * (k + 1), Points[i + 1] + dy * (k + 1), Width);
                    bodies.Add(new Obstacle(q, Height >= TallFrom) { Water = Kind.Equals("cortado") });
                }
            }
            return bodies.ToArray();
        }

        /// <summary>En cuántos trozos se rompe el tramo que empieza en ese punto (índice de su x).</summary>
        public int Pieces(int i)
        {
            if (Kind.Equals("cortado")) return 1;
            double dx = Points[i + 2] - Points[i], dy = Points[i + 3] - Points[i + 1];
            return Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / 4.2));
        }

        /// <summary>Lo que aguanta un trozo.</summary>
        public double Health { get { return (70.0 + Height * 80.0) * Math.Max(1.0, Width / Thickness); } }
    }

    /// <summary>Mueble u objeto urbano: caja girada, siempre baja.</summary>
    public sealed class Mueble
    {
        public static readonly string[] Kinds = { "mesa", "banco", "cama", "arcon", "tonel", "hogar", "altar", "fuente", "carro", "lena", "roca", "almiar", "verja", "surcos", "arco", "farol", "maceta", "portal", "malecon",
            "trigo", "huerta", "vinedo", "barbecho", "tienda", "sacos", "cajas", "hoguera", "pozo", "gavilla", "espantajo", "escombros", "camino", "boveda",
            "lavadero", "canos", "silo", "marquesina", "surtidor", "precios", "pilar", "porton", "parada", "rotulo_bar", "rotulo_hostal", "rotulo_pizzeria", "rotulo_tienda", "rotulo_apartamentos",
            "avion", "tanque", "hangar", "manga", "baliza",
            "fuente_vieja", "balsa", "nichos", "tumba", "panteon", "cancela", "cipres", "piscina", "pista", "porteria", "grada", "foco" };
        /// <summary>Cultivos: ocupan una parcela entera y se pisan.</summary>
        public static readonly string[] Crops = { "trigo", "huerta", "vinedo", "barbecho", "camino" };
        /// <summary>Los surcos se pisan, por debajo de un arco volado se pasa y lo colgado de una fachada no estorba.</summary>
        public static readonly string[] Passable = { "surcos", "arco", "farol", "maceta", "portal", "escombros", "boveda", "marquesina", "porton", "parada", "rotulo_bar", "rotulo_hostal", "rotulo_pizzeria", "rotulo_tienda", "rotulo_apartamentos", "baliza", "cancela", "pista", "foco" };
        public bool Crop { get { return Array.IndexOf(Crops, Kind) >= 0; } }
        /// <summary>Lo que una explosión o un tanque hacen astillas.</summary>
        public static readonly string[] Fragile = { "mesa", "banco", "arcon", "tonel", "carro", "lena", "almiar", "verja", "tienda", "sacos", "cajas", "hoguera", "gavilla", "espantajo", "maceta", "surtidor", "hangar", "tumba", "porteria" };
        public bool Breaks { get { return Array.IndexOf(Fragile, Kind) >= 0; } }
        public double Health { get { return Kind.Equals("hangar") ? 900.0 : Kind.Equals("sacos") ? 220.0 : Kind.Equals("almiar") || Kind.Equals("carro") ? 130.0 : 70.0; } }
        public bool Solid { get { return Array.IndexOf(Passable, Kind) < 0 && !Crop; } }
        public readonly string Kind;
        public readonly double X, Y, Width, Depth;
        /// <summary>Grados en el sentido de las agujas del reloj, vista la planta con el norte arriba.</summary>
        public readonly double Turn;
        /// <summary>Parcela con forma propia: cuatro esquinas x y seguidas. Las hileras van de la primera a la segunda. Null si es una caja.</summary>
        public readonly double[] Corners;

        public Mueble(string kind, double[] corners)
        {
            Kind = kind;
            Corners = corners;
            for (int i = 0; i < 8; i += 2)
            {
                X += corners[i] / 4.0;
                Y += corners[i + 1] / 4.0;
            }
            double ax = (corners[2] - corners[0] + corners[4] - corners[6]) / 2.0, ay = (corners[3] - corners[1] + corners[5] - corners[7]) / 2.0;
            double bx = (corners[6] - corners[0] + corners[4] - corners[2]) / 2.0, by = (corners[7] - corners[1] + corners[5] - corners[3]) / 2.0;
            Width = Math.Sqrt(ax * ax + ay * ay);
            Depth = Math.Sqrt(bx * bx + by * by);
            Turn = Math.Atan2(ay, ax) * 180.0 / Math.PI;
        }

        /// <summary>Cuadrilátero convexo, con las esquinas en el sentido de las agujas del reloj (norte arriba).</summary>
        public static bool Convex(double[] c)
        {
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4 * 2, k = (i + 2) % 4 * 2;
                if ((c[j] - c[i * 2]) * (c[k + 1] - c[j + 1]) - (c[j + 1] - c[i * 2 + 1]) * (c[k] - c[j]) < 0.05) return false;
            }
            return true;
        }

        public Mueble(string kind, double x, double y, double width, double depth, double turn)
        {
            Kind = kind;
            X = x;
            Y = y;
            Width = width;
            Depth = depth;
            Turn = turn;
        }

        /// <summary>
        /// Lo que estorba de verdad. El avión es un fuselaje alto y unas alas bajas, y del hangar solo cuentan el fondo y los costados;
        /// lo demás, una caja.
        /// </summary>
        public Obstacle[] Bodies()
        {
            if (Kind.Equals("avion")) return new[] { Part(0.0, 0.0, 1.2, Depth, true), Part(0.0, 1.0, Width, 1.9, false) };
            if (Kind.Equals("hangar")) return new[] { Part(0.0, 0.15 - Depth / 2.0, Width, 0.3, true), Part(0.15 - Width / 2.0, 0.0, 0.3, Depth, true), Part(Width / 2.0 - 0.15, 0.0, 0.3, Depth, true) };
            // Se entra bajo el arco hasta la pila: solo cierran el fondo, los costados y la pila.
            if (Kind.Equals("fuente_vieja"))
            {
                double side = (Width - 4.4) / 2.0;
                return new[] { Part(0.0, -0.9, Width, Depth - 1.8, true), Part(-2.2 - side / 2.0, 0.0, side, Depth, true), Part(2.2 + side / 2.0, 0.0, side, Depth, true), Part(0.0, Depth / 2.0 - 1.35, 3.3, 0.9, false) };
            }
            if (Kind.Equals("piscina")) return new[] { new Obstacle(Body().Points, false) { Water = true } };
            return new[] { Body() };
        }

        /// <summary>Caja puesta a lo ancho y hacia el frente del centro, con el giro del mueble.</summary>
        private Obstacle Part(double across, double ahead, double width, double depth, bool tall)
        {
            double a = Turn * Math.PI / 180.0, ux = Math.Cos(a), uy = Math.Sin(a);
            double x = X + ux * across - uy * ahead, y = Y + uy * across + ux * ahead;
            return new Obstacle(Polygon.Strip(x - ux * width / 2.0, y - uy * width / 2.0, x + ux * width / 2.0, y + uy * width / 2.0, depth), tall);
        }

        public Obstacle Body()
        {
            double a = Turn * Math.PI / 180.0, c = Math.Cos(a) * Width / 2.0, s = Math.Sin(a) * Width / 2.0;
            return new Obstacle(Polygon.Strip(X - c, Y - s, X + c, Y + s, Depth), Kind.Equals("almiar") || Kind.Equals("tienda") || Kind.Equals("silo") || Kind.Equals("tanque") || Kind.Equals("nichos") || Kind.Equals("panteon") || Kind.Equals("cipres"));
        }
    }

    /// <summary>
    /// Terreno medido: cotas en decímetros cada 2 m (la rejilla del núcleo) y, aparte, la calle cada metro.
    /// Sustituye a las mesetas: un escenario usa uno u otras.
    /// </summary>
    public sealed class Terreno
    {
        /// <summary>Filas de norte a sur, con Columns + 1 valores de oeste a este.</summary>
        public readonly List<int[]> Levels = new List<int[]>();
        /// <summary>Firme: una fila por metro de norte a sur, en tramos 'largo clase'. 0 tierra, 1 empedrado, 2 camino, 3 asfalto.</summary>
        public readonly List<int[]> Paving = new List<int[]>();

        public byte[] PavingGrid(int width, int height)
        {
            byte[] grid = new byte[width * height];
            for (int row = 0; row < Paving.Count && row < height; row++)
            {
                int x = 0;
                int[] runs = Paving[row];
                for (int k = 0; k + 1 < runs.Length; k += 2)
                    for (int n = 0; n < runs[k] && x < width; n++, x++) grid[row * width + x] = (byte)runs[k + 1];
            }
            return grid;
        }
    }

    /// <summary>Cuentas de polígonos simples dados como x, y, x, y...</summary>
    public static class Polygon
    {
        public static double SignedArea(double[] p)
        {
            double a = 0.0;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2) a += p[j] * p[i + 1] - p[i] * p[j + 1];
            return a / 2.0;
        }

        public static bool Contains(double[] p, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
            {
                if (p[i + 1] > y == p[j + 1] > y) continue;
                if (x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) inside = !inside;
            }
            return inside;
        }

        /// <summary>Lo que queda a la izquierda (el interior) de la recta que pasa por x, y con esa dirección.</summary>
        public static double[] Cut(double[] p, double x, double y, double ux, double uy)
        {
            List<double> kept = new List<double>();
            for (int j = 0; j < p.Length; j += 2)
            {
                int i = (j + 2) % p.Length;
                double da = (p[j + 1] - y) * ux - (p[j] - x) * uy, db = (p[i + 1] - y) * ux - (p[i] - x) * uy;
                if (da >= 0.0) { kept.Add(p[j]); kept.Add(p[j + 1]); }
                if (da >= 0.0 == db >= 0.0) continue;
                double t = da / (da - db);
                kept.Add(p[j] + (p[i] - p[j]) * t);
                kept.Add(p[j + 1] + (p[i + 1] - p[j + 1]) * t);
            }
            return kept.ToArray();
        }

        /// <summary>Distancia al polígono, 0 dentro.</summary>
        public static double Distance(double[] p, double x, double y)
        {
            if (Contains(p, x, y)) return 0.0;
            double best = double.MaxValue;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                best = Math.Min(best, ToSegment(x, y, p[j], p[j + 1], p[i], p[i + 1]));
            return Math.Sqrt(best);
        }

        /// <summary>Cuadrado de la distancia de un punto a un segmento.</summary>
        private static double ToSegment(double x, double y, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay, l = dx * dx + dy * dy;
            double t = l < 1e-12 ? 0.0 : Math.Max(0.0, Math.Min(1.0, ((x - ax) * dx + (y - ay) * dy) / l));
            double ex = x - ax - dx * t, ey = y - ay - dy * t;
            return ex * ex + ey * ey;
        }

        /// <summary>Rectángulo girado alrededor de un eje.</summary>
        public static double[] Strip(double ax, double ay, double bx, double by, double width)
        {
            double dx = bx - ax, dy = by - ay, l = Math.Max(1e-9, Math.Sqrt(dx * dx + dy * dy));
            double nx = -dy / l * width / 2.0, ny = dx / l * width / 2.0;
            return new[] { ax - nx, ay - ny, bx - nx, by - ny, bx + nx, by + ny, ax + nx, ay + ny };
        }

        /// <summary>Fracción del segmento a la que toca el polígono engordado 'margin', o 2 si no lo toca.</summary>
        public static double Enter(double[] p, double ax, double ay, double bx, double by, double margin)
        {
            if (Contains(p, ax, ay)) return 0.0;
            double best = 2.0;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
            {
                double px = p[j], py = p[j + 1], ex = p[i] - px, ey = p[i + 1] - py;
                if (margin <= 0.0)
                {
                    best = Math.Min(best, Cross(ax, ay, bx, by, px, py, ex, ey));
                    continue;
                }
                if (ToSegment(ax, ay, px, py, p[i], p[i + 1]) <= margin * margin) return 0.0;
                double l = Math.Max(1e-9, Math.Sqrt(ex * ex + ey * ey)), nx = -ey / l * margin, ny = ex / l * margin;
                best = Math.Min(best, Cross(ax, ay, bx, by, px + nx, py + ny, ex, ey));
                best = Math.Min(best, Cross(ax, ay, bx, by, px - nx, py - ny, ex, ey));
                best = Math.Min(best, Circle(ax, ay, bx, by, px, py, margin));
            }
            return best;
        }

        private static double Cross(double ax, double ay, double bx, double by, double px, double py, double ex, double ey)
        {
            double dx = bx - ax, dy = by - ay, det = dx * ey - dy * ex;
            if (Math.Abs(det) < 1e-12) return 2.0;
            double t = ((px - ax) * ey - (py - ay) * ex) / det, u = ((px - ax) * dy - (py - ay) * dx) / det;
            return t >= 0.0 && t <= 1.0 && u >= 0.0 && u <= 1.0 ? t : 2.0;
        }

        private static double Circle(double ax, double ay, double bx, double by, double cx, double cy, double r)
        {
            double dx = bx - ax, dy = by - ay, fx = ax - cx, fy = ay - cy;
            double a = dx * dx + dy * dy, b = fx * dx + fy * dy, c = fx * fx + fy * fy - r * r;
            double d = b * b - a * c;
            if (a < 1e-12 || d < 0.0) return 2.0;
            double t = (-b - Math.Sqrt(d)) / a;
            return t >= 0.0 && t <= 1.0 ? t : 2.0;
        }
    }
}
