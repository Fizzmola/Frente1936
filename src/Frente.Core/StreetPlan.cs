using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Un tramo de calzada compartido: escenario, presentación, plano y pruebas.</summary>
    public sealed class StreetSegment
    {
        public readonly double Ax, Ay, Bx, By;
        public readonly double Width;
        /// <summary>road, path o plaza; solo acabado, no cambia el paso del núcleo.</summary>
        public readonly string Kind;
        /// <summary>exterior, threshold (hueco de puerta) o interior (suelo de la casa).</summary>
        public string Area = "exterior";

        public StreetSegment(double ax, double ay, double bx, double by, double width, string kind)
        {
            Ax = ax;
            Ay = ay;
            Bx = bx;
            By = by;
            Width = width;
            Kind = kind;
        }

        public StreetSegment Mirrored(double width, double height)
        {
            return new StreetSegment(width - Ax, height - Ay, width - Bx, height - By, Width, Kind);
        }

        public double Length
        {
            get { return Math.Sqrt((Bx - Ax) * (Bx - Ax) + (By - Ay) * (By - Ay)); }
        }

        /// <summary>Extremos que comparten una unión: se recorta el ancho, no se extiende sobre la otra vía.</summary>
        public bool JoinStart, JoinEnd;

        /// <summary>Polígono convexo de la cinta completa, no solo su eje.</summary>
        public double[][] Polygon()
        {
            double dx = (Bx - Ax) / Length, dy = (By - Ay) / Length;
            double ax = JoinStart ? Ax + dx * Width / 2.0 : Ax;
            double ay = JoinStart ? Ay + dy * Width / 2.0 : Ay;
            double bx = JoinEnd ? Bx - dx * Width / 2.0 : Bx;
            double by = JoinEnd ? By - dy * Width / 2.0 : By;
            double sx = -dy * Width / 2.0, sy = dx * Width / 2.0;
            return new[]
            {
                new[] { ax - sx, ay - sy }, new[] { ax + sx, ay + sy },
                new[] { bx + sx, by + sy }, new[] { bx - sx, by - sy }
            };
        }

        public bool Touches(double x0, double y0, double x1, double y1)
        {
            return Geometry.ConvexOverlap(Polygon(), new[]
            {
                new[] { x0, y0 }, new[] { x1, y0 }, new[] { x1, y1 }, new[] { x0, y1 }
            });
        }

        public bool Crosses(StreetSegment other)
        {
            return Geometry.ConvexOverlap(Polygon(), other.Polygon());
        }
    }

    /// <summary>Geometría 2D para revisar la huella visible, sin depender de Unity.</summary>
    public static class Geometry
    {
        public static bool ConvexOverlap(double[][] a, double[][] b)
        {
            return Separated(a, b) == false && Separated(b, a) == false;
        }

        private static bool Separated(double[][] a, double[][] b)
        {
            for (int i = 0; i < a.Length; i++)
            {
                double[] p = a[i], q = a[(i + 1) % a.Length];
                double nx = q[1] - p[1], ny = p[0] - q[0];
                if (Math.Abs(nx) + Math.Abs(ny) < 1e-9) continue;
                double a0 = double.MaxValue, a1 = double.MinValue;
                double b0 = double.MaxValue, b1 = double.MinValue;
                foreach (double[] v in a)
                {
                    double d = v[0] * nx + v[1] * ny;
                    a0 = Math.Min(a0, d);
                    a1 = Math.Max(a1, d);
                }
                foreach (double[] v in b)
                {
                    double d = v[0] * nx + v[1] * ny;
                    b0 = Math.Min(b0, d);
                    b1 = Math.Max(b1, d);
                }
                // Contacto de borde permitido; el área de cruce debe ser estrictamente positiva.
                if (Math.Min(a1, b1) - Math.Max(a0, b0) <= 1e-8) return true;
            }
            return false;
        }

        public static string BlockLabel(Obstacle o)
        {
            return (o.Tall ? "alto" : "bajo") + " [" + o.X0 + "," + o.Y0 + " → " + o.X1 + "," + o.Y1 + "]";
        }

        /// <summary>Errores de trazado de calles frente a obstáculos del núcleo, excluido el paso diseñado.</summary>
        public static string[] RoadProblems(World world, StreetSegment[] streets)
        {
            List<string> errors = new List<string>();
            foreach (StreetSegment street in streets)
            {
                if (street.Width <= 0.0 || street.Length < 0.01)
                {
                    errors.Add("tramo vacío o sin anchura");
                    continue;
                }
                if (street.Area != "exterior") continue;
                foreach (Obstacle o in world.Obstacles)
                {
                    if (o.Open || o.Water || o.PedestrianOnly) continue;
                    if (street.Touches(o.X0, o.Y0, o.X1, o.Y1)) errors.Add("calle " + street.Kind + " cruza " + BlockLabel(o));
                }
            }
            return errors.ToArray();
        }

        /// <summary>Cruce real entre dos cintas; no se permite duplicar una vía con otra.</summary>
        public static string[] DuplicateRoads(StreetSegment[] streets)
        {
            List<string> errors = new List<string>();
            for (int a = 0; a < streets.Length; a++)
            {
                for (int b = a + 1; b < streets.Length; b++)
                {
                    // Tramos contiguos que comparten una esquina pueden tocarse, no cubrirse.
                    if (streets[a].Crosses(streets[b]))
                        errors.Add("cintas superpuestas " + a + " y " + b);
                }
            }
            return errors.ToArray();
        }
    }
}
