using System;
using System.Collections.Generic;
using System.Text;

namespace Frente.Core
{
    public static class TextTools
    {
        public static string[] Cut(string text, string separator)
        {
            List<string> parts = new List<string>();
            char[] t = text.ToCharArray();
            char[] s = separator.ToCharArray();
            int start = 0;
            int i = 0;
            while (i <= t.Length - s.Length)
            {
                bool equal = true;
                for (int k = 0; k < s.Length && equal; k++) equal = t[i + k] == s[k];
                if (!equal)
                {
                    i++;
                    continue;
                }
                parts.Add(new string(t, start, i - start));
                i += s.Length;
                start = i;
            }
            parts.Add(new string(t, start, t.Length - start));
            return ToArray(parts);
        }

        public static string[] Words(string line)
        {
            List<string> words = new List<string>();
            char[] t = line.ToCharArray();
            int start = -1;
            for (int i = 0; i <= t.Length; i++)
            {
                bool space = i == t.Length || t[i] == ' ' || t[i] == '\t' || t[i] == '\r';
                if (!space && start < 0) start = i;
                if (space && start >= 0)
                {
                    words.Add(new string(t, start, i - start));
                    start = -1;
                }
            }
            return ToArray(words);
        }

        private static string[] ToArray(List<string> list)
        {
            string[] result = new string[list.Count];
            int n = 0;
            foreach (string item in list)
            {
                result[n] = item;
                n++;
            }
            return result;
        }

        /// <summary>Número con punto decimal, sin depender del idioma del equipo. NaN si no lo es.</summary>
        public static double Number(string word)
        {
            char[] t = word.ToCharArray();
            int i = t.Length > 0 && t[0] == '-' ? 1 : 0;
            double value = 0.0;
            double scale = 0.0;
            bool digits = false;
            for (; i < t.Length; i++)
            {
                if (t[i] == '.' && scale == 0.0)
                {
                    scale = 1.0;
                    continue;
                }
                if (t[i] < '0' || t[i] > '9') return double.NaN;
                digits = true;
                value = value * 10.0 + (t[i] - '0');
                scale *= 10.0;
            }
            if (!digits) return double.NaN;
            if (scale > 0.0) value /= scale;
            return t[0] == '-' ? -value : value;
        }
    }

    /// <summary>Fase de una ofensiva: sectores que hay que tomar y bases de cada bando.</summary>
    public sealed class Phase
    {
        public int[] Sectors = new int[0];
        public double Base0;
        public double Base1;
        /// <summary>P1 · Era: punto de aparición propio de esta fase por bando (NaN = la línea de su base).</summary>
        public readonly double[] SpawnX = { double.NaN, double.NaN };
        public readonly double[] SpawnY = { double.NaN, double.NaN };
    }

    /// <summary>
    /// Punto de cámara del escenario para comparar el mapa. Solo es presentación: no entra en el mundo,
    /// no se refleja con symmetry y no afecta a la simulación. Rumbo en grados: 0 mira hacia +y del núcleo,
    /// 90 hacia +x. Inclinación en grados, positiva hacia abajo.
    /// </summary>
    public sealed class ScenarioCamera
    {
        public readonly string Name;
        public readonly double X;
        public readonly double Y;
        public readonly double Height;
        public readonly double Heading;
        public readonly double Pitch;

        public ScenarioCamera(string name, double x, double y, double height, double heading, double pitch)
        {
            Name = name;
            X = x;
            Y = y;
            Height = height;
            Heading = heading;
            Pitch = pitch;
        }
    }

    /// <summary>Revisión 6: pieza de ropaje visual de un escenario (ver Scenario.GroundDress y SolidDress).</summary>
    public sealed class Dressing
    {
        public readonly string Kind;
        public readonly double X0;
        public readonly double Y0;
        public readonly double X1;
        public readonly double Y1;
        public readonly double Turn;
        /// <summary>Edificio de la galería hueco: sin muro macizo; sus paredes reales van como 'wall' y 'cover'.</summary>
        public bool Hollow;
        /// <summary>Cotas de sus pisos altos sobre el suelo de la planta baja, medidas en el modelo.</summary>
        public double[] Floors = new double[0];

        public Dressing(string kind, double x0, double y0, double x1, double y1, double turn)
        {
            Kind = kind;
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            Turn = turn;
        }

        /// <summary>El puente cubre un cauce en una sola dirección, con 0,6 m para el radio del soldado.</summary>
        public bool Crosses(Obstacle water, out bool northSouth)
        {
            // Un puente norte-sur cruza en y y comparte una franja transitable en x.
            // Puede empezar exactamente en el borde del rectángulo: su plataforma sigue en el siguiente.
            northSouth = Y0 <= water.Y0 + 0.600001 && Y1 >= water.Y1 - 0.600001
                && X1 >= water.X0 && X0 <= water.X1;
            // Uno oeste-este cruza en x y comparte una franja transitable en y.
            bool westEast = X0 <= water.X0 + 0.600001 && X1 >= water.X1 - 0.600001
                && Y1 >= water.Y0 && Y0 <= water.Y1;
            return northSouth || westEast;
        }
    }

    public sealed class ScenarioResult
    {
        public Scenario Scenario;
        public string Error = "";
        /// <summary>Órdenes expandidas, conservadas solo durante la lectura de una planta.</summary>
        internal readonly List<Scenario.ExpandedOrder> Orders = new List<Scenario.ExpandedOrder>();
    }

    /// <summary>
    /// L0-01 · Piezas de medida del campo de pruebas plano. El núcleo solo distingue muro alto (tapa la vista, no se
    /// franquea) y cobertura baja (protege, deja ver y se salta); estas alturas son las que Unity dibuja sobre esas
    /// huellas, y las pruebas comprueban que encajan con las reglas del núcleo (ojos, cuerpo y arco del franqueo).
    /// </summary>
    public static class FlatRange
    {
        /// <summary>Muro de pruebas: más alto que un soldado de pie, no se franquea.</summary>
        public const double WallHeight = 2.4;
        /// <summary>Parapeto: cobertura baja por debajo de los ojos de un soldado agachado.</summary>
        public const double LowCoverHeight = 1.0;
        /// <summary>Escalón de franqueo: el obstáculo bajo más pequeño que se cruza con Espacio.</summary>
        public const double StepHeight = 0.5;
        /// <summary>Ventana estándar: alféizar a 0,9 m y hueco de 1,2 por 1,2 m (dintel a 2,1 m).</summary>
        public const double WindowSill = 0.9;
        public const double WindowTop = 2.1;
        public const double WindowWidth = 1.2;
        /// <summary>Paso libre bajo el dintel de las puertas de las casas (BattlefieldView.DoorClear).</summary>
        public const double DoorClear = 2.2;
        /// <summary>Distancias a la línea de tiro: el núcleo coloca cada escuadra de blancos a 50 m más que la anterior.</summary>
        public static readonly double[] TargetDistances = { 50.0, 100.0, 150.0, 200.0 };
        /// <summary>Ropajes de cuerpo bajo (sobre un 'cover') y alto (sobre un 'wall').</summary>
        public static readonly string[] LowKinds = { "parapeto", "escalon", "ventana" };
        public static readonly string[] TallKinds = { "muro" };

        public static bool IsPiece(string kind)
        {
            return Array.IndexOf(LowKinds, kind) >= 0 || Array.IndexOf(TallKinds, kind) >= 0;
        }

        /// <summary>Altura de la pieza en metros; la ventana devuelve la del alféizar.</summary>
        public static double Height(string kind)
        {
            switch (kind)
            {
                case "muro": return WallHeight;
                case "parapeto": return LowCoverHeight;
                case "escalon": return StepHeight;
                case "ventana": return WindowSill;
                default: return double.NaN;
            }
        }
    }

    /// <summary>
    /// Escenario leído de un texto sencillo, una orden por línea. Se valida entero antes de jugar:
    /// un escenario imposible se rechaza con el motivo.
    /// </summary>
    public sealed partial class Scenario
    {
        internal sealed class ExpandedOrder
        {
            public string[] Words;
            public string Line;
            public string Source;
            public int Number;
            /// <summary>Fila de 'cotas' o, si Paving, de 'firme', ya leída; entonces no hay Words.</summary>
            public int[] Row;
            public bool Paving;
        }

        public const int Version = 1;

        public string Name = "";
        public double Width;
        public double Height;
        public bool Mirror;
        /// <summary>Callejones de menos de 3 m en un mapa de muros rectos: las casillas buscan su punto de paso ('rejilla fina').</summary>
        public bool Tight;
        /// <summary>Para qué sirve el mapa ('clase'): jugable, historico, experimental, entrenamiento, galeria (muestra de modelos) o antiguo.</summary>
        public string Purpose = "";
        public static readonly string[] Purposes = { "jugable", "historico", "experimental", "entrenamiento", "galeria", "antiguo" };
        public readonly List<Obstacle> Pieces = new List<Obstacle>();
        public readonly List<Sector> Sectors = new List<Sector>();
        public readonly List<Phase> Phases = new List<Phase>();
        public readonly List<ScenarioCamera> Cameras = new List<ScenarioCamera>();
        public readonly List<(double X, double Y, string Name)> Landmarks = new List<(double X, double Y, string Name)>();
        public readonly List<House> Houses = new List<House>();
        public const int MaxHouses = 48;
        /// <summary>Revisión 6: mesetas del terreno, sin reflejar.</summary>
        public readonly List<Mesa> Mesas = new List<Mesa>();
        /// <summary>Revisión 6: ropaje visual (vías, puentes, fábricas...) sin reflejar. Unity lo dibuja; el núcleo no lo usa.</summary>
        public readonly List<Dressing> Dresses = new List<Dressing>();
        /// <summary>Rectángulos bajo techo de los edificios huecos de la galería: x0, y0, x1, y1.</summary>
        public readonly List<double[]> Techos = new List<double[]>();
        /// <summary>Pueblo con plantas reales: edificios girados, tapias, muebles, arbolado (x, y, radio de copa) y terreno medido.</summary>
        public readonly List<Planta> Plantas = new List<Planta>();
        public readonly List<Tapia> Tapias = new List<Tapia>();
        /// <summary>Franja de norte a sur en la que despliegan los bandos; BaseBottom 0 es el alto entero del mapa.</summary>
        public double BaseTop, BaseBottom;
        /// <summary>Franja propia del bando 1, si sale de otra altura del mapa; RivalBottom 0 es la misma.</summary>
        public double RivalTop, RivalBottom;
        public readonly List<Mueble> Muebles = new List<Mueble>();
        public readonly List<double[]> Trees = new List<double[]>();
        public readonly Terreno Terreno = new Terreno();
        private bool noAsphalt;
        /// <summary>Calles declaradas una sola vez, en X/Y del escenario, no rectángulos ambiguos.</summary>
        public readonly List<StreetSegment> Streets = new List<StreetSegment>();
        /// <summary>Revisión 6: ficha del mapa para el menú. MapName agrupa los escenarios de un mismo mapa.</summary>
        public string MapName = "";
        public string About = "";
        public readonly List<string> Features = new List<string>();
        /// <summary>Ropaje a ras de suelo: no ocupa sitio en el núcleo y puede ir en cualquier parte.</summary>
        public static readonly string[] GroundDress = { "road", "path", "rails", "platform", "field", "vines", "olives", "orchard", "plaza", "bridge", "railbridge", "footbridge", "rocks", "trees", "beds", "steps",
            // L0-01: franja pintada en el suelo (línea de tiro, marcas de distancia, zona del soldado de referencia).
            "marca",
            // Riego de la comarca: presa de la toma, paso enterrado bajo una calle y arqueta de reparto.
            "azud", "paso_agua", "partidor" };
        /// <summary>Dos tramos de agua son el mismo cauce si comparten más de 1,3 m de borde.</summary>
        public static bool WaterJoins(Obstacle a, Obstacle b)
        {
            double x = Math.Min(a.X1, b.X1) - Math.Max(a.X0, b.X0), y = Math.Min(a.Y1, b.Y1) - Math.Max(a.Y0, b.Y0);
            return x > -0.001 && y > -0.001 && Math.Max(x, y) > 1.3;
        }

        /// <summary>Pasos fluviales: además de dibujarse, abren la única franja transitable del agua que cruzan.</summary>
        public static bool IsBridge(string kind)
        {
            return kind.Equals("bridge") || kind.Equals("railbridge") || kind.Equals("footbridge");
        }
        /// <summary>Ropaje de un cuerpo: debe coincidir con un 'wall', un 'cover' o una casa del escenario.</summary>
        public static readonly string[] SolidDress = { "station", "locomotive", "wagon", "factory", "chimney", "mill", "watermill", "warehouse", "castle", "tower", "citywall", "hospital", "chapel", "workshop", "sawmill", "tank", "stable", "tall", "ruin", "tent", "crates", "machinery", "well",
            // P3: piezas de Blender sobre una casa (aragonesa, pajar) o sobre el pilón de una fuente.
            "aragonesa", "pajar", "fuente",
            // L0-01: piezas de medida del campo de pruebas (FlatRange).
            "muro", "parapeto", "escalon", "ventana",
            // P3-06: utilería de Blender, cada una sobre su 'cover' (baja) o su 'wall' (alta: la leñera).
            "carro", "barriles", "sacos", "abrevadero", "lenera", "tinajas",
            // P3-07: variantes de casa con los mismos módulos (casa baja con corral y casa de esquina).
            "casabaja", "esquina" };
        /// <summary>Barricadas rompibles, sin reflejar.</summary>
        public readonly List<Obstacle> Barricades = new List<Obstacle>();
        public const int MaxBarricades = 16;
        /// <summary>F03-034: anclajes de sacos terreros (con el espejo, el doble).</summary>
        public readonly List<Obstacle> Sandbags = new List<Obstacle>();
        public const int MaxSandbags = 16;
        /// <summary>Revisión 5: muros (alto) y vallas (bajo) destructibles, sin reflejar.</summary>
        public readonly List<Obstacle> Breakables = new List<Obstacle>();
        public const int MaxBreakables = 48;
        /// <summary>Estado con el que empieza cada muro destructible (Breakable.Intact a Destroyed): ruinas del mapa.</summary>
        public readonly List<int> BreakableStates = new List<int>();
        private static readonly string[] StateNames = { "intact", "damaged", "partial", "destroyed" };
        /// <summary>Camiones sin reflejar: posición, rumbo como las cámaras (0 hacia +y, 90 hacia +x) y bando.</summary>
        /// <summary>Arroyos que se vadean, de arriba abajo: por punto, x, y, semiancho del agua, su cota (0, pegada al suelo), eje del cauce y semiancho de la grava.</summary>
        public readonly List<double[]> Arroyos = new List<double[]>();
        public const int ArroyoCampos = 7;
        public readonly List<double[]> Trucks = new List<double[]>();
        public const int MaxTrucks = 8;
        /// <summary>Coches, motos, bicicletas y camiones puestos con 'vehicle': posición, rumbo, bando y clase.</summary>
        public readonly List<double[]> Fleet = new List<double[]>();
        public const int MaxFleet = 48;
        /// <summary>Cañones de posición: x, y y rumbo, y el sector que da el cañón a quien lo tenga.</summary>
        public readonly List<(double X, double Y, double Heading, string Flag, bool Light)> Guns = new List<(double, double, double, string, bool)>();
        /// <summary>Zonas de salida exclusivas: x, y, radio y bando.</summary>
        public readonly List<double[]> Zones = new List<double[]>();
        /// <summary>Puntos de desembarco sin reflejar: x, y y bando.</summary>
        public readonly List<double[]> Dropoffs = new List<double[]>();
        public const int MaxCameras = 8;
        public readonly MatchConfig Config = new MatchConfig();
        public double Base0 = 10.0;
        public double Base1;

