using System.Collections.Generic;
using System;
using System.Threading.Tasks;

namespace Frente.Core
{
    public sealed class Obstacle
    {
        public readonly double X0;
        public readonly double Y0;
        public readonly double X1;
        public readonly double Y1;
        /// <summary>Alto: tapa la vista. Bajo: solo protege. Un muro medio derruido (Lowered) pasa a ser bajo.</summary>
        public bool Tall { get { return built && !Lowered; } }
        private readonly bool built;
        /// <summary>Alto de origen, aunque ahora esté medio derruido: la lista de muros altos del mundo lo conserva.</summary>
        public bool BuiltTall { get { return built; } }
        /// <summary>Revisión 5: muro destruido en parte. Queda como cobertura baja: deja ver y se salta.</summary>
        public bool Lowered;
        /// <summary>Abierto: una barricada rota. Sigue en la lista, pero no bloquea paso, vista ni metralla.</summary>
        public bool Open;
        /// <summary>Revisión 6: agua (un río). Impide el paso, no se salta, no tapa la vista y no protege.</summary>
        public bool Water;
        /// <summary>Un paso peatonal estrecho bloquea la rejilla de camiones aunque la infantería pueda cruzarlo.</summary>
        public bool PedestrianOnly;
        /// <summary>Pared real de un edificio hueco de la galería: la dibuja su modelo, no la vista de obstáculos.</summary>
        public bool Unseen;
        /// <summary>Altura del alero si es de una casa; 0 si no se sabe.</summary>
        public double Top;

        public Obstacle(double x0, double y0, double x1, double y1, bool tall)
        {
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            built = tall;
        }

        /// <summary>Planta real (x, y, x, y...), o null si es una caja recta. X0..Y1 son entonces su contorno recto.</summary>
        public readonly double[] Points;

        public Obstacle(double[] points, bool tall)
        {
            Points = points;
            X0 = Y0 = double.MaxValue;
            X1 = Y1 = double.MinValue;
            for (int i = 0; i < points.Length; i += 2)
            {
                X0 = Math.Min(X0, points[i]);
                X1 = Math.Max(X1, points[i]);
                Y0 = Math.Min(Y0, points[i + 1]);
                Y1 = Math.Max(Y1, points[i + 1]);
            }
            built = tall;
        }

        /// <summary>El punto está dentro o a menos de 'margin'.</summary>
        public bool Near(double x, double y, double margin)
        {
            if (!(x > X0 - margin && x < X1 + margin && y > Y0 - margin && y < Y1 + margin)) return false;
            return Points == null || Polygon.Distance(Points, x, y) < Math.Max(margin, 1e-9);
        }

