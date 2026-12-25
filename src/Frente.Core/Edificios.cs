using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Qué hay en un punto del mapa respecto a los edificios. También clasifica a cada edificio entero.</summary>
    public enum Recinto
    {
        /// <summary>Al raso, o una pieza abierta sin techo (fuente, puente).</summary>
        Exterior,
        /// <summary>Volumen cerrado: tapa, protege y no se entra.</summary>
        Macizo,
        /// <summary>Habitación bajo techo.</summary>
        Interior,
        /// <summary>Dentro de la huella, pero al raso. Como clase de edificio: casa con patio o corral.</summary>
        Patio,
        /// <summary>Restos de muro sin techo.</summary>
        Ruina,
        /// <summary>Paso cubierto y abierto a la calle: pasadizo o soportal.</summary>
        Pasadizo
    }

    /// <summary>
    /// Vista común de un edificio, venga de 'house' (Vega), de una planta real (Arén) o de un modelo de la galería
    /// (Comarca). No sustituye a sus datos ni a sus muros: responde a todos con las mismas preguntas.
    /// </summary>
    public sealed class Edificio
    {
        public readonly string Name;
        public readonly Recinto Kind;
        public readonly double X0, Y0, X1, Y1;
        /// <summary>Contorno real, o null si es el rectángulo X0..Y1.</summary>
        public readonly double[] Points;
        /// <summary>Rectángulos bajo techo (x0, y0, x1, y1), o null si lo está la huella entera.</summary>
        public readonly double[][] Roofs;
        /// <summary>
        /// Cota de cada piso sobre el suelo, empezando por 0. Hoy solo se pisa el primero: los demás se guardan
        /// medidos para cuando haya escaleras.
        /// </summary>
        public readonly double[] Floors;
        /// <summary>Puertas declaradas: centro del hueco y dirección hacia la calle (x, y, nx, ny). La galería no las declara.</summary>
        public readonly double[][] Doors;
        /// <summary>Parte maciza de un soportal.</summary>
        private readonly double[] core;

        private static readonly double[][] None = new double[0][];
        private static readonly double[] Ground = { 0.0 };

        private Edificio(string name, Recinto kind, double x0, double y0, double x1, double y1, double[] points, double[][] roofs, double[] floors, double[][] doors, double[] core)
        {
            Name = name;
            Kind = kind;
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            Points = points;
            Roofs = roofs;
            Floors = floors;
            Doors = doors;
            this.core = core;
        }

        public static Edificio Of(House h)
        {
            List<double[]> doors = new List<double[]>();
            foreach (Door d in h.Doors)
            {
                bool alongY = d.Edge < 2;
                double out_ = d.Edge % 2 == 0 ? -1.0 : 1.0;
                double x = d.Edge == 0 ? h.X0 : d.Edge == 1 ? h.X1 : h.X0 + d.Offset;
                double y = d.Edge == 2 ? h.Y0 : d.Edge == 3 ? h.Y1 : h.Y0 + d.Offset;
                doors.Add(new[] { x, y, alongY ? out_ : 0.0, alongY ? 0.0 : out_ });
            }
            return new Edificio("casa", doors.Count == 0 ? Recinto.Macizo : Recinto.Interior, h.X0, h.Y0, h.X1, h.Y1, null, null, Ground, doors.ToArray(), null);
        }

        public static Edificio Of(Planta p)
        {
            Recinto kind = p.Kind.Equals("pasadizo") || p.Arcade ? Recinto.Pasadizo : p.Hollow ? Recinto.Interior : Recinto.Macizo;
            double[][] doors = None;
            if (p.Hollow)
            {
                double[] at = p.AtDoor(0.0), away = p.AtDoor(-1.0);
                doors = new[] { new[] { at[0], at[1], away[0] - at[0], away[1] - at[1] } };
            }
            return new Edificio(p.Kind + " " + p.Style, kind, p.X0, p.Y0, p.X1, p.Y1, p.Points, null, Ground, doors, p.Arcade ? p.BehindArcade() : null);
        }

        /// <summary>
        /// Edificio de la galería. 'roofs' son sus techos medidos en el modelo; un mapa o una partida anteriores a la
        /// orden 'techo' no los traen y el edificio cuenta como abierto, igual que entonces.
        /// </summary>
        public static Edificio Of(Dressing d, double[][] roofs)
        {
            string name = d.Kind.Substring(d.Kind.IndexOf(':') + 1);
            Recinto kind;
            if (name.Contains("#Ruina_")) kind = Recinto.Ruina;
            else if (!d.Hollow) kind = Recinto.Macizo;
            else
            {
                double covered = 0.0, area = (d.X1 - d.X0) * (d.Y1 - d.Y0);
                foreach (double[] r in roofs)
                    covered += Math.Max(0.0, Math.Min(r[2], d.X1) - Math.Max(r[0], d.X0)) * Math.Max(0.0, Math.Min(r[3], d.Y1) - Math.Max(r[1], d.Y0));
                kind = covered < 0.1 * area ? Recinto.Exterior : name.Contains("pasadizo") ? Recinto.Pasadizo : covered < 0.85 * area ? Recinto.Patio : Recinto.Interior;
            }
            double[] floors = new double[d.Floors.Length + 1];
            d.Floors.CopyTo(floors, 1);
            return new Edificio(name, kind, d.X0, d.Y0, d.X1, d.Y1, null, d.Hollow ? roofs : null, floors, None, null) { solid = !d.Hollow };
        }

        /// <summary>Macizo aunque su clase sea otra: un lienzo de ruina no se atraviesa.</summary>
        private bool solid;
        /// <summary>Derruido en la partida: ya no hay techo ni dentro.</summary>
        public bool Ruined;

        public bool Contains(double x, double y)
        {
            return x > X0 && x < X1 && y > Y0 && y < Y1 && (Points == null || Polygon.Contains(Points, x, y));
        }

        /// <summary>Qué hay en ese punto si solo existiera este edificio.</summary>
        public Recinto At(double x, double y)
        {
            if (!Contains(x, y)) return Recinto.Exterior;
            if (Ruined) return Recinto.Ruina;
            if (solid || Kind == Recinto.Macizo) return Recinto.Macizo;
            if (core != null && Polygon.Contains(core, x, y)) return Recinto.Macizo;
            if (Roofs == null || Kind == Recinto.Exterior) return Kind;
            foreach (double[] r in Roofs)
                if (x >= r[0] && x <= r[2] && y >= r[1] && y <= r[3]) return Kind == Recinto.Pasadizo ? Recinto.Pasadizo : Recinto.Interior;
            return Recinto.Patio;
        }
    }

    /// <summary>Los edificios de un mundo repartidos en zonas de 16 m: Arén tiene centenares y se consultan a cada paso.</summary>
    internal sealed class Callejero
    {
        private const double Side = 16.0;
        private readonly int columns, rows;
        private readonly List<Edificio>[] zones;
        public readonly Edificio[] All;

        public Callejero(double width, double height, Edificio[] all)
        {
            All = all;
            columns = (int)(width / Side) + 1;
            rows = (int)(height / Side) + 1;
            zones = new List<Edificio>[columns * rows];
            foreach (Edificio e in all)
                for (int r = Row(e.Y0); r <= Row(e.Y1); r++)
                    for (int c = Column(e.X0); c <= Column(e.X1); c++)
                    {
                        int z = r * columns + c;
                        if (zones[z] == null) zones[z] = new List<Edificio>();
                        zones[z].Add(e);
                    }
        }

        private int Column(double x) { return Math.Max(0, Math.Min(columns - 1, (int)(x / Side))); }
        private int Row(double y) { return Math.Max(0, Math.Min(rows - 1, (int)(y / Side))); }

        /// <summary>Con edificios que se tocan manda lo más cerrado: interior, macizo, pasadizo, patio.</summary>
        public Recinto At(double x, double y)
        {
            List<Edificio> near = zones[Row(y) * columns + Column(x)];
            Recinto best = Recinto.Exterior;
            if (near == null) return best;
            foreach (Edificio e in near)
            {
                Recinto r = e.At(x, y);
                if (r == Recinto.Interior) return r;
                if (Rank(r) > Rank(best)) best = r;
            }
            return best;
        }

        private static int Rank(Recinto r)
        {
            return r == Recinto.Interior ? 5 : r == Recinto.Macizo ? 4 : r == Recinto.Pasadizo ? 3 : r == Recinto.Patio ? 2 : r == Recinto.Ruina ? 1 : 0;
        }
    }
}