        public static ScenarioResult Read(string text)
        {
            return Read(text, null);
        }

        /// <summary>
        /// Lee un escenario y resuelve sus plantas 'include' desde la carpeta del archivo.
        /// El resolver recibe una ruta relativa segura y devuelve su contenido; la ruta sirve para anidar y detectar ciclos.
        /// El escenario serializado conserva las órdenes expandidas: cargar una batalla no necesita los archivos originales.
        /// </summary>
        public static ScenarioResult Read(string text, Func<string, string> include)
        {
            return Read(text, include, null, new List<string>());
        }

        private static string IncludePath(string source, string name, out string error)
        {
            string relative = name.Replace('\\', '/');
            if (relative.Length == 0 || relative[0] == '/' || relative.IndexOf(':') >= 0 || relative.IndexOf('\0') >= 0)
            {
                error = "la ruta de include debe ser relativa y quedar dentro de la carpeta del escenario";
                return null;
            }
            int slash = source == null ? -1 : source.LastIndexOf('/');
            string parent = slash < 0 ? "" : source.Substring(0, slash + 1);
            List<string> parts = new List<string>();
            foreach (string part in TextTools.Cut(parent + relative, "/"))
            {
                if (part.Equals("") || part.Equals(".")) continue;
                if (part.Equals(".."))
                {
                    if (parts.Count == 0)
                    {
                        error = "la ruta de include debe ser relativa y quedar dentro de la carpeta del escenario";
                        return null;
                    }
                    parts.RemoveAt(parts.Count - 1);
                }
                else parts.Add(part);
            }
            error = "";
            return string.Join("/", parts.ToArray());
        }

        private static ScenarioResult Read(string text, Func<string, string> include, string source, List<string> ancestors)
        {
            ScenarioResult result = new ScenarioResult();
            Scenario s = new Scenario();
            string[] lines = TextTools.Cut(text, "\n");
            bool versioned = false;
            List<string> children = new List<string>(ancestors);
            if (source != null) children.Add(source);
            List<ExpandedOrder> orders = result.Orders;
            for (int n = 0; n < lines.Length; n++)
            {
                int[] row = versioned || source != null ? FastRow(lines[n]) : null;
                if (row != null)
                {
                    versioned = true;
                    orders.Add(new ExpandedOrder { Row = row, Paving = lines[n][0] == 'f', Source = source, Number = n + 1 });
                    continue;
                }
                string[] w = TextTools.Words(lines[n]);
                if (w.Length == 0 || w[0].StartsWith("#")) continue;
                if (!versioned)
                {
                    bool known = w[0].Equals("version") && w.Length == 2 && TextTools.Number(w[1]) == Version;
                    if (known)
                    {
                        if (source != null)
                        {
                            result.Error = source + ", línea " + (n + 1) + ": una planta no repite la orden 'version'; solo la lleva el escenario raíz";
                            return result;
                        }
                        versioned = true;
                        continue;
                    }
                    if (source == null)
                    {
                        result.Error = "línea " + (n + 1) + ": la primera orden debe ser 'version " + Version + "'";
                        return result;
                    }
                    // Las plantas contienen órdenes, no una cabecera de escenario independiente.
                    versioned = true;
                }
                if (!w[0].Equals("include"))
                {
                    orders.Add(new ExpandedOrder { Words = w, Line = lines[n].Trim(), Source = source, Number = n + 1 });
                    continue;
                }
                string problem = null;
                if (include == null) problem = "este escenario no tiene carpeta para resolver 'include'";
                else if (w.Length != 2) problem = "se esperaba: include archivo.inc";
                else
                {
                    string pathError;
                    string child = IncludePath(source, w[1], out pathError);
                    if (child == null) problem = pathError;
                    else if (children.Contains(child)) problem = "include circular: " + child;
                    else
                    {
                        string contents = null;
                        try { contents = include(child); }
                        catch (System.Exception e) when (e is System.IO.IOException || e is System.UnauthorizedAccessException || e is System.ArgumentException || e is System.NotSupportedException)
                        {
                            contents = null;
                        }
                        if (contents == null) problem = "no se puede leer la planta " + child;
                        else
                        {
                            ScenarioResult nested = Read(contents, include, child, children);
                            if (!nested.Error.Equals(""))
                            {
                                result.Error = source == null ? nested.Error : source + " -> " + nested.Error;
                                return result;
                            }
                            orders.AddRange(nested.Orders);
                            continue;
                        }
                    }
                }
                result.Error = (source == null ? "" : source + ", ") + "línea " + (n + 1) + ": " + problem;
                return result;
            }
            foreach (ExpandedOrder order in orders)
            {
                if (order.Row != null)
                {
                    s.AddRow(order.Row, order.Paving);
                    continue;
                }
                // Lo que retoca el relieve se comprueba en el escenario raíz: una planta suelta puede no llevarlo.
                if (source != null && s.Terreno.Levels.Count < 2 && (order.Words[0].Equals("camino") || order.Words[0].Equals("explanada"))) continue;
                string problem = s.Apply(order.Words, order.Line);
                if (problem.Equals("")) continue;
                result.Error = (order.Source == null ? "" : order.Source + ", ") + "línea " + order.Number + ": " + problem;
                return result;
            }
            if (source != null) return result;
            result.Error = versioned ? s.Validate() : "el escenario está vacío";
            if (result.Error.Equals("")) result.Scenario = s;
            return result;
        }

        private void AddRow(int[] row, bool paving)
        {
            for (int i = 1; noAsphalt && paving && i < row.Length; i += 2) if (row[i] == 3) row[i] = 2;
            (paving ? Terreno.Paving : Terreno.Levels).Add(row);
        }

        /// <summary>Fila de 'cotas' o 'firme' leída de una pasada: son casi todo el archivo. Null si algo no cuadra, y se lee por el camino normal, que lo explica.</summary>
        private static int[] FastRow(string line)
        {
            bool paving = line.StartsWith("firme ", StringComparison.Ordinal);
            if (!paving && !line.StartsWith("cotas ", StringComparison.Ordinal)) return null;
            int count = 0;
            for (int i = 6; i < line.Length; i++) if (line[i] >= '0' && line[i] <= '9' && line[i - 1] == ' ') count++;
            if (count == 0 || paving && count % 2 != 0) return null;
            int[] row = new int[count];
            int at = 0, value = -1;
            for (int i = 6; i <= line.Length; i++)
            {
                char c = i < line.Length ? line[i] : ' ';
                if (c >= '0' && c <= '9')
                {
                    value = Math.Max(0, value) * 10 + c - '0';
                    if (value > 9000) return null;
                }
                else if (c == ' ')
                {
                    if (value >= 0) row[at++] = value;
                    value = -1;
                }
                else if (c != '\r') return null;
            }
            return at == count ? row : null;
        }

        private static bool Numbers(string[] w, int from, int count)
        {
            if (w.Length != from + count) return false;
            for (int i = from; i < w.Length; i++)
            {
                if (double.IsNaN(TextTools.Number(w[i]))) return false;
            }
            return true;
        }

        private static double At(string[] w, int i)
        {
            return TextTools.Number(w[i]);
        }

        private static double[] Coordinates(string[] w, int from)
        {
            double[] points = new double[w.Length - from];
            for (int i = 0; i < points.Length; i++) points[i] = At(w, from + i);
            return points;
        }

        /// <summary>solar|pasadizo estilo alero x y ... y casa estilo alero lado@metros x y ... (la puerta); soportal estilo alero lado@arcos@fondo[@apuntado|dintel] x y ...</summary>
        private string ReadPlanta(string[] w)
        {
            bool hollow = w[0].Equals("casa");
            bool arcade = w[0].Equals("soportal");
            int from = hollow || arcade ? 4 : 3;
            string usage = "se esperaba: " + w[0] + " " + string.Join("|", Planta.Styles) + " alero" + (hollow ? " lado@metros" : arcade ? " lado@arcos@fondo" : "") + " x y x y x y ...";
            if (w.Length < from + 6 || (w.Length - from) % 2 != 0 || !Numbers(w, from, w.Length - from) || Array.IndexOf(Planta.Styles, w[1]) < 0) return usage;
            double eaves = At(w, 2);
            if (!(eaves >= 2.0 && eaves <= 40.0)) return "el alero debe estar entre 2 y 40 m";
            double[] points = Coordinates(w, from);
            for (int i = 0, j = points.Length - 2; i < points.Length; j = i, i += 2)
                if (Math.Abs(points[i] - points[j]) + Math.Abs(points[i + 1] - points[j + 1]) < 0.02) return "la planta repite un punto";
            if (Polygon.SignedArea(points) < 1.0) return "la planta debe recorrerse en el sentido de las agujas del reloj y medir más de 1 m2";
            int edge = -1;
            double offset = 0.0;
            if (hollow)
            {
                string[] door = TextTools.Cut(w[3], "@");
                if (door.Length != 2) return usage;
                double side = TextTools.Number(door[0]);
                offset = TextTools.Number(door[1]);
                if (double.IsNaN(side) || double.IsNaN(offset) || side < 0 || side >= points.Length / 2) return "la puerta está en un lado que no existe";
                edge = (int)side;
            }
            if (arcade)
            {
                string[] part = TextTools.Cut(w[3], "@");
                if (part.Length != 3 && (part.Length != 4 || Array.IndexOf(Planta.Shapes, part[3]) < 0)) return usage;
                double side = TextTools.Number(part[0]), arches = TextTools.Number(part[1]), depth = TextTools.Number(part[2]);
                if (double.IsNaN(side) || double.IsNaN(arches) || double.IsNaN(depth) || side < 0 || side >= points.Length / 2 || arches < 1 || arches > 12) return "el soportal está en un lado que no existe o no tiene de 1 a 12 arcos";
                if (depth < 1.8 || depth > 8.0) return "el fondo del soportal debe estar entre 1,8 y 8 m";
                Planta porch = new Planta(w[1], eaves, points, (int)side, (int)arches, depth) { Shape = part.Length == 4 ? part[3] : "" };
                if ((porch.Side((int)side)[4] - Planta.Pillar) / (int)arches - Planta.Pillar < 1.9) return "los arcos del soportal no dejan 1,9 m libres";
                double[] solid = porch.BehindArcade();
                if (solid.Length < 6 || Polygon.SignedArea(solid) < 1.0) return "el soportal no deja edificio detrás";
                Plantas.Add(porch);
                return "";
            }
            Planta made = new Planta(w[0], w[1], eaves, points, edge, offset);
            if (hollow && (offset - Planta.DoorWidth / 2.0 < 0.0 || offset + Planta.DoorWidth / 2.0 > made.Side(edge)[4])) return "la puerta no cabe en su lado";
            Plantas.Add(made);
            return "";
        }

        /// <summary>Lo que se comprueba antes de crear el mundo: medidas del terreno y todo dentro del mapa.</summary>
        private string ValidateTown()
        {
            bool any = Plantas.Count + Tapias.Count + Muebles.Count + Terreno.Levels.Count + Terreno.Paving.Count > 0;
            if (!any) return "";
            if (Mirror) return "un pueblo con plantas reales no admite 'symmetry'";
            int columns = (int)(Width / World.CellSize), rows = (int)(Height / World.CellSize);
            if (Terreno.Levels.Count > 0)
            {
                if (Mesas.Count > 0) return "el relieve se da con 'cotas' o con 'mesa', no con las dos";
                if (Terreno.Levels.Count != rows + 1) return "hacen falta " + (rows + 1) + " filas de 'cotas' y hay " + Terreno.Levels.Count;
                foreach (int[] row in Terreno.Levels)
                    if (row.Length != columns + 1) return "cada fila de 'cotas' lleva " + (columns + 1) + " valores y una tiene " + row.Length;
            }
            if (Terreno.Paving.Count > 0)
            {
                if (Terreno.Paving.Count != (int)Height) return "hacen falta " + (int)Height + " filas de 'firme' y hay " + Terreno.Paving.Count;
                foreach (int[] row in Terreno.Paving)
                {
                    int total = 0;
                    for (int k = 0; k < row.Length; k += 2) total += row[k];
                    if (total != (int)Width) return "una fila de 'firme' suma " + total + " m y no " + (int)Width;
                }
            }
            foreach (Planta p in Plantas)
                if (p.X0 < 0 || p.Y0 < 0 || p.X1 > Width || p.Y1 > Height) return "hay un edificio fuera del mapa: " + Plain(p.X0) + " " + Plain(p.Y0);
            foreach (Tapia t in Tapias)
                for (int i = 0; i < t.Points.Length; i += 2)
                    if (t.Points[i] < 0 || t.Points[i + 1] < 0 || t.Points[i] > Width || t.Points[i + 1] > Height) return "hay una tapia fuera del mapa";
            foreach (Mueble m in Muebles)
                if (m.X < 0 || m.Y < 0 || m.X > Width || m.Y > Height) return "hay un mueble fuera del mapa";
            return "";
        }