        /// <summary>Distancia al cuerpo, 0 dentro.</summary>
        public double Distance(double x, double y)
        {
            if (Points != null) return Polygon.Distance(Points, x, y);
            double dx = Math.Max(0.0, Math.Max(X0 - x, x - X1)), dy = Math.Max(0.0, Math.Max(Y0 - y, y - Y1));
            return Math.Sqrt(dx * dx + dy * dy);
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
            if (Points != null) return Polygon.Enter(Points, ax, ay, bx, by, margin);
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

    /// <summary>
    /// Revisión 6: meseta del terreno. Llana en lo alto (radio Top), baja en pendiente suave hasta el radio Base.
    /// Varias mesetas se combinan por el máximo. El núcleo la usa para la vista; Unity, para el suelo.
    /// </summary>
    public sealed class Mesa
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Top;
        public readonly double Base;
        public readonly double Height;

        public Mesa(double x, double y, double top, double bottom, double height)
        {
            X = x;
            Y = y;
            Top = top;
            Base = bottom;
            Height = height;
        }

        public double At(double x, double y)
        {
            double d = Math.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y));
            if (d <= Top) return Height;
            if (d >= Base) return 0.0;
            double t = 1.0 - (d - Top) / (Base - Top);
            return Height * t * t * (3.0 - 2.0 * t);
        }
    }

    public sealed class Sector
    {
        /// <summary>
        /// Letras para casillas pequeñas: la inicial, o dos si otro sector de la lista empieza igual
        /// (Estación y Era: ES y ER). Los nombres de una o dos letras van enteros.
        /// </summary>
        public string Tag(Sector[] all)
        {
            if (string.IsNullOrEmpty(Name)) return "?";
            string upper = Name.ToUpperInvariant();
            if (upper.Length <= 2) return upper;
            foreach (Sector other in all)
            {
                if (other == this || string.IsNullOrEmpty(other.Name)) continue;
                if (other.Name.ToUpperInvariant()[0] == upper[0]) return upper.Substring(0, 2);
            }
            return upper.Substring(0, 1);
        }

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

    /// <summary>
    /// Barricada: obstáculo alto con resistencia. Rota, su caja queda abierta y la rejilla de navegación
    /// se rehace solo alrededor de ella. Apoyo puede rehacerla una vez por bando y partida (F03-021).
    /// </summary>
    public sealed class Barricade
    {
        public const double MaxHealth = 100.0;
        /// <summary>F03-021: rehacerla cuesta 5 s quieto, a menos de 2,5 m de su caja.</summary>
        public const int RebuildTicks = 5 * Simulation.TicksPerSecond;
        public const double RebuildReach = 2.5;
        /// <summary>Clase que puede rehacerla: Apoyo.</summary>
        public const int BuilderKind = 1;
        public readonly Obstacle Body;
        public double Health = MaxHealth;
        /// <summary>Bit 1 bando 0, bit 2 bando 1: quién ya la ha reconstruido.</summary>
        public int Rebuilt;

        public Barricade(Obstacle body)
        {
            Body = body;
        }

        public bool Broken
        {
            get { return Body.Open; }
        }

        public bool RebuiltBy(int side)
        {
            return (Rebuilt & (1 << side)) != 0;
        }

        /// <summary>Distancia desde un punto hasta la caja (0 dentro).</summary>
        public double DistanceTo(double x, double y)
        {
            double dx = Math.Max(0.0, Math.Max(Body.X0 - x, x - Body.X1));
            double dy = Math.Max(0.0, Math.Max(Body.Y0 - y, y - Body.Y1));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>
    /// Revisión 5: muro de piedra o valla destructible, con cuatro estados como en Battlefield: entero, dañado,
    /// medio derruido y destruido. Un muro medio derruido queda como cobertura baja (deja ver y se salta); destruido
    /// abre el paso y deja escombros. La valla pasa de dañada a destruida. El Ingeniero puede rehacer cada pieza una
    /// vez por bando, gastando material.
    /// </summary>
    public sealed class Breakable
    {
        public const double WallHealth = 300.0;
        public const double FenceHealth = 100.0;
        public const int Intact = 0, Damaged = 1, Partial = 2, Destroyed = 3;
        public const int RepairTicks = 6 * Simulation.TicksPerSecond;
        public const double RepairReach = 2.5;
        public readonly Obstacle Body;
        /// <summary>Muro de piedra (alto) o valla (baja).</summary>
        public readonly bool Wall;
        public double Health;
        /// <summary>Bit 1 bando 0, bit 2 bando 1: quién ya la ha rehecho.</summary>
        public int Rebuilt;

        public Breakable(Obstacle body, bool wall) : this(body, wall, Intact)
        {
        }

        /// <summary>Con un estado inicial: una ruina empieza medio derruida o destruida, con la salud que le toca.</summary>
        public Breakable(Obstacle body, bool wall, int state)
        {
            Body = body;
            Wall = wall;
            Health = state == Destroyed ? 0.0 : state == Partial ? MaxHealth / 3.0 : state == Damaged ? MaxHealth * 0.6 : MaxHealth;
            Body.Open = state == Destroyed;
            Body.Lowered = wall && state == Partial;
        }

        public double MaxHealth { get { return Wall ? WallHealth : FenceHealth; } }

        public int State
        {
            get
            {
                if (Body.Open) return Destroyed;
                if (Body.Lowered) return Partial;
                return Health > MaxHealth * 2.0 / 3.0 ? Intact : Damaged;
            }
        }

        public bool RebuiltBy(int side)
        {
            return (Rebuilt & (1 << side)) != 0;
        }

        public double DistanceTo(double x, double y)
        {
            double dx = Math.Max(0.0, Math.Max(Body.X0 - x, x - Body.X1));
            double dy = Math.Max(0.0, Math.Max(Body.Y0 - y, y - Body.Y1));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>
    /// F03-034: anclaje de sacos terreros. Su caja es un obstáculo bajo que empieza abierto (no existe) y el Ingeniero
    /// lo cierra al construirlo: protege como una cobertura baja y corta el paso. Una vez por anclaje; las granadas no
    /// lo rompen.
    /// </summary>
    public sealed class Sandbags
    {
        /// <summary>Levantarlos cuesta 8 s quieto, a menos de 2,5 m de su caja.</summary>
        public const int BuildTicks = 8 * Simulation.TicksPerSecond;
        public const double Reach = 2.5;
        public readonly Obstacle Body;
        /// <summary>Bando que los levantó, o -1 si siguen sin levantar.</summary>
        public int BuiltBy = -1;

        public Sandbags(Obstacle body)
        {
            Body = body;
            Body.Open = true;
        }

        public bool Built
        {
            get { return !Body.Open; }
        }

        /// <summary>Distancia desde un punto hasta la caja (0 dentro).</summary>
        public double DistanceTo(double x, double y)
        {
            double dx = Math.Max(0.0, Math.Max(Body.X0 - x, x - Body.X1));
            double dy = Math.Max(0.0, Math.Max(Body.Y0 - y, y - Body.Y1));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>Hueco de puerta en un muro de casa: borde (0 oeste x0, 1 este x1, 2 y0, 3 y1) y centro a lo largo de él.</summary>
    public sealed class Door
    {
        public readonly int Edge;
        /// <summary>Metros desde la esquina de menor coordenada del borde hasta el centro del hueco.</summary>
        public readonly double Offset;

        public Door(int edge, double offset)
        {
            Edge = edge;
            Offset = offset;
        }
    }

    /// <summary>
    /// Casa hueca: cuatro muros altos finos con huecos de puerta. El núcleo solo ve sus muros, que son obstáculos
    /// como los demás; la casa se conserva para la presentación y las pruebas.
    /// </summary>
    public sealed class House
    {
        public const double WallThickness = 0.4;
        public const double DoorWidth = 3.0;
        public static readonly string[] EdgeNames = { "x0", "x1", "y0", "y1" };

        public readonly double X0;
        public readonly double Y0;
        public readonly double X1;
        public readonly double Y1;
        public readonly Door[] Doors;

        public House(double x0, double y0, double x1, double y1, Door[] doors)
        {
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            Doors = doors;
        }

        /// <summary>Largo del borde: los bordes x0 y x1 van a lo largo de y.</summary>
        public double EdgeLength(int edge)
        {
            return edge < 2 ? Y1 - Y0 : X1 - X0;
        }

        /// <summary>La misma casa girada 180 grados en un mapa de ese tamaño.</summary>
        public House Mirrored(double width, double height)
        {
            Door[] doors = new Door[Doors.Length];
            for (int i = 0; i < Doors.Length; i++)
            {
                Door d = Doors[i];
                // x0 pasa a ser x1 y viceversa; el recorrido del borde se invierte.
                int edge = d.Edge ^ 1;
                doors[i] = new Door(edge, EdgeLength(d.Edge) - d.Offset);
            }
            return new House(width - X1, height - Y1, width - X0, height - Y0, doors);
        }

        /// <summary>Muros altos con los huecos de puerta. Las esquinas pertenecen a los bordes x0 y x1.</summary>
        public Obstacle[] Walls()
        {
            System.Collections.Generic.List<Obstacle> walls = new System.Collections.Generic.List<Obstacle>();
            double t = WallThickness;
            for (int edge = 0; edge < 4; edge++)
            {
                // Tramo a lo largo del borde, en la coordenada que recorre.
                double from = edge < 2 ? Y0 : X0 + t;
                double to = edge < 2 ? Y1 : X1 - t;
                double start = edge < 2 ? Y0 : X0;
                System.Collections.Generic.List<double> cuts = new System.Collections.Generic.List<double>();
                foreach (Door d in Doors)
                {
                    if (d.Edge != edge) continue;
                    cuts.Add(start + d.Offset - DoorWidth / 2.0);
                    cuts.Add(start + d.Offset + DoorWidth / 2.0);
                }
                cuts.Sort();
                double a = from;
                for (int i = 0; i <= cuts.Count; i += 2)
                {
                    double b = i < cuts.Count ? cuts[i] : to;
                    if (b - a > 0.05) walls.Add(Piece(edge, a, b));
                    if (i + 1 < cuts.Count) a = cuts[i + 1];
                }
            }
            return walls.ToArray();
        }

        private Obstacle Piece(int edge, double a, double b)
        {
            double t = WallThickness;
            if (edge == 0) return new Obstacle(X0, a, X0 + t, b, true);
            if (edge == 1) return new Obstacle(X1 - t, a, X1, b, true);
            if (edge == 2) return new Obstacle(a, Y0, b, Y0 + t, true);
            return new Obstacle(a, Y1 - t, b, Y1, true);
        }

        public bool Inside(double x, double y)
        {
            return x > X0 && x < X1 && y > Y0 && y < Y1;
        }
    }

    /// <summary>Escenario plano: geometría, sectores y consultas. No conoce a los soldados.</summary>
    public sealed partial class World
    {
        public const double CellSize = 2.0;
        public const double BodyRadius = 0.4;

        public readonly double Width;
        public readonly double Height;
        public readonly Obstacle[] Obstacles;
        public readonly Sector[] Sectors;
        /// <summary>Calzada compartida, no colisión. El trazado real puede revisarse en pruebas y en el plano.</summary>
        public StreetSegment[] Streets = new StreetSegment[0];
        /// <summary>Casas huecas del escenario, reflejadas incluidas. Sus muros ya están en Obstacles.</summary>
        private House[] houses = new House[0];

        /// <summary>
        /// Casas huecas. Al asignarlas se abren sus puertas en la rejilla de paso (F03-041): con muros inflados
        /// 0,9 m, una puerta de 3 m deja 1,2 m y, si su centro cae entre dos centros de casilla, quedaba cerrada
        /// para el buscador de caminos aunque un cuerpo de 0,4 m cabe de sobra.
        /// </summary>
        public House[] Houses
        {
            get { return houses; }
            set
            {
                houses = value ?? new House[0];
                callejero = null;
                TerraceHouses();
                if (blocked != null) OpenDoorways(0, 0, Columns - 1, Rows - 1);
                Version++;
            }
        }

        /// <summary>
        /// Abre las casillas del hueco de cada puerta: centro dentro del vano con un cuerpo de holgura a cada
        /// jamba, a menos de una casilla del eje del muro y sin ningún obstáculo a menos de un cuerpo.
        /// </summary>
        private void OpenDoorways(int c0, int r0, int c1, int r1)
        {
            double clearance = BodyRadius + 0.05;
            foreach (House h in houses)
            {
                // Una casa sin puertas es una fachada cerrada: su interior no es un sitio al que ir ni donde cubrirse.
                if (h.Doors.Length == 0)
                {
                    for (int row = r0; row <= r1; row++)
                        for (int column = c0; column <= c1; column++)
                        {
                            int sealedCell = row * Columns + column;
                            if (h.Inside(CellX(sealedCell), CellY(sealedCell))) blocked[sealedCell] = true;
                        }
                    continue;
                }
                foreach (Door d in h.Doors)
                {
                    bool alongY = d.Edge < 2;
                    double start = (alongY ? h.Y0 : h.X0) + d.Offset - House.DoorWidth / 2.0;
                    double end = start + House.DoorWidth;
                    double t = House.WallThickness;
                    double wall = d.Edge == 0 ? h.X0 + t / 2.0 : d.Edge == 1 ? h.X1 - t / 2.0 : d.Edge == 2 ? h.Y0 + t / 2.0 : h.Y1 - t / 2.0;
                    for (int row = r0; row <= r1; row++)
                    {
                        for (int column = c0; column <= c1; column++)
                        {
                            int cell = row * Columns + column;
                            if (!blocked[cell]) continue;
                            double x = CellX(cell);
                            double y = CellY(cell);
                            double along = alongY ? y : x;
                            double across = alongY ? x : y;
                            if (along < start + clearance || along > end - clearance) continue;
                            if (Math.Abs(across - wall) > CellSize) continue;
                            bool clear = true;
                            foreach (Obstacle o in zones[Zone(x, y)])
                            {
                                if (o.Open || o.PedestrianOnly) continue;
                                if (Inside(o, x, y, clearance)) { clear = false; break; }
                            }
                            if (clear) blocked[cell] = false;
                        }
                    }
                }
            }
        }
        /// <summary>Barricadas, reflejadas incluidas. Sus cajas también están en Obstacles.</summary>
        public Barricade[] Barricades = new Barricade[0];
        /// <summary>F03-034: anclajes de sacos terreros.</summary>
        public Sandbags[] Sandbags = new Sandbags[0];
        /// <summary>Revisión 5: muros y vallas que las explosiones degradan por estados.</summary>
        public Breakable[] Breakables = new Breakable[0];
        /// <summary>Camiones del escenario (F03-022). Su estado lo mueve y guarda la simulación.</summary>
        public Vehicle[] Vehicles = new Vehicle[0];
        /// <summary>Puntos de desembarco de camión (F03-026): x, y y bando. Reflejados incluidos.</summary>
        public double[][] Dropoffs = new double[0][];
        /// <summary>Holgura de las casillas por las que puede ir un camión: medio ancho y margen para girar.</summary>
        public const double TruckClearance = 1.7;
        private readonly bool[] truckFree;
        /// <summary>Solo los que tapan la vista.</summary>
        private readonly Obstacle[] tall;
        /// <summary>Obstáculos cercanos a cada zona del mapa, para no recorrerlos todos.</summary>
        private readonly Obstacle[][] zones;
        private const double ZoneSize = 8.0;
        private readonly int zoneColumns;
        private readonly int zoneRows;
        /// <summary>Posición de la base de cada bando. Puede cambiar entre fases.</summary>
        public readonly double[] BaseX;
        /// <summary>Franja de norte a sur en la que despliegan los bandos: todo el mapa si el escenario no dice otra cosa.</summary>
        public double BaseTop, BaseBottom;
        /// <summary>Franja propia del bando 1. RivalBottom 0 es la misma que la del bando 0.</summary>
        public double RivalTop, RivalBottom;
        public double Top(int side) { return side == 1 && RivalBottom > 0 ? RivalTop : BaseTop; }
        public double Bottom(int side) { return side == 1 && RivalBottom > 0 ? RivalBottom : BaseBottom; }
        /// <summary>Centro de norte a sur de la base de un bando.</summary>
        public double BaseMiddle(int side) { return (Top(side) + Bottom(side)) / 2.0; }
        public readonly int Columns;
        public readonly int Rows;
        private readonly bool[] blocked;
        private readonly bool[] nearObstacle;
        /// <summary>Calle: suelo libre entre edificios, sin nada al lado que proteja. Es geometría del mapa, la conoce todo el mundo.</summary>
        private readonly bool[] street;
        private const double StreetReach = 10.0;

        public World(double width, double height, Obstacle[] obstacles, Sector[] sectors, bool tight = false)
        {
            fine = tight;
            Width = width;
            Height = height;
            Obstacles = obstacles;
            Sectors = sectors;
            BaseX = new double[] { 10.0, width - 10.0 };
            BaseBottom = height;
            Columns = (int)(width / CellSize);
            Rows = (int)(height / CellSize);
            int tallCount = 0;
            foreach (Obstacle o in obstacles)
            {
                if (o.BuiltTall) tallCount++;
            }
            tall = new Obstacle[tallCount];
            int next = 0;
            foreach (Obstacle o in obstacles)
            {
                if (!o.BuiltTall) continue;
                tall[next] = o;
                next++;
            }
            zoneColumns = (int)(width / ZoneSize) + 1;
            zoneRows = (int)(height / ZoneSize) + 1;
            zones = BuildZones();
            sightCells = BuildSightCells();
            blocked = new bool[Columns * Rows];
            nearObstacle = new bool[Columns * Rows];
            street = new bool[Columns * Rows];
            truckFree = new bool[Columns * Rows];
            // También con las paredes medidas de la galería: sus puertas de 1,5 m no caben en la rejilla de 2 m con 0,9 de margen.
            foreach (Obstacle o in obstacles) fine |= o.Points != null || o.Unseen;
            if (fine)
            {
                spotX = new sbyte[Columns * Rows];
                spotY = new sbyte[Columns * Rows];
                links = new byte[Columns * Rows];
                sealedOff = new bool[Columns * Rows];
            }
            Recompute(0, 0, Columns - 1, Rows - 1);
        }

        /// <summary>Algún muro alto en pie a menos de esa distancia (las zonas cubren 3,1 m; se miran las vecinas).</summary>
        private bool TallWithin(double x, double y, double reach)
        {
            int c0 = Math.Max(0, (int)((x - reach) / ZoneSize)), c1 = Math.Min(zoneColumns - 1, (int)((x + reach) / ZoneSize));
            int r0 = Math.Max(0, (int)((y - reach) / ZoneSize)), r1 = Math.Min(zoneRows - 1, (int)((y + reach) / ZoneSize));
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                    foreach (Obstacle o in zones[r * zoneColumns + c])
                        if (o.BuiltTall && !o.Open && !o.Lowered && Inside(o, x, y, reach)) return true;
            return false;
        }

        /// <summary>Rehace paso, cobertura y calle en un rectángulo de celdas (incluido).</summary>
        /// <summary>Sube cada vez que cambia qué casillas están libres (puertas, barricadas, derribos).</summary>
        public int Version;
        /// <summary>Lo mismo, solo para el paso de vehículos: casi ningún derribo lo cambia.</summary>
        public int TruckVersion;

        private void Recompute(int c0, int r0, int c1, int r1)
        {
            Version++;
            if (fine)
            {
                if (zone != null)
                    for (int row = Math.Max(0, r0 - 1); row <= Math.Min(Rows - 1, r1 + 1); row++)
                        for (int column = Math.Max(0, c0 - 1); column <= Math.Min(Columns - 1, c1 + 1); column++)
                            if (!linksBefore.ContainsKey(row * Columns + column)) linksBefore[row * Columns + column] = links[row * Columns + column];
                RecomputeFine(c0, r0, c1, r1);
                if (held > 0)
                {
                    heldRects.Add(new[] { c0, r0, c1, r1 });
                    return;
                }
                Reseal(c0, r0, c1, r1);
                if (settled) OpenDoors(c0, r0, c1, r1);
                return;
            }
            for (int row = r0; row <= r1; row++)
            {
                for (int column = c0; column <= c1; column++)
                {
                    int cell = row * Columns + column;
                    double x = CellX(cell);
                    double y = CellY(cell);
                    blocked[cell] = false;
                    nearObstacle[cell] = false;
                    bool roomy = x >= TruckClearance && y >= TruckClearance && x <= Width - TruckClearance && y <= Height - TruckClearance;
                    foreach (Obstacle o in zones[Zone(x, y)])
                    {
                        if (o.Open || o.PedestrianOnly) continue;
                        if (Inside(o, x, y, 0.9)) blocked[cell] = true;
                        if (!o.Water && Inside(o, x, y, 2.6)) nearObstacle[cell] = true;
                        if ((!o.Open || o.PedestrianOnly) && Inside(o, x, y, TruckClearance)) roomy = false;
                    }
                    foreach (Vehicle v in Vehicles)
                    {
                        if (v.Parked && v.DistanceTo(x, y) < ParkedMargin) blocked[cell] = true;
                    }
                    truckFree[cell] = roomy;
                }
            }
            OpenDoorways(c0, r0, c1, r1);
            for (int row = r0; row <= r1; row++)
            {
                for (int column = c0; column <= c1; column++)
                {
                    int cell = row * Columns + column;
                    street[cell] = false;
                    if (blocked[cell] || nearObstacle[cell]) continue;
                    double x = CellX(cell);
                    double y = CellY(cell);
                    street[cell] = TallWithin(x, y, StreetReach);
                }
            }
        }

        /// <summary>
        /// Mapa con plantas reales: las calles no siguen la rejilla y los callejones miden de 2 a 3 m. El centro de la
        /// casilla cae a menudo en un muro, así que cada casilla usa su punto más despejado y anota a qué vecinas se
        /// llega de verdad en línea recta. Sin plantas reales nada de esto se usa y la rejilla es la de siempre.
        /// </summary>
        private readonly bool fine;
        /// <summary>Por dónde se pisa en cada casilla: pasos de 20 cm desde su centro.</summary>
        private readonly sbyte[] spotX;
        private readonly sbyte[] spotY;
        private const double SpotStep = 0.2;
        private readonly byte[] links;
        /// <summary>Holgura mínima de un punto de paso: la misma que exige WalkableLine.</summary>
        private const double FineClearance = BodyRadius + 0.1;

        public bool Fine { get { return fine; } }

        /// <summary>Se puede ir en línea recta de una casilla a su vecina (dx, dy de -1 a 1). Solo con plantas reales.</summary>
        public bool Linked(int cell, int dx, int dy)
        {
            int k = (dy + 1) * 3 + dx + 1;
            return (links[cell] & (1 << (k > 4 ? k - 1 : k))) != 0;
        }

        /// <summary>Los ocho pasos posibles desde una casilla, un bit cada uno en el orden de Linked.</summary>
        internal int LinksOf(int cell) { return links[cell]; }

        /// <summary>Cada fila solo escribe en sus casillas: el mapa entero se reparte entre los núcleos y sale lo mismo.</summary>
        internal static void EachRow(int first, int last, Action<int> work)
        {
            if (last - first < 64) for (int row = first; row <= last; row++) work(row);
            else Parallel.For(first, last + 1, work);
        }

        private void RecomputeFine(int c0, int r0, int c1, int r1)
        {
            EachRow(r0, r1, row =>
            {
                for (int column = c0; column <= c1; column++)
                {
                    int cell = row * Columns + column;
                    double x = (column + 0.5) * CellSize, y = (row + 0.5) * CellSize;
                    Obstacle[] near = zones[Zone(x, y)];
                    double bestX = x, bestY = y, best = -1.0;
                    int bestN = 12;
                    for (int k = 0; k < 25; k++)
                    {
                        // Primero el centro: si está despejado no se mira más.
                        int n = (k + 12) % 25;
                        double px = x + (n % 5 - 2) * 0.4, py = y + (n / 5 - 2) * 0.4;
                        double room = Math.Min(1.0, Math.Min(Math.Min(px, Width - px), Math.Min(py, Height - py)));
                        foreach (Obstacle o in near)
                        {
                            if (o.Open || o.PedestrianOnly || !o.Near(px, py, room)) continue;
                            room = o.Distance(px, py);
                        }
                        foreach (Vehicle v in Vehicles)
                            if (v.Parked) room = Math.Min(room, v.DistanceTo(px, py) - ParkedMargin + FineClearance);
                        double score = room - 0.05 * (Math.Abs(px - x) + Math.Abs(py - y));
                        if (room < FineClearance + 0.02 || score <= best) continue;
                        best = score;
                        bestX = px;
                        bestY = py;
                        bestN = n;
                        if (k == 0 && room >= 1.0) break;
                    }
                    blocked[cell] = best < 0.0;
                    spotX[cell] = (sbyte)((bestN % 5 - 2) * 2);
                    spotY[cell] = (sbyte)((bestN / 5 - 2) * 2);
                    bool close = false, roomy = x >= TruckClearance && y >= TruckClearance && x <= Width - TruckClearance && y <= Height - TruckClearance;
                    foreach (Obstacle o in near)
                    {
                        if (o.Open && !o.PedestrianOnly) continue;
                        if (!o.PedestrianOnly && !o.Water && o.Near(bestX, bestY, 2.6)) close = true;
                        if (o.Near(x, y, TruckClearance)) roomy = false;
                    }
                    nearObstacle[cell] = close;
                    if (truckFree[cell] != roomy)
                    {
                        truckFree[cell] = roomy;
                        System.Threading.Interlocked.Increment(ref TruckVersion);
                    }
                    street[cell] = false;
                    if (blocked[cell] || close) continue;
                    street[cell] = TallWithin(bestX, bestY, StreetReach);
                }
            });
            // Los enlaces del borde dependen de casillas de fuera del rectángulo: se rehace una más.
            EachRow(Math.Max(0, r0 - 1), Math.Min(Rows - 1, r1 + 1), row =>
            {
                for (int column = Math.Max(0, c0 - 1); column <= Math.Min(Columns - 1, c1 + 1); column++)
                {
                    int cell = row * Columns + column;
                    links[cell] = 0;
                    if (blocked[cell]) continue;
                    for (int k = 0; k < 9; k++)
                    {
                        int i = column + k % 3 - 1, j = row + k / 3 - 1;
                        if (k == 4 || i < 0 || j < 0 || i >= Columns || j >= Rows || blocked[j * Columns + i]) continue;
                        int next = j * Columns + i;
                        if (Passes(CellX(cell), CellY(cell), CellX(next), CellY(next), FineClearance)) links[cell] |= (byte)(1 << (k > 4 ? k - 1 : k));
                    }
                }
            });
        }

        /// <summary>
        /// Rehace qué está cerrado mirando solo alrededor del cambio; el rectángulo se agranda dos veces antes de rendirse. Lo de
        /// fuera no ha cambiado, así que basta con saber cómo se comunican dentro las casillas del borde. Da lo mismo que
        /// SealPockets. False si no se puede saber sin recorrer el mapa entero.
        /// </summary>
        private bool SealsAlike(int c0, int r0, int c1, int r1)
        {
            if (zone == null || main == 0) return false;
            for (int more = 0; more <= 80; more += 40)
                if (SealsWithin(Math.Max(0, c0 - more), Math.Max(0, r0 - more), Math.Min(Columns - 1, c1 + more), Math.Min(Rows - 1, r1 + more))) return true;
            return false;
        }

        /// <summary>Enlaces de antes del cambio, de las casillas que se han rehecho.</summary>
        private readonly Dictionary<int, byte> linksBefore = new Dictionary<int, byte>();

        private int lastPocket;

        private bool SealsWithin(int c0, int r0, int c1, int r1)
        {
            int w = c1 - c0 + 1, h = r1 - r0 + 1;
            if (w * h > 90000) return false;
            int groups, old;
            int[] group = Groups(c0, r0, w, h, false, out groups), before = Groups(c0, r0, w, h, true, out old);
            // Lo del borde que se comunicaba aquí dentro sigue haciéndolo: entonces el pueblo sigue de una pieza.
            int[] became = new int[old + 1];
            int[] name = new int[groups + 1];
            bool any = false;
            for (int n = 0; n < group.Length; n++)
            {
                int x = n % w, y = n / w, cell = (r0 + y) * Columns + c0 + x;
                if (x > 0 && y > 0 && x < w - 1 && y < h - 1 || blocked[cell]) continue;
                if (zone[cell] == 0) return false;
                // Dos zonas distintas de fuera se han juntado aquí.
                if (name[group[n]] != 0 && name[group[n]] != zone[cell]) return false;
                name[group[n]] = zone[cell];
                any |= zone[cell] == main;
                if (became[before[n]] == 0) became[before[n]] = group[n];
                else if (became[before[n]] != group[n]) return false;
            }
            if (!any) return false;
            // Lo que no sale del rectángulo es un rincón cerrado, cada uno con su número: al abrirle una puerta se abre solo él.
            for (int i = 1; i <= groups; i++) if (name[i] == 0) name[i] = --lastPocket;
            for (int n = 0; n < group.Length; n++)
            {
                int cell = (r0 + n / w) * Columns + c0 + n % w;
                zone[cell] = name[group[n]];
                bool shut = zone[cell] != main;
                if (sealedOff[cell] == shut) continue;
                sealedOff[cell] = shut;
                Unsettle(cell);
            }
            return true;
        }

        /// <summary>Qué casillas del rectángulo se comunican entre sí sin salir de él, ahora o antes del cambio. 0, bloqueada.</summary>
        private int[] Groups(int c0, int r0, int w, int h, bool earlier, out int count)
        {
            int[] group = new int[w * h];
            count = 0;
            for (int first = 0; first < group.Length; first++)
            {
                int seed = (r0 + first / w) * Columns + c0 + first % w;
                if (group[first] != 0 || (earlier ? zone[seed] == 0 : blocked[seed])) continue;
                int head = 0, tail = 0;
                queue[tail++] = first;
                group[first] = ++count;
                while (head < tail)
                {
                    int n = queue[head++], x = n % w, y = n / w, cell = (r0 + y) * Columns + c0 + x;
                    byte open;
                    if (!earlier || !linksBefore.TryGetValue(cell, out open)) open = links[cell];
                    for (int k = 0; k < 9; k++)
                    {
                        int i = x + k % 3 - 1, j = y + k / 3 - 1;
                        if (k == 4 || i < 0 || j < 0 || i >= w || j >= h || group[j * w + i] != 0 || (open & (1 << (k > 4 ? k - 1 : k))) == 0) continue;
                        group[j * w + i] = count;
                        queue[tail++] = j * w + i;
                    }
                }
            }
            return group;
        }

        /// <summary>Se abre o se cierra una casilla quizá lejos del cambio: sus vecinas pueden pasar a ser estrechas.</summary>
        private void Unsettle(int cell)
        {
            if (narrowDirty == null) return;
            int x = cell % Columns, y = cell / Columns;
            if (narrowDirty.Count > 0)
            {
                int[] d = narrowDirty[narrowDirty.Count - 1];
                if (x - 1 >= d[0] && y - 1 >= d[1] && x + 1 <= d[2] && y + 1 <= d[3]) return;
            }
            if (narrowDirty.Count > 20000) narrowDirty = null;
            else narrowDirty.Add(new[] { x - 1, y - 1, x + 1, y + 1 });
        }

        private int held;
        private readonly List<int[]> heldRects = new List<int[]>();

        /// <summary>Varios cambios seguidos (los muros de una casa que cae): lo caro se cuenta una vez, al soltar.</summary>
        private void Hold() { held++; }

        private void Release()
        {
            if (--held > 0 || heldRects.Count == 0) return;
            int[] all = { Columns, Rows, 0, 0 };
            foreach (int[] r in heldRects)
                all = new[] { Math.Min(all[0], r[0]), Math.Min(all[1], r[1]), Math.Max(all[2], r[2]), Math.Max(all[3], r[3]) };
            Reseal(all[0], all[1], all[2], all[3]);
            if (settled) foreach (int[] r in heldRects) OpenDoors(r[0], r[1], r[2], r[3]);
            LastRecomputed = all;
            heldRects.Clear();
        }

        private void Reseal(int c0, int r0, int c1, int r1)
        {
            if (narrowDirty != null) narrowDirty.Add(new[] { c0 - 2, r0 - 2, c1 + 2, r1 + 2 });
            if (!SealsAlike(c0 - 1, r0 - 1, c1 + 1, r1 + 1)) SealPockets();
            linksBefore.Clear();
        }

        /// <summary>
        /// Casillas de patios cerrados y otros rincones a los que no se llega andando desde el resto del mapa. No valen
        /// como puesto, cobertura ni destino: antes se mandaba allí a los bots y se quedaban empujando contra la tapia.
        /// </summary>
        private readonly bool[] sealedOff;
        private int[] zone;
        private int[] queue;
        private int main;

        private void SealPockets()
        {
            int n = Columns * Rows;
            if (zone == null)
            {
                zone = new int[n];
                queue = new int[n];
            }
            Array.Clear(zone, 0, n);
            int next = 0, largest = 0;
            main = 0;
            for (int seed = 0; seed < n; seed++)
            {
                if (blocked[seed] || zone[seed] != 0) continue;
                next++;
                int head = 0, tail = 0;
                queue[tail++] = seed;
                zone[seed] = next;
                while (head < tail)
                {
                    int c = queue[head++];
                    for (int k = 0; k < 9; k++)
                    {
                        if (k == 4 || !Linked(c, k % 3 - 1, k / 3 - 1)) continue;
                        int m = c + (k / 3 - 1) * Columns + k % 3 - 1;
                        if (zone[m] != 0) continue;
                        zone[m] = next;
                        queue[tail++] = m;
                    }
                }
                if (tail <= largest) continue;
                largest = tail;
                main = next;
            }
            for (int i = 0; i < n; i++)
            {
                bool shut = zone[i] != main;
                if (sealedOff[i] == shut) continue;
                sealedOff[i] = shut;
                Unsettle(i);
            }
        }

        /// <summary>
        /// Una puerta estrecha solo se cruza de frente: si el punto más despejado de la casilla de dentro o de la de
        /// fuera no queda enfilado con ella, la habitación entera quedaba cerrada para los bots aunque el jugador
        /// entrase. Se busca otra pareja de puntos que la cruce sin perder ninguno de los pasos que ya había.
        /// </summary>
        public void AlignDoors()
        {
            settled = true;
            if (fine) OpenDoors(0, 0, Columns - 1, Rows - 1);
        }

        /// <summary>Ya se sabe qué es interior y qué es calle (los recintos llegan después de la rejilla).</summary>
        private bool settled;

        private void OpenDoors(int c0, int r0, int c1, int r1)
        {
            bool again = true;
            for (int pass = 0; pass < 4 && again; pass++)
            {
                again = false;
                for (int row = Math.Max(1, r0 - 1); row <= Math.Min(Rows - 2, r1 + 1); row++)
                    for (int column = Math.Max(1, c0 - 1); column <= Math.Min(Columns - 2, c1 + 1); column++)
                    {
                        int cell = row * Columns + column;
                        if (blocked[cell] || !sealedOff[cell]) continue;
                        Recinto kind = RecintoAt(CellX(cell), CellY(cell));
                        if (kind == Recinto.Exterior || kind == Recinto.Macizo) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            int other = cell + (k == 0 ? -Columns : k == 1 ? Columns : k == 2 ? -1 : 1);
                            if (blocked[other] || sealedOff[other] || !Align(cell, other)) continue;
                            again = true;
                            break;
                        }
                    }
            }
        }

        private bool Align(int inside, int outside)
        {
            double[] a = Spots(inside), b = null;
            for (int i = 0; i < a.Length; i += 2)
            {
                if (b == null) b = Spots(outside);
                for (int j = 0; j < b.Length; j += 2)
                {
                    if (!Passes(a[i], a[i + 1], b[j], b[j + 1], FineClearance)) continue;
                    Move(inside, a[i], a[i + 1]);
                    Move(outside, b[j], b[j + 1]);
                    // Toda la habitación pasa a ser del pueblo.
                    int room = zone[inside];
                    for (int c = 0; c < zone.Length; c++)
                    {
                        if (zone[c] != room) continue;
                        zone[c] = main;
                        sealedOff[c] = false;
                        Unsettle(c);
                    }
                    if (narrowDirty != null) narrowDirty.Add(new[] { inside % Columns - 3, inside / Columns - 3, inside % Columns + 3, inside / Columns + 3 });
                    return true;
                }
            }
            return false;
        }

        /// <summary>Puntos de la casilla donde cabe un soldado y desde los que siguen valiendo todos sus pasos: x, y, x, y…</summary>
        private double[] Spots(int cell)
        {
            double cx = (cell % Columns + 0.5) * CellSize, cy = (cell / Columns + 0.5) * CellSize;
            Obstacle[] near = zones[Zone(cx, cy)];
            List<double> found = new List<double>();
            for (int k = 0; k < 81; k++)
            {
                int n = (k + 40) % 81;
                double x = cx + (n % 9 - 4) * 0.2, y = cy + (n / 9 - 4) * 0.2;
                bool fits = true;
                foreach (Obstacle o in near)
                {
                    if (o.Open || o.PedestrianOnly || !o.Near(x, y, FineClearance)) continue;
                    fits = false;
                    break;
                }
                foreach (Vehicle v in Vehicles) fits &= !v.Parked || v.DistanceTo(x, y) >= ParkedMargin;
                for (int i = 0; i < 9 && fits; i++)
                {
                    if (i == 4 || !Linked(cell, i % 3 - 1, i / 3 - 1)) continue;
                    int next = cell + (i / 3 - 1) * Columns + i % 3 - 1;
                    fits = Passes(x, y, CellX(next), CellY(next), FineClearance);
                }
                if (!fits) continue;
                found.Add(x);
                found.Add(y);
            }
            return found.ToArray();
        }

        private void Move(int cell, double x, double y)
        {
            int column = cell % Columns, row = cell / Columns;
            spotX[cell] = (sbyte)Math.Round((x - (column + 0.5) * CellSize) / SpotStep);
            spotY[cell] = (sbyte)Math.Round((y - (row + 0.5) * CellSize) / SpotStep);
            for (int k = 0; k < 9; k++)
            {
                int i = column + k % 3 - 1, j = row + k / 3 - 1, next = j * Columns + i;
                if (k == 4 || i < 0 || j < 0 || i >= Columns || j >= Rows || blocked[next]) continue;
                int back = 8 - k;
                if (!Passes(x, y, CellX(next), CellY(next), FineClearance)) continue;
                links[cell] |= (byte)(1 << (k > 4 ? k - 1 : k));
                links[next] |= (byte)(1 << (back > 4 ? back - 1 : back));
            }
        }

        /// <summary>Paso recto corto (menos de 5 m) con esa holgura.</summary>
        private bool Passes(double ax, double ay, double bx, double by, double margin)
        {
            foreach (Obstacle o in zones[Zone((ax + bx) / 2.0, (ay + by) / 2.0)])
                if (!o.Open && !o.PedestrianOnly && o.Enter(ax, ay, bx, by, margin) <= 1.0) return false;
            return true;
        }

        /// <summary>
        /// Casilla desde la que echa a andar quien está en ese punto. Con plantas reales una casilla puede tener un
        /// muro en medio: se toma la más cercana cuyo punto de paso se alcanza desde aquí.
        /// </summary>
        public int StandCell(double x, double y, int mirror)
        {
            int cell = CellAt(x, y);
            if (!fine) return cell;
            int best = -1;
            double nearest = double.MaxValue;
            int cx = cell % Columns, cy = cell / Columns;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    int i = cx + di * mirror, j = cy + dj * mirror;
                    if (i < 0 || j < 0 || i >= Columns || j >= Rows) continue;
                    int next = j * Columns + i;
                    if (!IsFree(next)) continue;
                    double dx = CellX(next) - x, dy = CellY(next) - y, d = dx * dx + dy * dy;
                    if (d >= nearest || !Passes(x, y, CellX(next), CellY(next), BodyRadius - 0.05)) continue;
                    nearest = d;
                    best = next;
                }
            return best >= 0 ? best : cell;
        }

        /// <summary>
        /// Paso a lo largo de una fachada girada: quien empuja en oblicuo contra ella resbala en vez de quedarse clavado.
        /// Devuelve el desplazamiento proyectado sobre el lado más cercano, o null si no hay tal fachada.
        /// </summary>
        public double[] Slide(double x, double y, double dx, double dy)
        {
            if (!fine) return null;
            Obstacle wall = Blocking(x + dx, y + dy);
            if (wall == null || wall.Points == null) return null;
            double best = double.MaxValue, tx = 0.0, ty = 0.0;
            double[] p = wall.Points;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
            {
                double ex = p[i] - p[j], ey = p[i + 1] - p[j + 1], l = Math.Sqrt(ex * ex + ey * ey);
                if (l < 1e-6) continue;
                double t = Math.Max(0.0, Math.Min(1.0, ((x - p[j]) * ex + (y - p[j + 1]) * ey) / (l * l)));
                double qx = x - p[j] - ex * t, qy = y - p[j + 1] - ey * t, d = qx * qx + qy * qy;
                if (d >= best) continue;
                best = d;
                tx = ex / l;
                ty = ey / l;
            }
            double along = dx * tx + dy * ty;
            return new[] { tx * along, ty * along };
        }

        /// <summary>Celdas que rehizo el último cambio de barricada, para las pruebas: c0, r0, c1, r1.</summary>
        public int[] LastRecomputed = new int[0];

        /// <summary>
        /// Rompe (open) o rehace una barricada. Solo se recalculan las celdas a las que su caja llega:
        /// el paso a 0,9 m, la cobertura a 2,6 m y la calle a 10 m.
        /// </summary>
        public void SetOpen(Barricade b, bool open)
        {
            SetOpen(b.Body, open);
        }

        /// <summary>Revisión 5: un muro pasa a medio derruir (bajo) o vuelve a estar entero.</summary>
        public void SetLowered(Obstacle body, bool lowered)
        {
            if (body.Lowered == lowered) return;
            body.Lowered = lowered;
            double reach = StreetReach + CellSize;
            int c0 = Math.Max(0, (int)((body.X0 - reach) / CellSize));
            int r0 = Math.Max(0, (int)((body.Y0 - reach) / CellSize));
            int c1 = Math.Min(Columns - 1, (int)((body.X1 + reach) / CellSize));
            int r1 = Math.Min(Rows - 1, (int)((body.Y1 + reach) / CellSize));
            Recompute(c0, r0, c1, r1);
            LastRecomputed = new int[] { c0, r0, c1, r1 };
        }

        /// <summary>F03-034: lo mismo para cualquier caja que se abre o se cierra en la partida (sacos terreros).</summary>
        public void SetOpen(Obstacle body, bool open)
        {
            if (body.Open == open) return;
            body.Open = open;
            double reach = StreetReach + CellSize;
            int c0 = Math.Max(0, (int)((body.X0 - reach) / CellSize));
            int r0 = Math.Max(0, (int)((body.Y0 - reach) / CellSize));
            int c1 = Math.Min(Columns - 1, (int)((body.X1 + reach) / CellSize));
            int r1 = Math.Min(Rows - 1, (int)((body.Y1 + reach) / CellSize));
            Recompute(c0, r0, c1, r1);
            LastRecomputed = new int[] { c0, r0, c1, r1 };
        }

        /// <summary>
        /// Más que el 0,9 de los muros: la caja va girada y, con 0,9, el paso entre dos casillas libres rozaba sus
        /// esquinas y dejaba a los soldados empujando contra ellas.
        /// </summary>
        public const double ParkedMargin = 0.9;

        /// <summary>
        /// Aparca (parked) o pone en marcha un camión: las casillas bajo su caja dejan de ser paso para los que van
        /// a pie y se recalculan solo esas. Antes de F03-026 nadie las evitaba y los camiones parados al borde del
        /// pueblo atascaban a quien pasaba.
        /// </summary>
        public void SetParked(Vehicle v, bool parked)
        {
            if (v.Parked == parked) return;
            v.Parked = parked;
            double reach = v.Model.Length / 2.0 + ParkedMargin + CellSize;
            int c0 = Math.Max(0, (int)((v.X - reach) / CellSize));
            int r0 = Math.Max(0, (int)((v.Y - reach) / CellSize));
            int c1 = Math.Min(Columns - 1, (int)((v.X + reach) / CellSize));
            int r1 = Math.Min(Rows - 1, (int)((v.Y + reach) / CellSize));
            Recompute(c0, r0, c1, r1);
        }

        private static bool Inside(Obstacle o, double x, double y, double margin)
        {
            return o.Near(x, y, margin);
        }

        public int CellAt(double x, double y)
        {
            int cx = Math.Max(0, Math.Min(Columns - 1, (int)(x / CellSize)));
            int cy = Math.Max(0, Math.Min(Rows - 1, (int)(y / CellSize)));
            return cy * Columns + cx;
        }

        public double CellX(int cell)
        {
            double x = (cell % Columns + 0.5) * CellSize;
            return fine ? x + spotX[cell] * SpotStep : x;
        }

        public double CellY(int cell)
        {
            double y = (cell / Columns + 0.5) * CellSize;
            return fine ? y + spotY[cell] * SpotStep : y;
        }

        public bool IsFree(int cell)
        {
            return !blocked[cell] && (!fine || !sealedOff[cell]);
        }

        /// <summary>Un camión cabe centrado en esta casilla con holgura para girar.</summary>
        public bool IsTruckFree(int cell)
        {
            if (!truckFree[cell]) return false;
            double x = CellX(cell), y = CellY(cell);
            foreach (Obstacle o in zones[Zone(x, y)])
                if (o.PedestrianOnly && o.X0 <= x && o.X1 >= x && o.Y0 <= y && o.Y1 >= y) return false;
            return true;
        }

        public bool IsCoverCell(int cell)
        {
            return IsFree(cell) && nearObstacle[cell];
        }

        public bool IsStreet(int cell)
        {
            return street[cell];
        }

        public bool Collides(double x, double y)
        {
            if (x < BodyRadius || y < BodyRadius || x > Width - BodyRadius || y > Height - BodyRadius) return true;
            foreach (Obstacle o in zones[Zone(x, y)])
            {
                if (!o.Open && !o.PedestrianOnly && Inside(o, x, y, BodyRadius)) return true;
            }
            return false;
        }

        /// <summary>Primer obstáculo cerrado que toca un cuerpo en ese punto, o null.</summary>
        public Obstacle Blocking(double x, double y)
        {
            foreach (Obstacle o in zones[Zone(x, y)])
            {
                if (!o.Open && !o.PedestrianOnly && Inside(o, x, y, BodyRadius)) return o;
            }
            return null;
        }

        /// <summary>Si un círculo de ese radio toca un obstáculo cerrado o se sale del mapa.</summary>
        public bool Touches(double x, double y, double radius)
        {
            if (x < radius || y < radius || x > Width - radius || y > Height - radius) return true;
            foreach (Obstacle o in radius < ZoneMargin ? zones[Zone(x, y)] : Obstacles)
            {
                if ((!o.Open || o.PedestrianOnly) && Inside(o, x, y, radius)) return true;
            }
            return false;
        }

        /// <summary>Distancia hasta el primer muro en una dirección, con un máximo.</summary>
        public double Reach(double x, double y, double ux, double uy, double limit)
        {
            if (fine) return SweepTall(x, y, x + ux * limit, y + uy * limit, true) * limit;
            double nearest = 1.0;
            double ex = x + ux * limit, ey = y + uy * limit;
            double x0 = Math.Min(x, ex), x1 = Math.Max(x, ex), y0 = Math.Min(y, ey), y1 = Math.Max(y, ey);
            foreach (int z in ZonesAlong(x, y, ex, ey))
                foreach (Obstacle o in zones[z])
                {
                    if (o.X1 < x0 || o.X0 > x1 || o.Y1 < y0 || o.Y0 > y1) continue;
                    if (o.Tall && !o.Open) nearest = Math.Min(nearest, o.Enter(x, y, x + ux * limit, y + uy * limit, 0.0));
                }
            return nearest * limit;
        }

        /// <summary>
        /// Primer muro alto en un segmento (fracción, 1 si no hay). Recorre las zonas por donde pasa en vez del millar
        /// de cuerpos de un pueblo entero: cada zona conoce lo que tiene a 3,1 m, así que basta un punto cada 5 m.
        /// </summary>
        private double SweepTall(double ax, double ay, double bx, double by, bool first)
        {
            double length = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            int steps = (int)(length / 5.0) + 1;
            double nearest = 1.0;
            int last = -1;
            for (int i = 0; i <= steps; i++)
            {
                double t = i / (double)steps;
                int zone = Zone(ax + (bx - ax) * t, ay + (by - ay) * t);
                if (zone == last) continue;
                last = zone;
                foreach (Obstacle o in zones[zone])
                {
                    if (!o.Tall || o.Open) continue;
                    double hit = o.Enter(ax, ay, bx, by, 0.0);
                    if (hit > 1.0) continue;
                    if (!first) return 0.0;
                    nearest = Math.Min(nearest, hit);
                }
                // Lo que aparezca más adelante queda ya detrás de este muro.
                if (nearest * length < t * length - 8.0) break;
            }
            return nearest;
        }

        public bool LineOfSight(double ax, double ay, double bx, double by)
        {
            if (fine) return SweepTall(ax, ay, bx, by, false) >= 1.0 && TerrainClear(ax, ay, bx, by);
            // Recorre exactamente las casillas de 4 m que cruza la recta (DDA) y solo mira los muros altos de cada
            // una: con miles de paredes de edificios huecos es varias veces más rápido que las zonas con margen.
            double x0 = Math.Min(ax, bx), x1 = Math.Max(ax, bx), y0 = Math.Min(ay, by), y1 = Math.Max(ay, by);
            sightStamp++;
            int cx = SightColumn(ax), cy = SightRow(ay), ex = SightColumn(bx), ey = SightRow(by);
            double dx = bx - ax, dy = by - ay;
            int sx = dx > 0 ? 1 : -1, sy = dy > 0 ? 1 : -1;
            double tdx = dx == 0 ? double.MaxValue : SightCell / Math.Abs(dx);
            double tdy = dy == 0 ? double.MaxValue : SightCell / Math.Abs(dy);
            double tx = dx == 0 ? double.MaxValue : ((dx > 0 ? (cx + 1) * SightCell : cx * SightCell) - ax) / dx;
            double ty = dy == 0 ? double.MaxValue : ((dy > 0 ? (cy + 1) * SightCell : cy * SightCell) - ay) / dy;
            for (int guard = 0; guard < 4096; guard++)
            {
                foreach (int i in sightCells[cy * sightColumns + cx])
                {
                    if (sightSeen[i] == sightStamp) continue;
                    sightSeen[i] = sightStamp;
                    Obstacle o = tall[i];
                    if (o.X1 < x0 || o.X0 > x1 || o.Y1 < y0 || o.Y0 > y1) continue;
                    if (!o.Open && !o.Lowered && o.Enter(ax, ay, bx, by) <= 1.0) return false;
                }
                if (cx == ex && cy == ey) break;
                if (tx < ty)
                {
                    if (tx > 1.0) break;
                    tx += tdx;
                    cx += sx;
                }
                else
                {
                    if (ty > 1.0) break;
                    ty += tdy;
                    cy += sy;
                }
                if (cx < 0 || cy < 0 || cx >= sightColumns || cy >= sightRows) break;
            }
            return TerrainClear(ax, ay, bx, by);
        }

        private const double SightCell = 4.0;
        private int sightColumns, sightRows;
        private int[][] sightCells;
        private int[] sightSeen;
        private int sightStamp;

        private int SightColumn(double x) { return Math.Max(0, Math.Min(sightColumns - 1, (int)Math.Floor(x / SightCell))); }
        private int SightRow(double y) { return Math.Max(0, Math.Min(sightRows - 1, (int)Math.Floor(y / SightCell))); }

        /// <summary>Índices de los muros altos (tall) que pisan cada casilla de 4 m, con un pelo de margen.</summary>
        private int[][] BuildSightCells()
        {
            sightColumns = (int)(Width / SightCell) + 1;
            sightRows = (int)(Height / SightCell) + 1;
            sightSeen = new int[tall.Length];
            List<int>[] lists = new List<int>[sightColumns * sightRows];
            for (int i = 0; i < tall.Length; i++)
            {
                Obstacle o = tall[i];
                int c0 = SightColumn(o.X0 - 0.01), c1 = SightColumn(o.X1 + 0.01), r0 = SightRow(o.Y0 - 0.01), r1 = SightRow(o.Y1 + 0.01);
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        int z = r * sightColumns + c;
                        if (lists[z] == null) lists[z] = new List<int>();
                        lists[z].Add(i);
                    }
            }
            int[][] result = new int[lists.Length][];
            for (int z = 0; z < lists.Length; z++) result[z] = lists[z] == null ? new int[0] : lists[z].ToArray();
            return result;
        }

        /// <summary>Protección de 'p' frente a 't' en sus 3 m más próximos: 0 ninguna, 1 baja, 2 alta.</summary>
        private int Zone(double x, double y)
        {
            int column = Math.Max(0, Math.Min(zoneColumns - 1, (int)(x / ZoneSize)));
            int row = Math.Max(0, Math.Min(zoneRows - 1, (int)(y / ZoneSize)));
            return row * zoneColumns + column;
        }

        /// <summary>
        /// Obstáculos a menos de 3,1 m de cada zona de 8 m, en el orden de Obstacles. Se reparte cada obstáculo
        /// en las zonas que toca: con edificios huecos hay miles de muros y recorrerlos todos por zona era lento.
        /// </summary>
        private Obstacle[][] BuildZones()
        {
            List<Obstacle>[] lists = new List<Obstacle>[zoneColumns * zoneRows];
            foreach (Obstacle o in Obstacles)
            {
                int c0 = Math.Max(0, (int)Math.Floor((o.X0 - ZoneMargin) / ZoneSize));
                int c1 = Math.Min(zoneColumns - 1, (int)Math.Floor((o.X1 + ZoneMargin) / ZoneSize));
                int r0 = Math.Max(0, (int)Math.Floor((o.Y0 - ZoneMargin) / ZoneSize));
                int r1 = Math.Min(zoneRows - 1, (int)Math.Floor((o.Y1 + ZoneMargin) / ZoneSize));
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        // Misma prueba que antes: la caja de la zona ampliada 3,1 m toca el obstáculo.
                        if (o.X1 < c * ZoneSize - ZoneMargin || o.X0 > (c + 1) * ZoneSize + ZoneMargin) continue;
                        if (o.Y1 < r * ZoneSize - ZoneMargin || o.Y0 > (r + 1) * ZoneSize + ZoneMargin) continue;
                        int z = r * zoneColumns + c;
                        if (lists[z] == null) lists[z] = new List<Obstacle>();
                        lists[z].Add(o);
                    }
            }
            Obstacle[][] result = new Obstacle[lists.Length][];
            for (int z = 0; z < lists.Length; z++) result[z] = lists[z] == null ? new Obstacle[0] : lists[z].ToArray();
            return result;
        }

        private const double ZoneMargin = 3.1;

        /// <summary>Zonas que recorre un segmento (con repeticiones si vuelve a una): muestras cada 4 m.</summary>
        private readonly List<int> segmentZones = new List<int>();
        private List<int> ZonesAlong(double ax, double ay, double bx, double by)
        {
            segmentZones.Clear();
            double length = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            int steps = (int)(length / (ZoneSize / 2.0)) + 1;
            int last = -1;
            for (int i = 0; i <= steps; i++)
            {
                double t = i / (double)steps;
                int z = Zone(ax + (bx - ax) * t, ay + (by - ay) * t);
                if (z == last || segmentZones.Contains(z)) continue;
                segmentZones.Add(z);
                last = z;
            }
            return segmentZones;
        }

        /// <summary>Revisión 6: mesetas del terreno. Sin ellas el campo es llano y la vista solo depende de los muros.</summary>
        public Mesa[] Mesas = new Mesa[0];
        private float[] heights;
        private double highest;
        /// <summary>Altura de los ojos sobre el suelo para la vista por encima de una loma.</summary>
        public const double EyeHeight = 1.5;

        /// <summary>Margen plano alrededor de cada casa y ancho de la transición a la ladera, en metros.</summary>
        public const double TerraceMargin = 1.0, TerraceBlend = 3.0;

        /// <summary>Huellas macizas (edificios de la galería) que asientan en terraza igual que las casas huecas.
        /// Se asignan antes que <see cref="Houses"/>, que es quien recalcula las terrazas.</summary>
        public Obstacle[] Pads = new Obstacle[0];

        /// <summary>
        /// Revisión 10: cada casa asienta en una terraza plana a la media de sus cuatro esquinas, con una transición
        /// corta a la ladera. Antes 12 de las 22 casas de la Vega quedaban sobre la rampa del casco (hasta 5 m entre
        /// esquinas): muros deformados y suelos interiores en rampa. Se hace sobre la ladera natural de las mesetas.
        /// </summary>
        private void TerraceHouses()
        {
            // Las cotas medidas traen ya la terraza de cada casa con puerta.
            if (heights == null || Mesas == null || Mesas.Length == 0) return;
            int stride = Columns + 1;
            for (int row = 0; row <= Rows; row++)
                for (int column = 0; column <= Columns; column++)
                {
                    double h = 0.0;
                    foreach (Mesa m in Mesas) h = Math.Max(h, m.At(column * CellSize, row * CellSize));
                    heights[row * stride + column] = (float)h;
                }
            // Dos pasadas: primero las transiciones y después las plataformas, que mandan sobre la transición de una vecina.
            List<Obstacle> plots = new List<Obstacle>();
            foreach (House h in houses) plots.Add(new Obstacle(h.X0, h.Y0, h.X1, h.Y1, true));
            if (Pads != null) plots.AddRange(Pads);
            for (int pass = 0; pass < 2; pass++)
            foreach (Obstacle house in plots)
            {
                double level = 0.0;
                foreach (double[] p in new[] { new[] { house.X0, house.Y0 }, new[] { house.X1, house.Y0 }, new[] { house.X1, house.Y1 }, new[] { house.X0, house.Y1 } })
                {
                    double natural = 0.0;
                    foreach (Mesa m in Mesas) natural = Math.Max(natural, m.At(p[0], p[1]));
                    level += natural / 4.0;
                }
                double reach = TerraceMargin + TerraceBlend;
                int c0 = Math.Max(0, (int)Math.Floor((house.X0 - reach) / CellSize)), c1 = Math.Min(Columns, (int)Math.Ceiling((house.X1 + reach) / CellSize));
                int r0 = Math.Max(0, (int)Math.Floor((house.Y0 - reach) / CellSize)), r1 = Math.Min(Rows, (int)Math.Ceiling((house.Y1 + reach) / CellSize));
                for (int row = r0; row <= r1; row++)
                    for (int column = c0; column <= c1; column++)
                    {
                        double x = column * CellSize, y = row * CellSize;
                        double dx = Math.Max(0.0, Math.Max(house.X0 - x, x - house.X1));
                        double dy = Math.Max(0.0, Math.Max(house.Y0 - y, y - house.Y1));
                        double d = Math.Sqrt(dx * dx + dy * dy);
                        if (d > reach) continue;
                        if ((pass == 0) == (d <= TerraceMargin)) continue;
                        double w = d <= TerraceMargin ? 1.0 : 1.0 - (d - TerraceMargin) / TerraceBlend;
                        int i = row * stride + column;
                        heights[i] = (float)(heights[i] + (level - heights[i]) * w);
                    }
            }
            EaseBanks(plots);
            highest = 0.0;
            foreach (float v in heights) highest = Math.Max(highest, v);
        }

        /// <summary>
        /// Entre dos terrazas a distinta cota quedaban taludes de más de 45 grados por los que pasaban calles y rutas.
        /// Se tienden repartiendo el desnivel por el terreno libre; las plataformas de las casas no se mueven.
        /// </summary>
        private void EaseBanks(List<Obstacle> plots)
        {
            const float most = (float)(0.68 * CellSize);
            int stride = Columns + 1, n = heights.Length;
            bool[] held = new bool[n];
            foreach (Obstacle p in plots)
                for (int row = Math.Max(0, (int)((p.Y0 - TerraceMargin) / CellSize)); row <= Math.Min(Rows, (int)((p.Y1 + TerraceMargin) / CellSize) + 1); row++)
                    for (int column = Math.Max(0, (int)((p.X0 - TerraceMargin) / CellSize)); column <= Math.Min(Columns, (int)((p.X1 + TerraceMargin) / CellSize) + 1); column++)
                    {
                        double dx = Math.Max(0.0, Math.Max(p.X0 - column * CellSize, column * CellSize - p.X1));
                        double dy = Math.Max(0.0, Math.Max(p.Y0 - row * CellSize, row * CellSize - p.Y1));
                        if (dx * dx + dy * dy <= TerraceMargin * TerraceMargin) held[row * stride + column] = true;
                    }
            // El rellano de cada puerta tampoco: un umbral no puede quedar en rampa.
            foreach (House h in houses)
                foreach (Door d in h.Doors)
                {
                    double x = d.Edge == 0 ? h.X0 - 1.5 : d.Edge == 1 ? h.X1 + 1.5 : h.X0 + d.Offset;
                    double y = d.Edge == 2 ? h.Y0 - 1.5 : d.Edge == 3 ? h.Y1 + 1.5 : h.Y0 + d.Offset;
                    int c = Math.Max(0, Math.Min(Columns - 1, (int)(x / CellSize))), r = Math.Max(0, Math.Min(Rows - 1, (int)(y / CellSize)));
                    held[r * stride + c] = held[r * stride + c + 1] = held[(r + 1) * stride + c] = held[(r + 1) * stride + c + 1] = true;
                }
            float[] eased = new float[n];
            // De una copia a otra: el resultado no depende del orden y los mapas con simetría la conservan.
            for (int pass = 0; pass < 24; pass++)
            {
                bool moved = false;
                Array.Copy(heights, eased, n);
                for (int row = 0; row <= Rows; row++)
                    for (int column = 0; column <= Columns; column++)
                    {
                        int i = row * stride + column;
                        if (held[i]) continue;
                        float low = float.MinValue, high = float.MaxValue;
                        if (column > 0) { low = Math.Max(low, heights[i - 1] - most); high = Math.Min(high, heights[i - 1] + most); }
                        if (column < Columns) { low = Math.Max(low, heights[i + 1] - most); high = Math.Min(high, heights[i + 1] + most); }
                        if (row > 0) { low = Math.Max(low, heights[i - stride] - most); high = Math.Min(high, heights[i - stride] + most); }
                        if (row < Rows) { low = Math.Max(low, heights[i + stride] - most); high = Math.Min(high, heights[i + stride] + most); }
                        float h = heights[i], want = low > high ? (low + high) / 2f : Math.Min(high, Math.Max(low, h));
                        if (Math.Abs(want - h) < 0.01f) continue;
                        eased[i] = h + (want - h) * 0.6f;
                        moved = true;
                    }
                float[] swap = heights;
                heights = eased;
                eased = swap;
                if (!moved) break;
            }
        }

        public void SetRelief(Mesa[] mesas)
        {
            Mesas = mesas;
            heights = null;
            highest = 0.0;
            if (mesas.Length == 0) return;
            heights = new float[(Columns + 1) * (Rows + 1)];
            for (int row = 0; row <= Rows; row++)
            {
                for (int column = 0; column <= Columns; column++)
                {
                    double h = 0.0;
                    foreach (Mesa m in mesas) h = Math.Max(h, m.At(column * CellSize, row * CellSize));
                    heights[row * (Columns + 1) + column] = (float)h;
                    highest = Math.Max(highest, h);
                }
            }
        }

        /// <summary>Hay relieve, de mesetas o medido.</summary>
        public bool HasRelief { get { return heights != null; } }

        /// <summary>Relieve medido: filas de norte a sur en decímetros, una cota por esquina de casilla. Trae ya las terrazas.</summary>
        public void SetLevels(List<int[]> levels)
        {
            Mesas = new Mesa[0];
            heights = new float[(Columns + 1) * (Rows + 1)];
            highest = 0.0;
            for (int row = 0; row <= Rows; row++)
                for (int column = 0; column <= Columns; column++)
                {
                    float h = levels[row][column] / 10f;
                    heights[row * (Columns + 1) + column] = h;
                    highest = Math.Max(highest, h);
                }
        }

        /// <summary>Edificios con planta real, tapias y muebles del escenario, para dibujarlos. Sus cuerpos ya están en Obstacles.</summary>
        public Planta[] Plantas { get { return plantas; } set { plantas = value ?? new Planta[0]; callejero = null; } }
        private Planta[] plantas = new Planta[0];
        /// <summary>Edificios de la galería con sus techos. Sus muros ya están en Obstacles.</summary>
        public Edificio[] Galeria { get { return galeria; } set { galeria = value ?? new Edificio[0]; callejero = null; } }
        private Edificio[] galeria = new Edificio[0];
        private Callejero callejero;

        private Callejero Index()
        {
            if (callejero != null) return callejero;
            List<Edificio> all = new List<Edificio>();
            foreach (House h in houses) all.Add(Edificio.Of(h));
            foreach (Planta p in plantas) all.Add(Edificio.Of(p));
            all.AddRange(galeria);
            return callejero = new Callejero(Width, Height, all.ToArray());
        }

        /// <summary>Todos los edificios del mapa, sea cual sea la orden que los puso.</summary>
        public Edificio[] Edificios { get { return Index().All; } }
        public Tapia[] Tapias = new Tapia[0];
        public Mueble[] Muebles = new Mueble[0];
        /// <summary>Clase de firme por metro cuadrado, o null.</summary>
        public byte[] Paving;
        /// <summary>Arroyos del escenario (Scenario.Arroyos): solo se pintan, se vadean por cualquier sitio.</summary>
        public double[][] Arroyos = new double[0][];

        private Pathfinder guia;
        /// <summary>Buscador de rutas compartido por las escuadras para elegir sitios a los que se llega andando.</summary>
        private Grueso grueso;
        /// <summary>Mapa grueso que orienta las rutas largas. Null si el mapa no pasa de 400.000 casillas: ahí no hace falta.</summary>
        internal Grueso Grueso { get { return grueso ?? (Columns * Rows > 400000 ? grueso = new Grueso(this) : null); } }

        private SearchNotebook notebook;
        internal SearchNotebook Notebook { get { return notebook ?? (notebook = new SearchNotebook(Columns * Rows)); } }

        public Pathfinder Guia { get { return guia ?? (guia = new Pathfinder(this)); } }

        private bool[] narrow;
        private int narrowVersion = -1;
        /// <summary>Rectángulos que han cambiado desde la última cuenta; null, hay que contar el mapa entero.</summary>
        private List<int[]> narrowDirty;

        /// <summary>
        /// Puerta, pasadizo o hueco de una sola casilla: quien se para ahí corta el paso. Lo es la casilla libre que
        /// separa a sus vecinas libres en dos grupos que no se tocan.
        /// </summary>
        public bool IsNarrow(int cell)
        {
            if (narrowVersion != Version)
            {
                if (narrow == null || narrowDirty == null)
                {
                    if (narrow == null) narrow = new bool[Columns * Rows];
                    EachRow(0, Rows - 1, row => { for (int c = row * Columns; c < (row + 1) * Columns; c++) narrow[c] = Splits(c); });
                }
                else
                    foreach (int[] d in narrowDirty)
                        for (int j = Math.Max(0, d[1]); j <= Math.Min(Rows - 1, d[3]); j++)
                            for (int i = Math.Max(0, d[0]); i <= Math.Min(Columns - 1, d[2]); i++) narrow[j * Columns + i] = Splits(j * Columns + i);
                narrowDirty = new List<int[]>();
                narrowVersion = Version;
            }
            return narrow[cell];
        }

        private bool Splits(int cell)
        {
            if (!IsFree(cell)) return false;
            int cx = cell % Columns, cy = cell / Columns, groups = 0;
            if (cx == 0 || cy == 0 || cx == Columns - 1 || cy == Rows - 1) return false;
            bool last = Opens(cell, 7);
            for (int k = 0; k < 8; k++)
            {
                bool now = Opens(cell, k);
                if (now && !last) groups++;
                last = now;
            }
            return groups > 1;
        }

        /// <summary>Vecina k, dando la vuelta: las rectas cuentan si se puede pasar; las esquinas, si están libres.</summary>
        private bool Opens(int cell, int k)
        {
            int dx = k == 0 || k == 4 ? 0 : k < 4 ? 1 : -1, dy = k == 2 || k == 6 ? 0 : k < 2 || k == 7 ? -1 : 1;
            int next = cell + dy * Columns + dx;
            return IsFree(next) && (!fine || (dx != 0 && dy != 0) || Linked(cell, dx, dy));
        }

        /// <summary>Altura del suelo: interpolación de la rejilla de 2 m. La misma para el núcleo y para Unity.</summary>
        public double Ground(double x, double y)
        {
            return pits == null ? Soil(x, y) : Soil(x, y) - PitAt(x, y);
        }

        /// <summary>
        /// El suelo sin los hoyos de la batalla. Lo que se calcula una vez y se guarda (caminos, cuestas) parte de este: si no, una
        /// partida cargada saldría distinta de la que siguió.
        /// </summary>
        public double Soil(double x, double y)
        {
            if (heights == null) return 0.0;
            double fx = Math.Max(0.0, Math.Min(Columns - 0.0001, x / CellSize));
            double fy = Math.Max(0.0, Math.Min(Rows - 0.0001, y / CellSize));
            int c = (int)fx, r = (int)fy;
            double u = fx - c, v = fy - r;
            int stride = Columns + 1;
            double a = heights[r * stride + c], b = heights[r * stride + c + 1];
            double d = heights[(r + 1) * stride + c], e = heights[(r + 1) * stride + c + 1];
            return (a * (1 - u) + b * u) * (1 - v) + (d * (1 - u) + e * u) * v;
        }

        /// <summary>La loma no tapa la línea entre los ojos de dos soldados.</summary>
        public bool TerrainClear(double ax, double ay, double bx, double by)
        {
            if (heights == null) return true;
            double ha = Ground(ax, ay) + EyeHeight;
            double hb = Ground(bx, by) + EyeHeight;
            if (Math.Min(ha, hb) > highest + 0.3) return true;
            double length = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            int steps = (int)(length / 1.5);
            for (int i = 1; i < steps; i++)
            {
                double t = i / (double)steps;
                if (Ground(ax + (bx - ax) * t, ay + (by - ay) * t) > ha + (hb - ha) * t - 0.3) return false;
            }
            return true;
        }

        public int CoverAgainst(double px, double py, double tx, double ty)
        {
            double dx = tx - px;
            double dy = ty - py;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < 0.01) return 0;
            double reach = Math.Min(1.0, 3.0 / distance);
            int best = 0;
            double ex = px + dx * reach, ey = py + dy * reach;
            double x0 = Math.Min(px, ex), x1 = Math.Max(px, ex), y0 = Math.Min(py, ey), y1 = Math.Max(py, ey);
            foreach (Obstacle o in zones[Zone(px, py)])
            {
                if (o.X1 < x0 || o.X0 > x1 || o.Y1 < y0 || o.Y0 > y1) continue;
                if (!o.Open && !o.PedestrianOnly && !o.Water && o.Enter(px, py, ex, ey) <= 1.0)
                {
                    best = Math.Max(best, o.Tall ? 2 : 1);
                    if (best == 2) break;
                }
            }
            return best;
        }

        /// <summary>Indica si un cuerpo cabe en línea recta entre dos puntos.</summary>
        public bool WalkableLine(double ax, double ay, double bx, double by)
        {
            const double pad = BodyRadius + 0.1;
            double x0 = Math.Min(ax, bx) - pad, x1 = Math.Max(ax, bx) + pad, y0 = Math.Min(ay, by) - pad, y1 = Math.Max(ay, by) + pad;
            foreach (int z in ZonesAlong(ax, ay, bx, by))
                foreach (Obstacle o in zones[z])
                {
                    if (o.X1 < x0 || o.X0 > x1 || o.Y1 < y0 || o.Y0 > y1) continue;
                    if (!o.Open && !o.PedestrianOnly && o.Enter(ax, ay, bx, by, pad) <= 1.0) return false;
                }
            foreach (Vehicle v in Vehicles)
            {
                if (!v.Parked) continue;
                double length = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                int steps = (int)(length / 0.5) + 1;
                for (int i = 0; i <= steps; i++)
                {
                    double t = i / (double)steps;
                    double px = ax + (bx - ax) * t;
                    double py = ay + (by - ay) * t;
                    double d = v.DistanceTo(px, py);
                    if (d < BodyRadius + 0.1) return false;
                    // Tampoco por las casillas que tapa: al pisarlas, el soldado se aparta hacia atrás y oscila.
                    if (d < ParkedMargin + CellSize && i > 0 && !IsFree(CellAt(px, py))) return false;
                }
            }
            return true;
        }

        /// <summary>Celda libre más próxima, buscando en anillos.</summary>
        /// <summary>Qué hay en ese punto: calle, interior, patio, pasadizo... Vale para cualquier clase de edificio.</summary>
        public Recinto RecintoAt(double x, double y)
        {
            return Index().At(x, y);
        }

        /// <summary>F03-040: punto dentro de algún edificio, bajo su techo (con o sin puertas). Un patio no cuenta.</summary>
        public bool InsideHouse(double x, double y)
        {
            Recinto r = RecintoAt(x, y);
            return r == Recinto.Interior || r == Recinto.Macizo;
        }

        /// <summary>Hay un techo encima: dentro de una casa, en un pasadizo o bajo un soportal.</summary>
        public bool Covered(double x, double y)
        {
            return InsideHouse(x, y) || RecintoAt(x, y) == Recinto.Pasadizo;
        }

        /// <summary>Sitio para aparecer: calle, campo o paso cubierto; nunca una habitación, un corral ni una ruina.</summary>
        public bool OpenGround(double x, double y)
        {
            Recinto r = RecintoAt(x, y);
            return r == Recinto.Exterior || r == Recinto.Pasadizo;
        }

        public int NearestFree(double x, double y, int mirror)
        {
            return NearestFree(x, y, mirror, false);
        }

        /// <summary>Casilla libre más cercana; con 'outdoors', además fuera de toda casa (para aparecer en la calle).</summary>
        public int NearestFree(double x, double y, int mirror, bool outdoors)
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
                        if (!IsFree(cell) || (outdoors && !OpenGround(CellX(cell), CellY(cell)))) continue;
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