        /// <summary>Toda casa con puerta se alcanza andando desde la base del bando 0. Devuelve las que no.</summary>
        public static List<Planta> Unreachable(World world)
        {
            List<Planta> lost = new List<Planta>();
            Pathfinder finder = new Pathfinder(world);
            int start = world.NearestFree(world.BaseX[0], world.BaseMiddle(0), 1);
            foreach (Planta p in world.Plantas)
            {
                if (!p.Hollow) continue;
                double[] inside = p.AtDoor(1.4);
                int goal = world.StandCell(inside[0], inside[1], 1);
                if (!world.IsFree(goal) || !p.Contains(world.CellX(goal), world.CellY(goal)) || finder.Find(start, goal, 1).Length == 0) lost.Add(p);
            }
            return lost;
        }

        private int SectorIndex(string name)
        {
            int i = 0;
            foreach (Sector s in Sectors)
            {
                if (s.Name.Equals(name)) return i;
                i++;
            }
            return -1;
        }

        /// <summary>Lados mayores que se admiten: el mapa grande de Arén va de Berganuy a la nacional y de Sobrecastell al llano.</summary>
        private const int MaxWidth = 5000, MaxHeight = 2500;

        /// <summary>Metros que se corren hacia el sur y hacia el este las órdenes que siguen a 'desplaza'.</summary>
        private double southward, eastward;

        /// <summary>La misma orden corrida hacia el sur y el este. Null si esa orden no sabe correrse.</summary>
        private static string[] Moved(string[] w, double south, double east)
        {
            int first, step = 0;
            switch (w[0])
            {
                case "cortado": first = 2; step = 2; break;
                case "tapia": case "cerca": case "parcela": first = 3; step = 2; break;
                case "ruina": case "solar": case "pasadizo": first = 4; step = 2; break;
                case "casa": case "soportal": first = 5; step = 2; break;
                case "camino": first = 4; step = 2; break;
                case "explanada": first = 5; step = 2; break;
                case "arbol": case "landmark": first = 2; break;
                case "mueble": case "sector": case "camera": first = 3; break;
                case "zona": case "canon": first = 2; break;
                case "guerra": first = 3; break;
                case "phasespawn": first = 4; break;
                case "base": first = 3; step = 1; break;
                case "arroyo": case "water": case "wall": case "cover": case "dress": case "sandbags": case "dropoff": case "truck": case "vehicle": case "breakable": case "mesa": case "house": return null;
                default: return w;
            }
            string[] moved = (string[])w.Clone();
            for (int i = first; i < w.Length; i += step)
            {
                double y = TextTools.Number(w[i]);
                if (!double.IsNaN(y)) moved[i] = Plain(y + south);
                // La x va justo delante de su y; en 'base', las dos van juntas al principio.
                double x = TextTools.Number(w[i - 1]);
                if (step != 1 && !double.IsNaN(x)) moved[i - 1] = Plain(x + east);
                if (step == 0) break;
            }
            for (int i = 1; w[0] == "base" && i < 3 && i < w.Length; i++)
            {
                double x = TextTools.Number(w[i]);
                if (!double.IsNaN(x)) moved[i] = Plain(x + east);
            }
            return moved;
        }

        private static readonly string[] WarKinds = { "casa", "tocada", "hoyo" };
        /// <summary>Daños de antes de empezar: qué (casa caída, tocada u hoyo), x, y y radio.</summary>
        public readonly List<double[]> War = new List<double[]>();

        private string Apply(string[] w, string line)
        {
            string order = w[0];
            if (order.Equals("desplaza"))
            {
                // Un mapa mayor reutiliza las plantas de otro: lo que sigue se corre al sur, y si se pide al este, esos metros ('desplaza 0' lo deja).
                if (w.Length > 3 || !Numbers(w, 1, w.Length == 3 ? 2 : 1) || At(w, 1) < 0 || At(w, 1) > MaxHeight || w.Length == 3 && (At(w, 2) < 0 || At(w, 2) > MaxWidth))
                    return "se esperaba: desplaza metros_al_sur (0 a " + MaxHeight + ") [metros_al_este (0 a " + MaxWidth + ")]";
                southward = At(w, 1);
                eastward = w.Length == 3 ? At(w, 2) : 0.0;
                return "";
            }
            if (southward > 0.0 || eastward > 0.0)
            {
                w = Moved(w, southward, eastward);
                if (w == null) return "detrás de 'desplaza' no se admite '" + order + "'";
            }
            if (order.Equals("name"))
            {
                Name = line.Substring(4).Trim();
                Config.Name = Name;
                return "";
            }
            if (order.Equals("size"))
            {
                if (!Numbers(w, 1, 2)) return "se esperaba: size ancho alto";
                Width = At(w, 1);
                Height = At(w, 2);
                Base1 = Width - 10.0;
                return Width < 40 || Height < 40 || Width > MaxWidth || Height > MaxHeight ? "el tamaño debe estar entre 40 y " + MaxWidth + " m de ancho y " + MaxHeight + " de alto" : "";
            }
            if (order.Equals("symmetry"))
            {
                Mirror = true;
                return w.Length == 2 && w[1].Equals("180") ? "" : "solo se admite: symmetry 180";
            }
            if (order.Equals("water"))
            {
                if (!Numbers(w, 1, 4) || At(w, 3) <= 0 || At(w, 4) <= 0) return "se esperaba: water x y ancho alto";
                Obstacle river = new Obstacle(At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4), false);
                river.Water = true;
                Pieces.Add(river);
                return "";
            }
            if (order.Equals("solar") || order.Equals("casa") || order.Equals("pasadizo") || order.Equals("soportal")) return ReadPlanta(w);
            if (order.Equals("tapia") || order.Equals("cerca"))
            {
                if (w.Length < 6 || w.Length % 2 != 0 || !Numbers(w, 1, w.Length - 1) || At(w, 1) < 0.3 || At(w, 1) > 6.0) return "se esperaba: " + order + " alto(0,3 a 6) x y x y ...";
                double[] route = Coordinates(w, 2);
                for (int i = 0; i + 3 < route.Length; i += 2)
                    if (Math.Abs(route[i] - route[i + 2]) + Math.Abs(route[i + 1] - route[i + 3]) < 0.05) return "la tapia repite un punto";
                Tapias.Add(new Tapia(At(w, 1), route, order, Tapia.Thickness));
                return "";
            }
            if (order.Equals("ruina"))
            {
                if (w.Length < 7 || w.Length % 2 == 0 || !Numbers(w, 1, w.Length - 1) || At(w, 1) < 0.3 || At(w, 1) > 8.0 || At(w, 2) < 0.3 || At(w, 2) > 3.0) return "se esperaba: ruina alto(0,3 a 8) grosor(0,3 a 3) x y x y ...";
                double[] route = Coordinates(w, 3);
                for (int i = 0; i + 3 < route.Length; i += 2)
                    if (Math.Abs(route[i] - route[i + 2]) + Math.Abs(route[i + 1] - route[i + 3]) < 0.05) return "la ruina repite un punto";
                Tapias.Add(new Tapia(At(w, 1), route, "ruina", At(w, 2)));
                return "";
            }
            if (order.Equals("cortado"))
            {
                if (w.Length < 5 || w.Length % 2 == 0 || !Numbers(w, 1, w.Length - 1)) return "se esperaba: cortado x y x y ...";
                double[] route = Coordinates(w, 1);
                for (int i = 0; i + 3 < route.Length; i += 2)
                    if (Math.Abs(route[i] - route[i + 2]) + Math.Abs(route[i + 1] - route[i + 3]) < 0.05) return "el cortado repite un punto";
                Tapias.Add(new Tapia(0.0, route, "cortado", 1.2));
                return "";
            }
            if (order.Equals("parcela"))
            {
                if (w.Length != 10 || !Numbers(w, 2, 8) || Array.IndexOf(Mueble.Crops, w[1]) < 0) return "se esperaba: parcela " + string.Join("|", Mueble.Crops) + " y cuatro esquinas x y";
                double[] corners = Coordinates(w, 2);
                if (!Mueble.Convex(corners)) return "la parcela debe ser convexa y seguir el sentido de las agujas del reloj";
                Mueble field = new Mueble(w[1], corners);
                if (field.Width > 120 || field.Depth > 120) return "parcela demasiado grande";
                Muebles.Add(field);
                return "";
            }
            if (order.Equals("mueble"))
            {
                if (w.Length != 7 || !Numbers(w, 2, 5) || Array.IndexOf(Mueble.Kinds, w[1]) < 0) return "se esperaba: mueble " + string.Join("|", Mueble.Kinds) + " x y ancho fondo giro";
                double most = Array.IndexOf(Mueble.Crops, w[1]) >= 0 ? 90 : w[1].Equals("pista") ? 45 : w[1].Equals("piscina") ? 26 : w[1].Equals("fuente_vieja") ? 12 : w[1].Equals("marquesina") ? 24 : w[1].Equals("hangar") ? 16 : w[1].Equals("avion") ? 12 : 8;
                if (At(w, 4) < 0.2 || At(w, 5) < 0.2 || At(w, 4) > most || At(w, 5) > most) return "medidas de mueble imposibles";
                Muebles.Add(new Mueble(w[1], At(w, 2), At(w, 3), At(w, 4), At(w, 5), At(w, 6)));
                return "";
            }
            if (order.Equals("camino")) return ReadCamino(w);
            if (order.Equals("explanada")) return ReadExplanada(w);
            if (order.Equals("arroyo"))
            {
                // Agua somera que se vadea: se dibuja, no estorba el paso. La que no se cruza es 'water'.
                if (w.Length < 15 || (w.Length - 1) % ArroyoCampos != 0 || !Numbers(w, 1, w.Length - 1)) return "se esperaba: arroyo y, por punto, x y semiancho cota(0, pegada al suelo) x_del_eje y_del_eje semicauce";
                double[] bed = new double[w.Length - 1];
                for (int i = 0; i < bed.Length; i++) bed[i] = At(w, i + 1);
                Arroyos.Add(bed);
                return "";
            }
            if (order.Equals("arbol"))
            {
                if (!Numbers(w, 1, 3) || At(w, 3) < 0.3 || At(w, 3) > 12) return "se esperaba: arbol x y radio_de_copa";
                Trees.Add(new[] { At(w, 1), At(w, 2), At(w, 3) });
                return "";
            }
            // Variante de época de un mapa con su firme de hoy: el asfalto se lee como camino de tierra.
            if (order.Equals("sinasfalto") && w.Length == 1) { noAsphalt = true; return ""; }
            if (order.Equals("rejilla") && w.Length == 2 && w[1] == "fina") { Tight = true; return ""; }
            if (order.Equals("clase"))
            {
                if (w.Length != 2 || Array.IndexOf(Purposes, w[1]) < 0) return "clase: " + string.Join(", ", Purposes);
                Purpose = w[1];
                return "";
            }
            if (order.Equals("cotas") || order.Equals("firme"))
            {
                if (w.Length < 2 || !Numbers(w, 1, w.Length - 1)) return "se esperaba: " + order + " seguido de números enteros";
                int[] row = new int[w.Length - 1];
                for (int i = 0; i < row.Length; i++)
                {
                    row[i] = (int)Math.Round(At(w, i + 1));
                    if (row[i] < 0 || row[i] > 9000) return "valor fuera de 0 a 9000 en " + order;
                }
                if (order.Equals("firme") && row.Length % 2 != 0) return "se esperaba: firme largo clase largo clase ...";
                for (int i = 1; noAsphalt && order.Equals("firme") && i < row.Length; i += 2) if (row[i] == 3) row[i] = 2;
                (order.Equals("cotas") ? Terreno.Levels : Terreno.Paving).Add(row);
                return "";
            }
            if (order.Equals("mesa"))
            {
                if (!Numbers(w, 1, 5)) return "se esperaba: mesa x y radio_llano radio_base altura";
                if (At(w, 3) < 0 || At(w, 4) <= At(w, 3) || At(w, 4) > 400 || At(w, 5) <= 0 || At(w, 5) > 40)
                    return "meseta imposible: radio llano menor que el de la base (hasta 400 m) y altura de 0 a 40 m";
                Mesas.Add(new Mesa(At(w, 1), At(w, 2), At(w, 3), At(w, 4), At(w, 5)));
                return "";
            }
            if (order.Equals("dress"))
            {
                if (w.Length < 6 || w.Length > 7 || double.IsNaN(At(w, 2)) || double.IsNaN(At(w, 3)) || double.IsNaN(At(w, 4)) || double.IsNaN(At(w, 5)))
                    return "se esperaba: dress tipo x y ancho alto [giro]";
                if (Array.IndexOf(GroundDress, w[1]) < 0 && Array.IndexOf(SolidDress, w[1]) < 0) return "ropaje desconocido: " + w[1];
                if (At(w, 4) <= 0 || At(w, 5) <= 0) return "el ropaje necesita ancho y alto";
                double turn = w.Length == 7 ? At(w, 6) : 0.0;
                if (double.IsNaN(turn)) return "giro no numérico";
                Dresses.Add(new Dressing(w[1], At(w, 2), At(w, 3), At(w, 2) + At(w, 4), At(w, 3) + At(w, 5), turn));
                return "";
            }
            if (order.Equals("street"))
            {
                bool valid = w.Length == 7 || (w.Length == 8 && (w[7] == "threshold" || w[7] == "interior"));
                for (int i = 1; valid && i <= 5; i++) valid = !double.IsNaN(At(w, i));
                if (!valid || At(w, 5) <= 0.0 || (w[6] != "road" && w[6] != "path" && w[6] != "plaza"))
                    return "se esperaba: street ax ay bx by ancho road|path|plaza [threshold|interior]";
                if (Math.Abs(At(w, 1) - At(w, 3)) + Math.Abs(At(w, 2) - At(w, 4)) < 0.01) return "una calle no puede tener longitud cero";
                if (w.Length == 8 && w[6] != "path") return "un umbral o recorrido interior siempre es peatonal";
                if (At(w, 5) > 12.0) return "una calle no puede superar 12 m de ancho";
                if (At(w, 1) < -40 || At(w, 3) < -40 || At(w, 2) < -40 || At(w, 4) < -40 || At(w, 1) > Width + 40 || At(w, 3) > Width + 40 || At(w, 2) > Height + 40 || At(w, 4) > Height + 40)
                    return "una calle se sale del escenario";
                Streets.Add(new StreetSegment(At(w, 1), At(w, 2), At(w, 3), At(w, 4), At(w, 5), w[6]) { Area = w.Length == 8 ? w[7] : "exterior" });
                return "";
            }
            if (order.Equals("map"))
            {
                MapName = line.Substring(3).Trim();
                return MapName.Equals("") ? "se esperaba: map nombre" : "";
            }
            if (order.Equals("about"))
            {
                string text = line.Substring(5).Trim();
                About = About.Equals("") ? text : About + " " + text;
                return "";
            }
            if (order.Equals("feature"))
            {
                if (Features.Count >= 10) return "como mucho 10 rasgos";
                Features.Add(line.Substring(7).Trim());
                return "";
            }
            if (order.Equals("edificio") || order.Equals("decorado"))
            {
                // 'decorado': mismo modelo de la galería pero sin cuerpo en el núcleo (empedrados, acequias, puentes,
                // arbolado): se dibuja y se puede pisar o atravesar.
                // Edificio de la galería (Resources/Galeria/Edificios/<clave>): el núcleo lo trata como un muro alto
                // macizo sobre su huella; la vista pone encima el modelo de Blender, girado 0, 90, 180 o 270 grados.
                // 'hueco' al final: se entra; las paredes del modelo vienen aparte como 'pared', y lo que hay bajo
                // techo, como 'techo'. Detrás de 'hueco' pueden ir las cotas de los pisos altos.
                bool hollow = order.Equals("edificio") && w.Length >= 8 && w[7].Equals("hueco");
                double[] floors = new double[hollow ? w.Length - 8 : 0];
                for (int i = 0; i < floors.Length; i++)
                {
                    floors[i] = At(w, 8 + i);
                    if (!(floors[i] > (i == 0 ? 0.0 : floors[i - 1]) && floors[i] < 60.0)) return "las cotas de los pisos van en metros, de abajo arriba";
                }
                if (hollow) Array.Resize(ref w, 7);
                if (w.Length < 6 || w.Length > 7 || !Numbers(w, 2, 5) || At(w, 4) <= 0 || At(w, 5) <= 0)
                    return "se esperaba: " + order + " clave x y ancho fondo [giro] [hueco]";
                double giro = w.Length >= 7 ? At(w, 6) : 0.0;
                if (double.IsNaN(giro) || Math.Abs(giro % 90.0) > 1e-6) return "el giro de un " + order + " va de 90 en 90 grados";
                double x0 = At(w, 2), y0 = At(w, 3), x1 = x0 + At(w, 4), y1 = y0 + At(w, 5);
                if (order.Equals("edificio") && !hollow) Pieces.Add(new Obstacle(x0, y0, x1, y1, true));
                Dresses.Add(new Dressing(order + ":" + w[1], x0, y0, x1, y1, giro) { Hollow = hollow, Floors = floors });
                return "";
            }
            if (order.Equals("techo"))
            {
                if (!Numbers(w, 1, 4) || At(w, 3) <= 0 || At(w, 4) <= 0) return "se esperaba: techo x y ancho alto";
                Techos.Add(new[] { At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4) });
                return "";
            }
            if (order.Equals("pared") || order.Equals("pared_baja"))
            {
                // Paredes reales de un edificio hueco (sacadas de su modelo): colisión y vista, sin dibujo propio.
                if (!Numbers(w, 1, 4) || At(w, 3) <= 0 || At(w, 4) <= 0) return "se esperaba: " + order + " x y ancho alto";
                Pieces.Add(new Obstacle(At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4), order.Equals("pared")) { Unseen = true });
                return "";
            }
            if (order.Equals("wall") || order.Equals("cover"))
            {
                if (!Numbers(w, 1, 4) || At(w, 3) <= 0 || At(w, 4) <= 0) return "se esperaba: " + order + " x y ancho alto";
                Pieces.Add(new Obstacle(At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4), order.Equals("wall")));
                return "";
            }
            if (order.Equals("sector"))
            {
                if (!Numbers(w, 2, 3)) return "se esperaba: sector nombre x y radio";
                if (SectorIndex(w[1]) >= 0) return "sector repetido: " + w[1];
                Sectors.Add(new Sector(w[1], At(w, 2), At(w, 3), At(w, 4)));
                return "";
            }
            if (order.Equals("base"))
            {
                int numbers = w.Length == 7 ? 6 : w.Length == 5 ? 4 : 2;
                if (!Numbers(w, 1, numbers)) return "se esperaba: base x_bando_0 x_bando_1 [y_desde y_hasta [y_desde_1 y_hasta_1]]";
                Base0 = At(w, 1);
                Base1 = At(w, 2);
                if (numbers == 2) return "";
                BaseTop = At(w, 3);
                BaseBottom = At(w, 4);
                if (BaseTop < 0 || BaseBottom > Height || BaseBottom - BaseTop < 20) return "la franja de despliegue debe caber en el mapa y medir al menos 20 m";
                if (numbers == 4) return "";
                RivalTop = At(w, 5);
                RivalBottom = At(w, 6);
                if (RivalTop < 0 || RivalBottom > Height || RivalBottom - RivalTop < 20) return "la franja de despliegue debe caber en el mapa y medir al menos 20 m";
                return "";
            }
            if (order.Equals("side"))
            {
                if (w.Length < 3 || (!w[1].Equals("0") && !w[1].Equals("1"))) return "se esperaba: side 0|1 nombre";
                Config.SideNames[w[1].Equals("0") ? 0 : 1] = Spaced(w, 2);
                return "";
            }
            if (order.Equals("squadsize"))
            {
                if (!Numbers(w, 1, 1) || At(w, 1) < 4 || At(w, 1) > 8 || At(w, 1) % 1 != 0)
                    return "se esperaba: squadsize 4 a 8";
                Config.SquadSize = (int)At(w, 1);
                return "";
            }
            if (order.Equals("squad") || order.Equals("squadvariant"))
            {
                int[] kinds = new int[w.Length - 1];
                for (int i = 1; i < w.Length; i++)
                {
                    kinds[i - 1] = Kind(w[i]);
                    if (kinds[i - 1] < 0) return "clase desconocida: " + w[i];
                }
                if (kinds.Length == 0) return "se esperaba: squad clase...";
                if (order.Equals("squad")) Config.SquadKinds = kinds;
                else Config.SquadVariants.Add(kinds);
                return "";
            }
            if (order.Equals("weapon")) return ReadWeapon(w);
            if (order.Equals("firemode")) return ReadFireMode(w);
            if (order.Equals("relevos") && w.Length == 1) { Config.ForwardSpawn = true; return ""; }
            if (order.Equals("v2") && w.Length == 1) { Config.Modern = true; return ""; }
            if (order.Equals("guerra"))
            {
                int what = w.Length < 4 ? -1 : Array.IndexOf(WarKinds, w[1]);
                if (what < 0 || !Numbers(w, 2, what == 2 ? 3 : 2) || w.Length != (what == 2 ? 5 : 4)) return "se esperaba: guerra casa|tocada x y, o guerra hoyo x y radio";
                double wide = what == 2 ? At(w, 4) : 0.0;
                if (what == 2 && (wide < 0.5 || wide > 5.5)) return "un hoyo mide entre 0,5 y 5,5 m de radio";
                War.Add(new[] { what, At(w, 2), At(w, 3), wide });
                return "";
            }
            if (order.Equals("clima"))
            {
                int climate = w.Length == 2 ? Array.IndexOf(Weather.Keys, w[1]) : -1;
                if (climate < 0) return "clima: " + string.Join(", ", Weather.Keys);
                Config.Climate = climate;
                return "";
            }
            if (order.Equals("pesadas") && w.Length == 1) { Config.HeavySquad = true; return ""; }
            if (order.Equals("fieldkits") && w.Length == 1) { Config.FieldKits = true; return ""; }
            if (order.Equals("pistols") && w.Length == 1)
            {
                for (int side = 0; side < 2; side++)
                    for (int kind = 0; kind < Arsenal.Classes.Length; kind++)
                        if (kind != Arsenal.Engineer) Config.Arsenal.SetSidearm(side, kind, Weapon.Pistol());
                return "";
            }
            if (order.Equals("sidearm")) return ReadWeapon(w);
            if (order.Equals("handling")) return ReadHandling(w);
            if (order.Equals("house")) return ReadHouse(w);
            if (order.Equals("landmark"))
            {
                if (w.Length < 4 || double.IsNaN(At(w, 1)) || double.IsNaN(At(w, 2)))
                    return "se esperaba: landmark x y nombre";
                Landmarks.Add((At(w, 1), At(w, 2), Spaced(w, 3)));
                return "";
            }
            if (order.Equals("truck"))
            {
                if (!Numbers(w, 1, 4) || (At(w, 4) != 0 && At(w, 4) != 1)) return "se esperaba: truck x y rumbo bando";
                if (Trucks.Count >= MaxTrucks) return "como mucho " + MaxTrucks + " camiones";
                Trucks.Add(new double[] { At(w, 1), At(w, 2), At(w, 3), At(w, 4) });
                return "";
            }
            if (order.Equals("vehicle"))
            {
                int kind = w.Length > 1 ? VehicleModel.Find(w[1]) : -1;
                if (kind < 0 || !Numbers(w, 2, 4) || (At(w, 5) != 0 && At(w, 5) != 1)) return "se esperaba: vehicle camion|coche|moto|bici|tanque|avion|blindado x y rumbo bando";
                if (VehicleModel.Every[kind].Fixed) return "el cañón de posición va con: canon x y rumbo sector";
                if (Fleet.Count >= MaxFleet) return "como mucho " + MaxFleet + " vehículos";
                Fleet.Add(new double[] { At(w, 2), At(w, 3), At(w, 4), At(w, 5), kind });
                return "";
            }
            if (order.Equals("canon"))
            {
                bool light = w.Length == 6 && w[5].Equals("antitanque");
                if (w.Length != 5 && !light || double.IsNaN(At(w, 1)) || double.IsNaN(At(w, 2)) || double.IsNaN(At(w, 3))) return "se esperaba: canon x y rumbo sector [antitanque]";
                if (Guns.Count >= 6) return "como mucho 6 cañones de posición";
                Guns.Add((At(w, 1), At(w, 2), At(w, 3), w[4], light));
                return "";
            }
            if (order.Equals("zona"))
            {
                // Zona de salida: los del otro bando no entran y los de dentro están a salvo.
                if (!Numbers(w, 1, 4) || At(w, 3) < 15 || At(w, 3) > 150 || (At(w, 4) != 0 && At(w, 4) != 1)) return "se esperaba: zona x y radio(15-150) bando";
                if (Zones.Count >= 8) return "como mucho 8 zonas de salida";
                Zones.Add(new double[] { At(w, 1), At(w, 2), At(w, 3), At(w, 4) });
                return "";
            }
            if (order.Equals("dropoff"))
            {
                if (!Numbers(w, 1, 3) || (At(w, 3) != 0 && At(w, 3) != 1)) return "se esperaba: dropoff x y bando";
                if (Dropoffs.Count >= 16) return "como mucho 16 puntos de desembarco";
                Dropoffs.Add(new double[] { At(w, 1), At(w, 2), At(w, 3) });
                return "";
            }
            if (order.Equals("barricade"))
            {
                if (!Numbers(w, 1, 4)) return "se esperaba: barricade x y ancho alto";
                if (At(w, 3) < 0.4 || At(w, 4) < 0.4 || Math.Max(At(w, 3), At(w, 4)) > 12.0) return "una barricada mide entre 0,4 y 12 m";
                if (Barricades.Count >= MaxBarricades) return "como mucho " + MaxBarricades + " barricadas";
                Barricades.Add(new Obstacle(At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4), true));
                return "";
            }
            if (order.Equals("breakable"))
            {
                const string breakUsage = "se esperaba: breakable x y ancho alto wall|fence [intact|damaged|partial|destroyed]";
                if (w.Length < 6 || w.Length > 7 || !Numbers(new[] { w[0], w[1], w[2], w[3], w[4] }, 1, 4) || !(w[5].Equals("wall") || w[5].Equals("fence"))) return breakUsage;
                int state = w.Length == 7 ? Array.IndexOf(StateNames, w[6]) : Breakable.Intact;
                if (state < 0) return breakUsage;
                if (state == Breakable.Partial && w[5].Equals("fence")) return "una valla no se queda medio derruida: damaged o destroyed";
                if (At(w, 3) < 0.2 || At(w, 4) < 0.2 || Math.Max(At(w, 3), At(w, 4)) > 12.0) return "un muro destructible mide entre 0,2 y 12 m";
                if (Breakables.Count >= MaxBreakables) return "como mucho " + MaxBreakables + " muros destructibles";
                Breakables.Add(new Obstacle(At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4), w[5].Equals("wall")));
                BreakableStates.Add(state);
                return "";
            }
            if (order.Equals("sandbags"))
            {
                if (!Numbers(w, 1, 4)) return "se esperaba: sandbags x y ancho alto";
                if (At(w, 3) < 0.4 || At(w, 4) < 0.4 || Math.Max(At(w, 3), At(w, 4)) > 8.0) return "unos sacos miden entre 0,4 y 8 m";
                if (Sandbags.Count >= MaxSandbags) return "como mucho " + MaxSandbags + " anclajes de sacos";
                Sandbags.Add(new Obstacle(At(w, 1), At(w, 2), At(w, 1) + At(w, 3), At(w, 2) + At(w, 4), false));
                return "";
            }
            if (order.Equals("camera"))
            {
                if (!Numbers(w, 2, 5) || !double.IsNaN(TextTools.Number(w[1]))) return "se esperaba: camera nombre x y altura rumbo inclinacion";
                foreach (ScenarioCamera c in Cameras)
                {
                    if (c.Name.Equals(w[1])) return "cámara repetida: " + w[1];
                }
                if (Cameras.Count >= MaxCameras) return "como mucho " + MaxCameras + " cámaras";
                if (At(w, 4) < 0.0 || At(w, 4) > 200.0 || At(w, 6) < -90.0 || At(w, 6) > 90.0) return "altura o inclinación imposibles en la cámara " + w[1];
                Cameras.Add(new ScenarioCamera(w[1], At(w, 2), At(w, 3), At(w, 4), At(w, 5), At(w, 6)));
                return "";
            }
            if (order.Equals("force"))
            {
                if (!Numbers(w, 1, 3) || (At(w, 1) != 0 && At(w, 1) != 1)) return "se esperaba: force bando soldados refuerzos";
                if (At(w, 1) == 0)
                {
                    Config.Size0 = (int)At(w, 2);
                    Config.Reinforcements0 = (int)At(w, 3);
                }
                else
                {
                    Config.Size1 = (int)At(w, 2);
                    Config.Reinforcements1 = (int)At(w, 3);
                }
                return "";
            }
            if (order.Equals("hold"))
            {
                if (!Numbers(w, 1, 1) || At(w, 1) < 0 || At(w, 1) > 300) return "se esperaba: hold segundos (0 a 300)";
                Config.PhaseHoldSeconds = (int)At(w, 1);
                return "";
            }
            if (order.Equals("garrison"))
            {
                if (!Numbers(w, 1, 1) || At(w, 1) < 0 || At(w, 1) > 8) return "se esperaba: garrison escuadras (0 a 8)";
                Config.Garrison = (int)At(w, 1);
                return "";
            }
            if (order.Equals("minutes") || order.Equals("seed"))
            {
                if (!Numbers(w, 1, 1)) return "se esperaba un número";
                if (order.Equals("seed")) Config.Seed = (long)At(w, 1);
                else Config.MaxMinutes = (int)At(w, 1);
                return "";
            }
            if (order.Equals("mode"))
            {
                if (w.Length == 2 && w[1].Equals("conquest"))
                {
                    Config.Offensive = false;
                    Config.Training = false;
                    return "";
                }
                if (w.Length == 2 && w[1].Equals("training"))
                {
                    Config.Offensive = false;
                    Config.Training = true;
                    return "";
                }
                if (w.Length == 4 && w[1].Equals("offensive") && w[2].Equals("attacker") && (w[3].Equals("0") || w[3].Equals("1")))
                {
                    Config.Offensive = true;
                    Config.Attacker = w[3].Equals("0") ? 0 : 1;
                    return "";
                }
                return "se esperaba: mode conquest, mode training o mode offensive attacker 0|1";
            }
            if (order.Equals("phase"))
            {
                // phase x_base_0 x_base_1 sector...
                if (w.Length < 4 || double.IsNaN(At(w, 1)) || double.IsNaN(At(w, 2))) return "se esperaba: phase x_base_0 x_base_1 sector...";
                Phase p = new Phase();
                p.Base0 = At(w, 1);
                p.Base1 = At(w, 2);
                p.Sectors = new int[w.Length - 3];
                for (int i = 3; i < w.Length; i++)
                {
                    int index = SectorIndex(w[i]);
                    if (index < 0) return "la fase usa un sector que no existe: " + w[i];
                    p.Sectors[i - 3] = index;
                }
                Phases.Add(p);
                return "";
            }
            if (order.Equals("phasespawn"))
            {
                // phasespawn fase bando x y: en esa fase (1 = la primera), el bando aparece agrupado en ese punto.
                const string usage = "se esperaba: phasespawn fase bando x y";
                int phase;
                if (w.Length != 5 || !int.TryParse(w[1], out phase) || (!w[2].Equals("0") && !w[2].Equals("1"))) return usage;
                if (double.IsNaN(At(w, 3)) || double.IsNaN(At(w, 4))) return usage;
                if (phase < 1 || phase > Phases.Count) return "phasespawn: no existe la fase " + w[1];
                int side = w[2].Equals("0") ? 0 : 1;
                Phases[phase - 1].SpawnX[side] = At(w, 3);
                Phases[phase - 1].SpawnY[side] = At(w, 4);
                return "";
            }
            return "orden desconocida: " + order;
        }

        /// <summary>house x y ancho alto puerta...; cada puerta es borde@centro, por ejemplo x0@9.</summary>
        private string ReadHouse(string[] w)
        {
            const string usage = "se esperaba: house x y ancho alto borde@centro... (bordes x0, x1, y0, y1)";
            if (w.Length < 5) return usage;
            for (int i = 1; i <= 4; i++)
            {
                if (double.IsNaN(TextTools.Number(w[i]))) return usage;
            }
            double sx = At(w, 3);
            double sy = At(w, 4);
            if (sx < 6.0 || sy < 6.0) return "una casa necesita al menos 6 por 6 m";
            if (Houses.Count >= MaxHouses) return "como mucho " + MaxHouses + " casas";
            Door[] doors = new Door[w.Length - 5];
            if (doors.Length > 4) return "como mucho 4 puertas por casa";
            for (int i = 5; i < w.Length; i++)
            {
                string[] parts = TextTools.Cut(w[i], "@");
                int edge = -1;
                for (int e = 0; e < 4; e++)
                {
                    if (parts.Length == 2 && parts[0].Equals(House.EdgeNames[e])) edge = e;
                }
                double offset = parts.Length == 2 ? TextTools.Number(parts[1]) : double.NaN;
                if (edge < 0 || double.IsNaN(offset)) return usage;
                double length = edge < 2 ? sy : sx;
                double margin = House.DoorWidth / 2.0 + House.WallThickness + 0.5;
                if (offset < margin || offset > length - margin) return "la puerta " + w[i] + " no cabe en su muro";
                foreach (Door d in doors)
                {
                    if (d != null && d.Edge == edge && Math.Abs(d.Offset - offset) < House.DoorWidth + 1.0) return "puertas solapadas en " + w[i];
                }
                doors[i - 5] = new Door(edge, offset);
            }
            Houses.Add(new House(At(w, 1), At(w, 2), At(w, 1) + sx, At(w, 2) + sy, doors));
            return "";
        }

        /// <summary>Todas las casas del mapa, con las reflejadas si hay simetría.</summary>
        public House[] AllHouses()
        {
            House[] all = new House[Houses.Count * (Mirror ? 2 : 1)];
            for (int i = 0; i < Houses.Count; i++)
            {
                all[i] = Houses[i];
                if (Mirror) all[Houses.Count + i] = Houses[i].Mirrored(Width, Height);
            }
            return all;
        }

        private static int Kind(string name)
        {
            for (int i = 0; i < Arsenal.Classes.Length; i++)
            {
                if (Arsenal.Classes[i].Equals(name)) return i;
            }
            return -1;
        }

        private static string Spaced(string[] w, int from)
        {
            string text = w[from];
            for (int i = from + 1; i < w.Length; i++) text = text + " " + w[i];
            return text;
        }

        /// <summary>weapon bando|both clase cartuchos recarga_s intervalo_s dispersión daño_min daño_max alcance nombre...</summary>
        /// <summary>sidearm bando|both clase none, o con los mismos datos que weapon: la pistola de esa clase (F03-032).</summary>
        private string ReadWeapon(string[] w)
        {
            bool sidearm = w[0].Equals("sidearm");
            if (sidearm && w.Length == 4 && w[3].Equals("none"))
            {
                int none = Kind(w[2]);
                if (none < 0) return "clase desconocida: " + w[2];
                if (!w[1].Equals("both") && !w[1].Equals("0") && !w[1].Equals("1")) return "bando desconocido: " + w[1];
                for (int side = 0; side < 2; side++)
                {
                    if (w[1].Equals("both") || w[1].Equals(side == 0 ? "0" : "1")) Config.Arsenal.SetSidearm(side, none, null);
                }
                return "";
            }
            if (w.Length < 11) return "se esperaba: weapon 0|1|both clase cartuchos recarga_s intervalo_s dispersion daño_min daño_max alcance nombre";
            bool both = w[1].Equals("both");
            if (!both && !w[1].Equals("0") && !w[1].Equals("1")) return "bando desconocido: " + w[1];
            int kind = Kind(w[2]);
            if (kind < 0) return "clase desconocida: " + w[2];
            for (int i = 3; i < 10; i++)
            {
                if (!(At(w, i) >= 0.0)) return "se esperaba un número y no: " + w[i];
            }
            int reload = (int)(At(w, 4) * Simulation.TicksPerSecond + 0.5);
            int interval = (int)(At(w, 5) * Simulation.TicksPerSecond + 0.5);
            if (At(w, 3) < 1 || At(w, 3) > 500 || reload < 1 || interval < 1) return "cartuchos, recarga o intervalo imposibles";
            if (At(w, 8) < At(w, 7) || At(w, 8) <= 0 || At(w, 9) < 5) return "daño o alcance imposibles";
            for (int side = 0; side < 2; side++)
            {
                if (!both && !w[1].Equals(side == 0 ? "0" : "1")) continue;
                Weapon made = new Weapon(Spaced(w, 10), (int)At(w, 3), reload, interval, At(w, 6), At(w, 7), At(w, 8), At(w, 9));
                if (sidearm)
                {
                    made.KeepNature(Config.Arsenal.GetSidearm(side, kind));
                    Config.Arsenal.SetSidearm(side, kind, made);
                }
                else
                {
                    // Retocar el arma de la clase, o leer un guardado, no le quita lo que esta orden no dice.
                    made.KeepNature(Config.Arsenal.Get(side, kind));
                    Config.Arsenal.Set(side, kind, made);
                }
            }
            return "";
        }

        /// <summary>
        /// F03-036: handling bando|both clase weapon|sidearm subida lateral vuelta conserva recupera desde hasta queda.
        /// Ajusta el manejo del arma ya declarada; 'inf' en desde/hasta significa sin caída de daño.
        /// </summary>
        private string ReadHandling(string[] w)
        {
            const string usage = "se esperaba: handling 0|1|both clase weapon|sidearm subida lateral vuelta conserva recupera desde hasta queda";
            if (w.Length != 12) return usage;
            bool both = w[1].Equals("both");
            if (!both && !w[1].Equals("0") && !w[1].Equals("1")) return "bando desconocido: " + w[1];
            int kind = Kind(w[2]);
            if (kind < 0) return "clase desconocida: " + w[2];
            bool sidearm = w[3].Equals("sidearm");
            if (!sidearm && !w[3].Equals("weapon")) return usage;
            double[] v = new double[8];
            for (int i = 0; i < 8; i++)
            {
                string text = w[4 + i];
                v[i] = (i == 5 || i == 6) && text.Equals("inf") ? double.MaxValue : At(w, 4 + i);
                if (double.IsNaN(v[i])) return "se esperaba un número y no: " + text;
            }
            if (v[0] < 0 || v[1] < 0 || v[2] < 0 || v[2] > 1 || v[3] > 1 || v[4] <= 0 || v[5] < 0 || v[6] < v[5] || v[7] < 0 || v[7] > 1)
                return "manejo de arma imposible";
            for (int side = 0; side < 2; side++)
            {
                if (!both && !w[1].Equals(side == 0 ? "0" : "1")) continue;
                Weapon g = sidearm ? Config.Arsenal.GetSidearm(side, kind) : Config.Arsenal.Get(side, kind);
                if (g == null) return "no hay arma que ajustar en " + w[2];
                g.Handling(v[0], v[1], v[2], v[3], v[4]).Falloff(v[5], v[6], v[7]);
            }
            return "";
        }

        private static void WriteHandling(System.Text.StringBuilder o, string slot, int side, int kind, Weapon g)
        {
            if (g == null) return;
            o.Append("handling ").Append(side).Append(" ").Append(Arsenal.Classes[kind]).Append(" ").Append(slot);
            o.Append(" ").Append(Plain(g.KickUp)).Append(" ").Append(Plain(g.KickSide)).Append(" ").Append(Plain(g.KickRecover));
            o.Append(" ").Append(Plain(g.SteadyKeep)).Append(" ").Append(Plain(g.SteadyGain));
            o.Append(" ").Append(g.FalloffFrom == double.MaxValue ? "inf" : Plain(g.FalloffFrom));
            o.Append(" ").Append(g.FalloffTo == double.MaxValue ? "inf" : Plain(g.FalloffTo));
            o.Append(" ").Append(Plain(g.FalloffKeep)).Append("\n");
        }

        /// <summary>firemode bando clase weapon|sidearm modo ppm ticks_jugador: solo si el arma no usa la regla antigua.</summary>
        private static void WriteFireMode(System.Text.StringBuilder o, string slot, int side, int kind, Weapon g)
        {
            if (g == null || (g.Mode < 0 && g.Rpm <= 0.0 && g.PlayerIntervalTicks <= 0)) return;
            o.Append("firemode ").Append(side).Append(" ").Append(Arsenal.Classes[kind]).Append(" ").Append(slot);
            o.Append(" ").Append(g.Mode < 0 ? "regla" : g.Mode == 1 ? "auto" : "semi");
            o.Append(" ").Append(Plain(g.Rpm)).Append(" ").Append(g.PlayerIntervalTicks).Append("\n");
        }

        private string ReadFireMode(string[] w)
        {
            const string usage = "se esperaba: firemode 0|1|both clase weapon|sidearm auto|semi|regla ppm ticks_jugador";
            if (w.Length != 7) return usage;
            bool both = w[1].Equals("both");
            if (!both && !w[1].Equals("0") && !w[1].Equals("1")) return "bando desconocido: " + w[1];
            int kind = Kind(w[2]);
            if (kind < 0) return "clase desconocida: " + w[2];
            bool sidearm = w[3].Equals("sidearm");
            if (!sidearm && !w[3].Equals("weapon")) return usage;
            int mode = w[4].Equals("auto") ? 1 : w[4].Equals("semi") ? 0 : w[4].Equals("regla") ? -1 : -2;
            if (mode < -1) return usage;
            double rpm = At(w, 5), ticks = At(w, 6);
            if (!(rpm >= 0.0) || rpm > 2000.0 || !(ticks >= 0.0) || ticks > 200.0) return "cadencia imposible";
            for (int side = 0; side < 2; side++)
            {
                if (!both && !w[1].Equals(side == 0 ? "0" : "1")) continue;
                Weapon g = sidearm ? Config.Arsenal.GetSidearm(side, kind) : Config.Arsenal.Get(side, kind);
                if (g == null) return "firemode sin arma declarada";
                g.Mode = mode;
                g.Rpm = rpm;
                g.PlayerIntervalTicks = (int)ticks;
            }
            return "";
        }

        private static void WriteWeapon(System.Text.StringBuilder o, string order, int side, int kind, Weapon g)
        {
            o.Append(order).Append(" ").Append(side).Append(" ").Append(Arsenal.Classes[kind]).Append(" ");
            if (g == null)
            {
                o.Append("none\n");
                return;
            }
            o.Append(g.Rounds).Append(" ");
            o.Append(Plain((double)g.ReloadTicks / Simulation.TicksPerSecond)).Append(" ").Append(Plain((double)g.IntervalTicks / Simulation.TicksPerSecond));
            o.Append(" ").Append(Plain(g.Spread)).Append(" ").Append(Plain(g.DamageMin)).Append(" ").Append(Plain(g.DamageMax)).Append(" ").Append(Plain(g.Range));
            o.Append(" ").Append(g.Name).Append("\n");
        }

        private string Validate()
        {
            if (Name.Equals("")) return "falta 'name'";
            if (Width <= 0) return "falta 'size'";
            if (Sectors.Count == 0) return "hace falta al menos un sector";
            if (Config.Size0 < 1 || Config.Size1 < 1 || Config.Size0 > 500 || Config.Size1 > 500) return "cada bando necesita entre 1 y 500 soldados";
            if (Config.Reinforcements0 < 0 || Config.Reinforcements1 < 0) return "los refuerzos no pueden ser negativos";
            if (Config.MaxMinutes < 1 || Config.MaxMinutes > 240) return "la duración debe estar entre 1 y 240 minutos";
            if (Config.Offensive && Phases.Count == 0) return "una ofensiva necesita al menos una fase";
            if (!Config.Offensive && Phases.Count > 0) return "las fases solo se usan en modo ofensiva";
            foreach (ScenarioCamera c in Cameras)
            {
                if (c.X < 0 || c.Y < 0 || c.X > Width || c.Y > Height) return "la cámara " + c.Name + " está fuera del mapa";
            }
            foreach (var landmark in Landmarks)
            {
                if (landmark.X < 0 || landmark.Y < 0 || landmark.X > Width || landmark.Y > Height)
                    return "el punto " + landmark.Name + " está fuera del mapa";
            }
            foreach (House h in Houses)
            {
                if (h.X0 < 0 || h.Y0 < 0 || h.X1 > Width || h.Y1 > Height) return "hay una casa fuera del mapa";
            }
            foreach (Obstacle b in Barricades)
            {
                if (b.X0 < 0 || b.Y0 < 0 || b.X1 > Width || b.Y1 > Height) return "hay una barricada fuera del mapa";
            }
            foreach (Obstacle b in Sandbags)
            {
                if (b.X0 < 0 || b.Y0 < 0 || b.X1 > Width || b.Y1 > Height) return "hay unos sacos fuera del mapa";
            }
            foreach (Obstacle b in Breakables)
            {
                if (b.X0 < 0 || b.Y0 < 0 || b.X1 > Width || b.Y1 > Height) return "hay un muro destructible fuera del mapa";
            }
            foreach (Mesa m in Mesas)
            {
                if (m.X < 0 || m.Y < 0 || m.X > Width || m.Y > Height) return "hay una meseta fuera del mapa";
            }
            foreach (Dressing d in Dresses)
            {
                if (d.X0 < -40 || d.Y0 < -40 || d.X1 > Width + 40 || d.Y1 > Height + 40) return "hay un ropaje " + d.Kind + " fuera del mapa";
                if (Array.IndexOf(SolidDress, d.Kind) < 0) continue;
                bool body = false;
                foreach (Obstacle p in Pieces)
                {
                    if (p.Water || p.X0 != d.X0 || p.Y0 != d.Y0 || p.X1 != d.X1 || p.Y1 != d.Y1) continue;
                    // L0-01: la altura dibujada debe ser la del tipo de cuerpo que lee el núcleo.
                    if (Array.IndexOf(FlatRange.LowKinds, d.Kind) >= 0 && p.Tall) return "el ropaje " + d.Kind + " es bajo: va sobre un 'cover', no sobre un 'wall'";
                    if (Array.IndexOf(FlatRange.TallKinds, d.Kind) >= 0 && !p.Tall) return "el ropaje " + d.Kind + " es alto: va sobre un 'wall', no sobre un 'cover'";
                    body = true;
                }
                foreach (House h in Houses) body |= h.X0 == d.X0 && h.Y0 == d.Y0 && h.X1 == d.X1 && h.Y1 == d.Y1;
                if (!body) return "el ropaje " + d.Kind + " en " + Plain(d.X0) + " " + Plain(d.Y0) + " no coincide con ningún muro, cobertura ni casa";
            }
            List<Obstacle> waterways = new List<Obstacle>();
            foreach (Obstacle p in Pieces) if (p.Water) waterways.Add(p);
            foreach (Dressing bridge in Dresses)
            {
                if (!IsBridge(bridge.Kind)) continue;
                int crossed = 0;
                foreach (Obstacle water in waterways)
                {
                    bool northSouth;
                    if (!bridge.Crosses(water, out northSouth)) continue;
                    if (bridge.Turn != 0.0) return "un puente debe ser perpendicular al cauce y no tener giro";
                    crossed++;
                }
                if (crossed == 0) return "el puente " + bridge.Kind + " [" + Plain(bridge.X0) + "," + Plain(bridge.Y0) + " a " + Plain(bridge.X1) + "," + Plain(bridge.Y1) + "] no cubre el cauce de una orilla a la otra (tramos: " + waterways.Count + ")";
            }
            // Un cauce que tuerce son varios rectángulos que se tocan: basta con un puente en el cauce entero.
            List<Obstacle> pending = new List<Obstacle>(waterways);
            while (pending.Count > 0)
            {
                List<Obstacle> course = new List<Obstacle> { pending[0] };
                pending.RemoveAt(0);
                for (int i = 0; i < course.Count; i++)
                    for (int j = pending.Count - 1; j >= 0; j--)
                        if (WaterJoins(course[i], pending[j])) { course.Add(pending[j]); pending.RemoveAt(j); }
                int crossings = 0;
                foreach (Obstacle water in course)
                    foreach (Dressing bridge in Dresses)
                    {
                        bool northSouth;
                        if (IsBridge(bridge.Kind) && bridge.Crosses(water, out northSouth)) crossings++;
                    }
                if (crossings == 0) return "hay un tramo de río sin ningún puente que lo cruce";
            }
            string town = ValidateTown();
            if (!town.Equals("")) return town;
            World world = CreateWorld();
            List<Planta> lost = Unreachable(world);
            if (lost.Count > 0)
            {
                string doors = "";
                foreach (Planta p in lost) doors += (doors.Length > 0 ? "; " : "") + Plain(p.AtDoor(0.0)[0]) + " " + Plain(p.AtDoor(0.0)[1]);
                return "no se llega andando a las casas con puerta en " + doors;
            }
            if (Streets.Count > 0)
            {
                string[] crossings = Geometry.RoadProblems(world, world.Streets);
                if (crossings.Length > 0) return "trazado de calle inválido: " + crossings[0];
                string[] repeated = Geometry.DuplicateRoads(world.Streets);
                if (repeated.Length > 0) return "trazado de calle inválido: " + repeated[0];
            }
            foreach (Obstacle water in world.Obstacles)
            {
                // Los cortados (con contorno propio) no son ríos: no llevan puentes.
                if (!water.Water || water.Points != null) continue;
                if (water.X1 - water.X0 <= 1.3 || water.Y1 - water.Y0 <= 1.3) return "el agua queda con un corte demasiado estrecho: revisa los puentes";
            }
            foreach (var g in Guns)
                if (Array.FindIndex(world.Sectors, q => q.Name == g.Flag) < 0) return "el cañón de posición depende de un sector que no existe: " + g.Flag;
            foreach (Vehicle v in world.Vehicles)
            {
                if (Vehicle.Blocked(world, v.X, v.Y, v.Heading, v.Model)) return v.Model.Name + " en " + Plain(v.X) + " " + Plain(v.Y) + " toca un muro o se sale del mapa";
            }
            for (int a = 0; a < world.Vehicles.Length; a++)
            {
                for (int b = a + 1; b < world.Vehicles.Length; b++)
                {
                    Vehicle va = world.Vehicles[a];
                    Vehicle vb = world.Vehicles[b];
                    if (va.Model == VehicleModel.Truck && vb.Model == VehicleModel.Truck ? va.DistanceTo(vb.X, vb.Y) < Vehicle.Length : Math.Min(va.DistanceTo(vb.X, vb.Y), vb.DistanceTo(va.X, va.Y)) < Math.Min(va.Model.Width, vb.Model.Width) / 2.0 + 0.1) return va.Model != VehicleModel.Truck || vb.Model != VehicleModel.Truck ? "dos vehículos montados uno encima de otro en " + Plain(va.X) + " " + Plain(va.Y) : "dos camiones montados uno encima de otro";
                }
            }
            Pathfinder roads = new Pathfinder(world, true);
            foreach (double[] d in world.Dropoffs)
            {
                if (!world.IsTruckFree(world.CellAt(d[0], d[1]))) return "el desembarco en " + Plain(d[0]) + " " + Plain(d[1]) + " no deja sitio a un camión";
                foreach (Vehicle v in world.Vehicles)
                {
                    if (v.Side != (int)d[2] || v.Model != VehicleModel.Truck) continue;
                    if (roads.Find(world.CellAt(v.X, v.Y), world.CellAt(d[0], d[1]), v.Side == 0 ? 1 : -1).Length == 0) return "el camión en " + Plain(v.X) + " " + Plain(v.Y) + " no llega al desembarco " + Plain(d[0]) + " " + Plain(d[1]);
                }
            }
            Pathfinder finder = new Pathfinder(world);
            foreach (Sector s in world.Sectors)
            {
                if (s.Radius < 4 || s.X - s.Radius < 0 || s.Y - s.Radius < 0 || s.X + s.Radius > Width || s.Y + s.Radius > Height)
                {
                    return "el sector " + s.Name + " se sale del mapa o es demasiado pequeño";
                }
                int goal = world.NearestFree(s.X, s.Y, 1);
                if (!s.Contains(world.CellX(goal), world.CellY(goal))) return "el sector " + s.Name + " está ocupado por obstáculos";
                for (int side = 0; side < 2; side++)
                {
                    int start = world.NearestFree(side == 0 ? Base0 : Base1, world.BaseMiddle(side), 1);
                    if (start != goal && finder.Find(start, goal, 1).Length == 0) return "no hay camino desde la base " + side + " hasta el sector " + s.Name;
                }
            }
            foreach (Phase p in Phases)
            {
                if (p.Base0 < 4 || p.Base1 < 4 || p.Base0 > Width - 4 || p.Base1 > Width - 4) return "una base de fase se sale del mapa";
                for (int side = 0; side < 2; side++)
                {
                    if (double.IsNaN(p.SpawnX[side])) continue;
                    if (p.SpawnX[side] < 4 || p.SpawnY[side] < 4 || p.SpawnX[side] > Width - 4 || p.SpawnY[side] > Height - 4) return "un punto de aparición de fase se sale del mapa";
                    int start = world.NearestFree(p.SpawnX[side], p.SpawnY[side], 1);
                    foreach (int index in p.Sectors)
                    {
                        Sector q = Sectors[index];
                        int goal = world.NearestFree(q.X, q.Y, 1);
                        if (start != goal && finder.Find(start, goal, 1).Length == 0) return "no hay camino desde el punto de aparición del bando " + side + " hasta el sector " + q.Name;
                    }
                }
            }
            return "";
        }

        /// <summary>Cambia los soldados por bando y conserva la proporción de refuerzos.</summary>
        public void Resize(int perSide)
        {
            int size = Math.Max(1, Math.Min(500, perSide));
            Config.Reinforcements0 = Config.Reinforcements0 * size / Config.Size0;
            Config.Reinforcements1 = Config.Reinforcements1 * size / Config.Size1;
            Config.Size0 = size;
            Config.Size1 = size;
        }

        public World CreateWorld()
        {
            House[] houses = AllHouses();
            List<Obstacle> walls = new List<Obstacle>();
            foreach (House h in houses) walls.AddRange(h.Walls());
            int copies = Mirror ? 2 : 1;
            Barricade[] barricades = new Barricade[Barricades.Count * copies];
            for (int b = 0; b < Barricades.Count; b++)
            {
                Obstacle o = Barricades[b];
                barricades[b] = new Barricade(new Obstacle(o.X0, o.Y0, o.X1, o.Y1, true));
                if (Mirror) barricades[Barricades.Count + b] = new Barricade(new Obstacle(Width - o.X1, Height - o.Y1, Width - o.X0, Height - o.Y0, true));
            }
            Sandbags[] sandbags = new Sandbags[Sandbags.Count * copies];
            for (int b = 0; b < Sandbags.Count; b++)
            {
                Obstacle o = Sandbags[b];
                sandbags[b] = new Sandbags(new Obstacle(o.X0, o.Y0, o.X1, o.Y1, false));
                if (Mirror) sandbags[Sandbags.Count + b] = new Sandbags(new Obstacle(Width - o.X1, Height - o.Y1, Width - o.X0, Height - o.Y0, false));
            }
            Breakable[] breakables = new Breakable[Breakables.Count * copies];
            for (int b = 0; b < Breakables.Count; b++)
            {
                Obstacle o = Breakables[b];
                breakables[b] = new Breakable(new Obstacle(o.X0, o.Y0, o.X1, o.Y1, o.Tall), o.Tall, BreakableStates[b]);
                if (Mirror) breakables[Breakables.Count + b] = new Breakable(new Obstacle(Width - o.X1, Height - o.Y1, Width - o.X0, Height - o.Y0, o.Tall), o.Tall, BreakableStates[b]);
            }
            List<Obstacle> geometry = new List<Obstacle>();
            foreach (Obstacle o in Pieces)
            {
                geometry.AddRange(WaterSegments(o, false));
                if (Mirror)
                {
                    Obstacle reflected = new Obstacle(Width - o.X1, Height - o.Y1, Width - o.X0, Height - o.Y0, o.Tall) { Water = o.Water, Unseen = o.Unseen };
                    geometry.AddRange(WaterSegments(reflected, true));
                }
            }
            foreach (Dressing original in Dresses)
            {
                if (!original.Kind.Equals("steps") && (original.Kind.Equals("bridge") || !IsBridge(original.Kind))) continue;
                geometry.Add(new Obstacle(original.X0, original.Y0, original.X1, original.Y1, false) { PedestrianOnly = true });
                if (Mirror) geometry.Add(new Obstacle(Width - original.X1, Height - original.Y1, Width - original.X0, Height - original.Y0, false) { PedestrianOnly = true });
            }
            // Casas y estructuras usan exactamente la misma instancia que el resto de la simulación.
            geometry.AddRange(walls);
            Obstacle[][] bodies = new Obstacle[Plantas.Count][];
            for (int p = 0; p < bodies.Length; p++)
            {
                bodies[p] = Plantas[p].Bodies();
                foreach (Obstacle o in bodies[p]) o.Top = Plantas[p].Eaves;
                geometry.AddRange(bodies[p]);
            }
            Obstacle[][] fences = new Obstacle[Tapias.Count][], things = new Obstacle[Muebles.Count][];
            for (int t = 0; t < fences.Length; t++) geometry.AddRange(fences[t] = Tapias[t].Bodies());
            for (int m = 0; m < things.Length; m++) geometry.AddRange(things[m] = Muebles[m].Solid ? Muebles[m].Bodies() : new Obstacle[0]);
            foreach (Barricade b in barricades) geometry.Add(b.Body);
            foreach (Sandbags b in sandbags) geometry.Add(b.Body);
            foreach (Breakable b in breakables) geometry.Add(b.Body);
            Obstacle[] obstacles = geometry.ToArray();
            int i = 0;
            Sector[] sectors = new Sector[Sectors.Count];
            i = 0;
            foreach (Sector s in Sectors)
            {
                sectors[i] = new Sector(s.Name, s.X, s.Y, s.Radius);
                i++;
            }
            World world = new World(Width, Height, obstacles, sectors, Tight);
            Mesa[] mesas = new Mesa[Mesas.Count * copies];
            for (int m = 0; m < Mesas.Count; m++)
            {
                Mesa a = Mesas[m];
                mesas[m] = a;
                if (Mirror) mesas[Mesas.Count + m] = new Mesa(Width - a.X, Height - a.Y, a.Top, a.Base, a.Height);
            }
            world.SetRelief(mesas);
            if (Terreno.Levels.Count > 0) world.SetLevels(Terreno.Levels);
            if (Terreno.Paving.Count > 0) world.Paving = Terreno.PavingGrid((int)Width, (int)Height);
            world.Plantas = Plantas.ToArray();
            world.SetPlantaBodies(bodies);
            world.Arroyos = Arroyos.ToArray();
            world.Tapias = Tapias.ToArray();
            world.Muebles = Muebles.ToArray();
            world.SetLooseBodies(fences, things);
            world.Streets = Streets.ToArray();
            JoinStreets(world.Streets);
            // Los edificios de la galería asientan en una terraza plana, con 0,3 m de vuelo del modelo sobre la huella.
            List<Obstacle> pads = new List<Obstacle>();
            foreach (Dressing d in Dresses)
                if (d.Kind.StartsWith("edificio:", StringComparison.Ordinal))
                    pads.Add(new Obstacle(d.X0 - 0.3, d.Y0 - 0.3, d.X1 + 0.3, d.Y1 + 0.3, true));
            world.Pads = pads.ToArray();
            world.Galeria = GaleriaBuildings();
            world.Houses = houses;
            world.Barricades = barricades;
            world.Sandbags = sandbags;
            world.Breakables = breakables;
            List<double[]> fleet = new List<double[]>(Trucks);
            fleet.AddRange(Fleet);
            Vehicle[] trucks = new Vehicle[fleet.Count * copies + Guns.Count];
            for (int t = 0; t < fleet.Count; t++)
            {
                double[] k = fleet[t];
                VehicleModel model = VehicleModel.Every[k.Length > 4 ? (int)k[4] : 0];
                trucks[t] = new Vehicle(t, (int)k[3], k[0], k[1], TruckHeading(k[2]), model);
                if (Mirror) trucks[fleet.Count + t] = new Vehicle(fleet.Count + t, 1 - (int)k[3], Width - k[0], Height - k[1], TruckHeading(k[2] + 180.0), model);
            }
            for (int g = 0; g < Guns.Count; g++)
            {
                // Nace sin dueño: lo recibe quien tenga su bandera en el primer paso.
                int id = fleet.Count * copies + g;
                trucks[id] = new Vehicle(id, -1, Guns[g].X, Guns[g].Y, TruckHeading(Guns[g].Heading), Guns[g].Light ? VehicleModel.AntiTank : VehicleModel.Cannon, Array.FindIndex(world.Sectors, q => q.Name == Guns[g].Flag));
            }
            world.Vehicles = trucks;
            double[][] drops = new double[Dropoffs.Count * copies][];
            for (int d = 0; d < Dropoffs.Count; d++)
            {
                double[] k = Dropoffs[d];
                drops[d] = new double[] { k[0], k[1], k[2] };
                if (Mirror) drops[Dropoffs.Count + d] = new double[] { Width - k[0], Height - k[1], 1 - k[2] };
            }
            world.Dropoffs = drops;
            List<double[]> safe = new List<double[]>(Zones);
            if (Mirror) foreach (double[] z in Zones) safe.Add(new double[] { Width - z[0], Height - z[1], z[2], 1 - z[3] });
            world.SafeZones = safe.ToArray();
            world.SetTrees(Trees);
            world.BaseX[0] = Base0;
            world.BaseX[1] = Base1;
            world.BaseTop = BaseTop;
            world.BaseBottom = BaseBottom > 0 ? BaseBottom : Height;
            world.RivalTop = RivalTop;
            world.RivalBottom = RivalBottom;
            world.AlignDoors();
            Punish(world);
            return world;
        }

        /// <summary>El pueblo ya castigado al empezar: casas caídas o tocadas y hoyos (orden 'guerra').</summary>
        private void Punish(World world)
        {
            foreach (double[] k in War)
            {
                if (k[0] == 2.0)
                {
                    if (world.Craters.Count < Crater.Most) world.Craters.Add(new Crater { X = k[1], Y = k[2], Radius = k[3] });
                    continue;
                }
                for (int i = 0; i < world.Plantas.Length; i++)
                {
                    if (!world.Plantas[i].Contains(k[1], k[2]) || i >= world.PlantaDamage.Length) continue;
                    world.PlantaDamage[i] = world.PlantaHealth(i) * (k[0] == 0.0 ? 1.0 : 0.45);
                    world.PlantaHurt[i] = true;
                    if (k[0] == 0.0) world.RuinPlanta(i);
                    break;
                }
            }
            if (War.Count > 0) world.SinkCraters();
            // Donde cayó una bomba no queda un árbol en pie.
            List<int> hit = new List<int>();
            foreach (Crater k in world.Craters)
            {
                world.TreesNear(k.X, k.Y, k.Radius * 1.3, hit);
                foreach (int i in hit) world.Fallen[i] = Math.Atan2(world.Trees[i][1] - k.Y, world.Trees[i][0] - k.X);
            }
        }

        /// <summary>Edificios de la galería con los techos que caen en su huella, reflejados incluidos.</summary>
        private Edificio[] GaleriaBuildings()
        {
            List<Edificio> all = new List<Edificio>();
            foreach (Dressing d in Dresses)
            {
                if (!d.Kind.StartsWith("edificio:", StringComparison.Ordinal)) continue;
                List<double[]> roofs = new List<double[]>();
                foreach (double[] t in Techos)
                {
                    double x = (t[0] + t[2]) / 2.0, y = (t[1] + t[3]) / 2.0;
                    if (d.Hollow && x > d.X0 && x < d.X1 && y > d.Y0 && y < d.Y1) roofs.Add(t);
                }
                all.Add(Edificio.Of(d, roofs.ToArray()));
                if (!Mirror) continue;
                double[][] turned = roofs.ConvertAll(t => new[] { Width - t[2], Height - t[3], Width - t[0], Height - t[1] }).ToArray();
                all.Add(Edificio.Of(new Dressing(d.Kind, Width - d.X1, Height - d.Y1, Width - d.X0, Height - d.Y0, d.Turn + 180.0) { Hollow = d.Hollow, Floors = d.Floors }, turned));
            }
            return all.ToArray();
        }

        private static bool SamePoint(double ax, double ay, double bx, double by)
        {
            return Math.Abs(ax - bx) < 1e-6 && Math.Abs(ay - by) < 1e-6;
        }

        /// <summary>Las polilíneas se forman por extremos, aunque el autor escriba un tramo al revés.</summary>
        public static void JoinStreets(StreetSegment[] streets)
        {
            bool[] used = new bool[streets.Length];
            for (int first = 0; first < streets.Length; first++)
            {
                if (used[first]) continue;
                List<StreetSegment> chain = new List<StreetSegment> { streets[first] };
                used[first] = true;
                for (int pass = 0; pass < streets.Length; pass++)
                {
                    bool changed = false;
                    for (int i = 0; i < streets.Length; i++)
                    {
                        if (used[i]) continue;
                        StreetSegment a = chain[0], b = chain[chain.Count - 1];
                        if (SamePoint(a.Ax, a.Ay, streets[i].Bx, streets[i].By))
                        {
                            chain.Insert(0, streets[i]);
                            used[i] = true;
                            changed = true;
                        }
                        else if (SamePoint(a.Ax, a.Ay, streets[i].Ax, streets[i].Ay))
                        {
                            chain.Insert(0, new StreetSegment(streets[i].Bx, streets[i].By, streets[i].Ax, streets[i].Ay, streets[i].Width, streets[i].Kind) { Area = streets[i].Area });
                            used[i] = true;
                            changed = true;
                        }
                        else if (SamePoint(b.Bx, b.By, streets[i].Ax, streets[i].Ay))
                        {
                            chain.Add(streets[i]);
                            used[i] = true;
                            changed = true;
                        }
                        else if (SamePoint(b.Bx, b.By, streets[i].Bx, streets[i].By))
                        {
                            chain.Add(new StreetSegment(streets[i].Bx, streets[i].By, streets[i].Ax, streets[i].Ay, streets[i].Width, streets[i].Kind) { Area = streets[i].Area });
                            used[i] = true;
                            changed = true;
                        }
                    }
                    if (!changed) break;
                }
                for (int i = 0; i < chain.Count; i++)
                {
                    chain[i].JoinStart = i > 0;
                    chain[i].JoinEnd = i + 1 < chain.Count;
                }
            }
        }

        /// <summary>
        /// Recorta un cauce bajo los puentes. La franja libre deja margen para el cuerpo, pero no cambia los
        /// datos del archivo: volver a leer o escribir el escenario produce exactamente el mismo mundo.
        /// </summary>
        private IEnumerable<Obstacle> WaterSegments(Obstacle water, bool mirror)
        {
            if (!water.Water)
            {
                yield return new Obstacle(water.X0, water.Y0, water.X1, water.Y1, water.Tall) { Unseen = water.Unseen };
                yield break;
            }
            double width = Width;
            double height = Height;
            List<Dressing> bridges = new List<Dressing>();
            foreach (Dressing original in Dresses)
            {
                if (!IsBridge(original.Kind)) continue;
                Dressing b = mirror
                    ? new Dressing(original.Kind, width - original.X1, height - original.Y1, width - original.X0, height - original.Y0, original.Turn)
                    : original;
                // Margen de 0,6 m: el radio del soldado nunca le permite entrar en el cauce.
                bool northSouth;
                if (b.Crosses(water, out northSouth)) bridges.Add(b);
            }
            List<Obstacle> spans = new List<Obstacle> { water };
            foreach (Dressing bridge in bridges)
            {
                bool northSouth;
                bridge.Crosses(water, out northSouth);
                double a0 = northSouth ? bridge.X0 : bridge.Y0;
                double a1 = northSouth ? bridge.X1 : bridge.Y1;
                double p0 = northSouth ? water.X0 : water.Y0;
                double p1 = northSouth ? water.X1 : water.Y1;
                double lo = System.Math.Min(p1, System.Math.Max(p0, a0 - 0.6));
                double hi = System.Math.Min(p1, System.Math.Max(p0, a1 + 0.6));
                List<Obstacle> next = new List<Obstacle>();
                foreach (Obstacle span in spans)
                {
                    double from = northSouth ? span.X0 : span.Y0;
                    double to = northSouth ? span.X1 : span.Y1;
                    if (lo <= from && hi >= to) continue;
                    if (lo > from && lo < to) next.Add(northSouth
                        ? new Obstacle(span.X0, span.Y0, lo, span.Y1, false) { Water = true }
                        : new Obstacle(span.X0, span.Y0, span.X1, lo, false) { Water = true });
                    if (hi > from && hi < to) next.Add(northSouth
                        ? new Obstacle(hi, span.Y0, span.X1, span.Y1, false) { Water = true }
                        : new Obstacle(span.X0, hi, span.X1, span.Y1, false) { Water = true });
                }
                spans = next;
            }
            foreach (Obstacle span in spans)
            {
                if (span.X1 - span.X0 > 0.05 && span.Y1 - span.Y0 > 0.05) yield return span;
            }
        }

        /// <summary>Rumbo en grados del escenario (0 hacia +y, 90 hacia +x) a radianes del núcleo (0 hacia +x).</summary>
        public static double TruckHeading(double degrees)
        {
            double a = Math.PI / 2.0 - degrees * Math.PI / 180.0;
            while (a <= -Math.PI) a += 2.0 * Math.PI;
            while (a > Math.PI) a -= 2.0 * Math.PI;
            return a;
        }

        public Rule[] CreateRules()
        {
            if (Config.Training) return Config.Drill();
            if (!Config.Offensive) return Config.Conquest();
            Phase[] phases = new Phase[Phases.Count];
            int i = 0;
            foreach (Phase p in Phases)
            {
                phases[i] = p;
                i++;
            }
            return new Rule[] { new SectorControlRule(), new ReinforcementRule(), new OffensiveRule(Config.Attacker, phases, Config.MaxMinutes * 60 * Simulation.TicksPerSecond, Config.PhaseHoldSeconds * Simulation.TicksPerSecond) };
        }

        public Simulation Start()
        {
            return new Simulation(CreateWorld(), Config, CreateRules());
        }

        /// <summary>Vuelve a escribir el escenario. Se usa para incluirlo en las batallas guardadas.</summary>
        public static string Write(Scenario s)
        {
            StringBuilder o = new StringBuilder();
            o.Append("version ").Append(Version).Append("\nname ").Append(s.Name);
            o.Append("\nsize ").Append(Plain(s.Width)).Append(" ").Append(Plain(s.Height)).Append("\n");
            if (s.Mirror) o.Append("symmetry 180\n");
            if (s.Tight) o.Append("rejilla fina\n");
            if (s.Purpose.Length > 0) o.Append("clase ").Append(s.Purpose).Append("\n");
            if (!s.MapName.Equals("")) o.Append("map ").Append(s.MapName).Append("\n");
            if (!s.About.Equals("")) o.Append("about ").Append(s.About).Append("\n");
            foreach (string f in s.Features) o.Append("feature ").Append(f).Append("\n");
            foreach (Mesa m in s.Mesas)
                o.Append("mesa ").Append(Plain(m.X)).Append(" ").Append(Plain(m.Y)).Append(" ").Append(Plain(m.Top)).Append(" ").Append(Plain(m.Base)).Append(" ").Append(Plain(m.Height)).Append("\n");
            WriteTown(o, s);
            foreach (Dressing d in s.Dresses)
            {
                if (d.Kind.StartsWith("edificio:") || d.Kind.StartsWith("decorado:"))
                {
                    // El edificio lleva consigo su muro: se escribe como tal y el muro se omite más abajo.
                    o.Append(d.Kind.Substring(0, 8)).Append(" ").Append(d.Kind.Substring(9)).Append(" ").Append(Plain(d.X0)).Append(" ").Append(Plain(d.Y0)).Append(" ");
                    o.Append(Plain(d.X1 - d.X0)).Append(" ").Append(Plain(d.Y1 - d.Y0)).Append(" ").Append(Plain(d.Turn));
                    if (d.Hollow) o.Append(" hueco");
                    foreach (double floor in d.Floors) o.Append(" ").Append(Plain(floor));
                    o.Append("\n");
                    continue;
                }
                o.Append("dress ").Append(d.Kind).Append(" ").Append(Plain(d.X0)).Append(" ").Append(Plain(d.Y0)).Append(" ").Append(Plain(d.X1 - d.X0)).Append(" ").Append(Plain(d.Y1 - d.Y0));
                if (d.Turn != 0.0) o.Append(" ").Append(Plain(d.Turn));
                o.Append("\n");
            }
            foreach (double[] t in s.Techos)
                o.Append("techo ").Append(Plain(t[0])).Append(" ").Append(Plain(t[1])).Append(" ").Append(Plain(t[2] - t[0])).Append(" ").Append(Plain(t[3] - t[1])).Append("\n");
            foreach (StreetSegment street in s.Streets)
            {
                o.Append("street ").Append(Plain(street.Ax)).Append(" ").Append(Plain(street.Ay)).Append(" ");
                o.Append(Plain(street.Bx)).Append(" ").Append(Plain(street.By)).Append(" ").Append(Plain(street.Width)).Append(" ").Append(street.Kind);
                if (street.Area != "exterior") o.Append(" ").Append(street.Area);
                o.Append("\n");
            }
            o.Append("base ").Append(Plain(s.Base0)).Append(" ").Append(Plain(s.Base1));
            if (s.BaseBottom > 0) o.Append(" ").Append(Plain(s.BaseTop)).Append(" ").Append(Plain(s.BaseBottom));
            if (s.RivalBottom > 0) o.Append(" ").Append(Plain(s.RivalTop)).Append(" ").Append(Plain(s.RivalBottom));
            o.Append("\n");
            HashSet<(double, double, double, double)> solid = new HashSet<(double, double, double, double)>();
            foreach (Dressing d in s.Dresses)
                if (d.Kind.StartsWith("edificio:", StringComparison.Ordinal)) solid.Add((d.X0, d.Y0, d.X1, d.Y1));
            foreach (Obstacle p in s.Pieces)
            {
                if (p.Tall && solid.Contains((p.X0, p.Y0, p.X1, p.Y1))) continue;
                o.Append(p.Unseen ? (p.Tall ? "pared " : "pared_baja ") : p.Water ? "water " : p.Tall ? "wall " : "cover ").Append(Plain(p.X0)).Append(" ").Append(Plain(p.Y0)).Append(" ");
                o.Append(Plain(p.X1 - p.X0)).Append(" ").Append(Plain(p.Y1 - p.Y0)).Append("\n");
            }
            foreach (Sector q in s.Sectors)
            {
                o.Append("sector ").Append(q.Name).Append(" ").Append(Plain(q.X)).Append(" ").Append(Plain(q.Y)).Append(" ").Append(Plain(q.Radius)).Append("\n");
            }
            MatchConfig c = s.Config;
            o.Append("force 0 ").Append(c.Size0).Append(" ").Append(c.Reinforcements0).Append("\nforce 1 ").Append(c.Size1).Append(" ").Append(c.Reinforcements1);
            o.Append("\nminutes ").Append(c.MaxMinutes).Append("\nseed ").Append(c.Seed).Append("\n");
            if (c.PhaseHoldSeconds > 0) o.Append("hold ").Append(c.PhaseHoldSeconds).Append("\n");
            if (c.Garrison > 0) o.Append("garrison ").Append(c.Garrison).Append("\n");
            o.Append("squad");
            foreach (int kind in c.SquadKinds) o.Append(" ").Append(Arsenal.Classes[kind]);
            o.Append("\n");
            if (c.SquadSize != 6) o.Append("squadsize ").Append(c.SquadSize).Append("\n");
            if (c.FieldKits) o.Append("fieldkits\n");
            if (c.ForwardSpawn) o.Append("relevos\n");
            if (c.HeavySquad) o.Append("pesadas\n");
            if (c.Modern) o.Append("v2\nclima ").Append(Weather.Keys[c.Climate]).Append("\n");
            foreach (int[] variant in c.SquadVariants)
            {
                o.Append("squadvariant");
                foreach (int kind in variant) o.Append(" ").Append(Arsenal.Classes[kind]);
                o.Append("\n");
            }
            for (int side = 0; side < 2; side++)
            {
                o.Append("side ").Append(side).Append(" ").Append(c.SideNames[side]).Append("\n");
                for (int kind = 0; kind < Arsenal.Classes.Length; kind++)
                {
                    WriteWeapon(o, "weapon", side, kind, c.Arsenal.Get(side, kind));
                    WriteWeapon(o, "sidearm", side, kind, c.Arsenal.GetSidearm(side, kind));
                    WriteHandling(o, "weapon", side, kind, c.Arsenal.Get(side, kind));
                    WriteHandling(o, "sidearm", side, kind, c.Arsenal.GetSidearm(side, kind));
                    WriteFireMode(o, "weapon", side, kind, c.Arsenal.Get(side, kind));
                    WriteFireMode(o, "sidearm", side, kind, c.Arsenal.GetSidearm(side, kind));
                }
            }
            o.Append(c.Offensive ? "mode offensive attacker " + c.Attacker : c.Training ? "mode training" : "mode conquest").Append("\n");
            foreach (Phase p in s.Phases)
            {
                o.Append("phase ").Append(Plain(p.Base0)).Append(" ").Append(Plain(p.Base1));
                foreach (int index in p.Sectors)
                {
                    int i = 0;
                    foreach (Sector q in s.Sectors)
                    {
                        if (i == index) o.Append(" ").Append(q.Name);
                        i++;
                    }
                }
                o.Append("\n");
            }
            for (int k = 0; k < s.Phases.Count; k++)
            {
                for (int side = 0; side < 2; side++)
                {
                    if (double.IsNaN(s.Phases[k].SpawnX[side])) continue;
                    o.Append("phasespawn ").Append(k + 1).Append(" ").Append(side).Append(" ").Append(Plain(s.Phases[k].SpawnX[side])).Append(" ").Append(Plain(s.Phases[k].SpawnY[side])).Append("\n");
                }
            }
            foreach (House h in s.Houses)
            {
                o.Append("house ").Append(Plain(h.X0)).Append(" ").Append(Plain(h.Y0)).Append(" ").Append(Plain(h.X1 - h.X0)).Append(" ").Append(Plain(h.Y1 - h.Y0));
                foreach (Door d in h.Doors) o.Append(" ").Append(House.EdgeNames[d.Edge]).Append("@").Append(Plain(d.Offset));
                o.Append("\n");
            }
            foreach (double[] k in s.Trucks)
            {
                o.Append("truck ").Append(Plain(k[0])).Append(" ").Append(Plain(k[1])).Append(" ").Append(Plain(k[2])).Append(" ").Append(Plain(k[3])).Append("\n");
            }
            foreach (double[] k in s.Fleet)
            {
                o.Append("vehicle ").Append(VehicleModel.Every[(int)k[4]].Key).Append(" ").Append(Plain(k[0])).Append(" ").Append(Plain(k[1])).Append(" ").Append(Plain(k[2])).Append(" ").Append(Plain(k[3])).Append("\n");
            }
            foreach (var k in s.Guns)
                o.Append("canon ").Append(Plain(k.X)).Append(" ").Append(Plain(k.Y)).Append(" ").Append(Plain(k.Heading)).Append(" ").Append(k.Flag).Append(k.Light ? " antitanque\n" : "\n");
            foreach (double[] k in s.Zones)
                o.Append("zona ").Append(Plain(k[0])).Append(" ").Append(Plain(k[1])).Append(" ").Append(Plain(k[2])).Append(" ").Append(Plain(k[3])).Append("\n");
            foreach (double[] k in s.Dropoffs)
            {
                o.Append("dropoff ").Append(Plain(k[0])).Append(" ").Append(Plain(k[1])).Append(" ").Append(Plain(k[2])).Append("\n");
            }
            foreach (Obstacle b in s.Barricades)
            {
                o.Append("barricade ").Append(Plain(b.X0)).Append(" ").Append(Plain(b.Y0)).Append(" ").Append(Plain(b.X1 - b.X0)).Append(" ").Append(Plain(b.Y1 - b.Y0)).Append("\n");
            }
            for (int k = 0; k < s.Breakables.Count; k++)
            {
                Obstacle b = s.Breakables[k];
                int state = s.BreakableStates[k];
                o.Append("breakable ").Append(Plain(b.X0)).Append(" ").Append(Plain(b.Y0)).Append(" ").Append(Plain(b.X1 - b.X0)).Append(" ").Append(Plain(b.Y1 - b.Y0)).Append(b.Tall ? " wall" : " fence");
                o.Append(state == Breakable.Intact ? "" : " " + StateNames[state]).Append("\n");
            }
            foreach (Obstacle b in s.Sandbags)
            {
                o.Append("sandbags ").Append(Plain(b.X0)).Append(" ").Append(Plain(b.Y0)).Append(" ").Append(Plain(b.X1 - b.X0)).Append(" ").Append(Plain(b.Y1 - b.Y0)).Append("\n");
            }
            foreach (ScenarioCamera cam in s.Cameras)
            {
                o.Append("camera ").Append(cam.Name).Append(" ").Append(Plain(cam.X)).Append(" ").Append(Plain(cam.Y)).Append(" ").Append(Plain(cam.Height));
                o.Append(" ").Append(Plain(cam.Heading)).Append(" ").Append(Plain(cam.Pitch)).Append("\n");
            }
            foreach (var landmark in s.Landmarks)
                o.Append("landmark ").Append(Plain(landmark.X)).Append(" ").Append(Plain(landmark.Y)).Append(" ").Append(landmark.Name).Append("\n");
            return o.ToString();
        }

        private static void WriteTown(StringBuilder o, Scenario s)
        {
            foreach (int[] row in s.Terreno.Levels) WriteRow(o, "cotas", row);
            foreach (int[] row in s.Terreno.Paving) WriteRow(o, "firme", row);
            foreach (Planta p in s.Plantas)
            {
                o.Append(p.Kind).Append(" ").Append(p.Style).Append(" ").Append(Plain(p.Eaves));
                if (p.Hollow) o.Append(" ").Append(p.DoorEdge).Append("@").Append(Plain(p.DoorOffset));
                if (p.Arcade) o.Append(" ").Append(p.DoorEdge).Append("@").Append(p.Arches).Append("@").Append(Plain(p.Depth)).Append(p.Shape.Length > 0 ? "@" + p.Shape : "");
                WritePoints(o, p.Points);
            }
            foreach (Tapia t in s.Tapias)
            {
                o.Append(t.Kind);
                if (!t.Kind.Equals("cortado")) o.Append(" ").Append(Plain(t.Height));
                if (t.Kind.Equals("ruina")) o.Append(" ").Append(Plain(t.Width));
                WritePoints(o, t.Points);
            }
            foreach (double[] k in s.War) o.Append("guerra ").Append(WarKinds[(int)k[0]]).Append(" ").Append(Plain(k[1])).Append(" ").Append(Plain(k[2])).Append(k[0] == 2.0 ? " " + Plain(k[3]) : "").Append("\n");
            foreach (Mueble m in s.Muebles)
            {
                if (m.Corners != null)
                {
                    o.Append("parcela ").Append(m.Kind);
                    WritePoints(o, m.Corners);
                    continue;
                }
                o.Append("mueble ").Append(m.Kind);
                WritePoints(o, new[] { m.X, m.Y, m.Width, m.Depth, m.Turn });
            }
            foreach (double[] a in s.Arroyos)
            {
                o.Append("arroyo");
                WritePoints(o, a);
            }
            foreach (double[] t in s.Trees)
            {
                o.Append("arbol");
                WritePoints(o, t);
            }
        }

        private static void WritePoints(StringBuilder o, double[] values)
        {
            foreach (double v in values) o.Append(" ").Append(Plain(v));
            o.Append("\n");
        }

        private static void WriteRow(StringBuilder o, string order, int[] row)
        {
            o.Append(order);
            foreach (int v in row) o.Append(" ").Append(v);
            o.Append("\n");
        }

        /// <summary>Hasta tres decimales, con punto en cualquier idioma.</summary>
        private static string Plain(double value)
        {
            long thousandths = (long)Math.Floor(Math.Abs(value) * 1000.0 + 0.5);
            string text = "" + thousandths / 1000L;
            long rest = thousandths % 1000L;
            if (rest > 0L) text = text + "." + (rest < 10L ? "00" : rest < 100L ? "0" : "") + rest;
            return value < 0.0 && thousandths > 0L ? "-" + text : text;
        }
    }
}
