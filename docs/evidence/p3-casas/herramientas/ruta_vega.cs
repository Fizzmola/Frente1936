// P4-09 · Análisis del recorrido despliegue → Era → Plaza. No forma parte de la suite.
// Para repetirlo: copiar a tests/Frente.Core.Tests/ y ejecutar
//   dotnet test tests/Frente.Core.Tests --filter ZzRutaVega --logger "console;verbosity=detailed"
using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    public sealed class ZzRutaVega
    {
        private readonly ITestOutputHelper output;
        public ZzRutaVega(ITestOutputHelper o) { output = o; }

        [Fact]
        public void Profiles()
        {
            string path = Path.GetFullPath("Scenarios/pueblo_de_la_vega.scenario");
            World world = Scenario.Read(File.ReadAllText(path), r => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), r))).Scenario.CreateWorld();
            double[][] ronda = { new double[] { 39, 75 }, new double[] { 54, 78.2 }, new double[] { 105, 78.2 } };
            string line = "";
            double worst = 0; string at = "";
            for (int k = 0; k < 2; k++)
            {
                double[] a = ronda[k], b = ronda[k + 1];
                double L = Math.Sqrt((b[0]-a[0])*(b[0]-a[0])+(b[1]-a[1])*(b[1]-a[1]));
                for (double t = 0; t < L; t += 1.0)
                {
                    double x = a[0] + (b[0]-a[0]) * t / L, y = a[1] + (b[1]-a[1]) * t / L;
                    double x2 = a[0] + (b[0]-a[0]) * (t+1) / L, y2 = a[1] + (b[1]-a[1]) * (t+1) / L;
                    double s = Math.Abs(world.Ground(x2, y2) - world.Ground(x, y));
                    if (s > worst) { worst = s; at = $"({x:F1},{y:F1})"; }
                    if (x >= 44 && x <= 80) line += $" {x:F0}:{world.Ground(x, y):F2}";
                }
            }
            output.WriteLine("ronda pendiente max por metro=" + worst.ToString("F2") + " en " + at);
            output.WriteLine("ronda" + line);
            for (double y = 70; y <= 82; y += 1)
            {
                string r = $"y={y}:";
                for (double x = 52; x <= 64; x += 1) r += $" {world.Ground(x, y):F1}";
                output.WriteLine(r);
            }
        }

        [Theory]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario", 8, 118, 47, 72)]
        [InlineData("pueblo_de_la_vega.scenario", 12, 75, 47, 72)]
        [InlineData("pueblo_de_la_vega.scenario", 12, 40, 47, 72)]
        [InlineData("pueblo_de_la_vega.scenario", 12, 110, 47, 72)]
        [InlineData("pueblo_de_la_vega.scenario", 47, 72, 111, 76)]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario", 70, 60, 111, 76)]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario", 70, 100, 111, 76)]
        public void Route(string file, double ax, double ay, double bx, double by)
        {
            string path = Path.GetFullPath("Scenarios/" + file);
            World world = Scenario.Read(File.ReadAllText(path), r => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), r))).Scenario.CreateWorld();
            int a = world.NearestFree(ax, ay, 1), b = world.NearestFree(bx, by, 1);
            int[] cells = new Pathfinder(world).Find(a, b, 1);
            double len = 0, maxSlope = 0, minClear = 99; string slopeAt = "", clearAt = "";
            double px = world.CellX(a), py = world.CellY(a);
            string pts = "";
            foreach (int c in cells)
            {
                double x = world.CellX(c), y = world.CellY(c);
                double d = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                len += d;
                int n = Math.Max(1, (int)(d / 0.5));
                for (int i = 1; i <= n; i++)
                {
                    double x0 = px + (x - px) * (i - 1) / n, y0 = py + (y - py) * (i - 1) / n;
                    double x1 = px + (x - px) * i / n, y1 = py + (y - py) * i / n;
                    double s = Math.Abs(world.Ground(x1, y1) - world.Ground(x0, y0)) / (d / n);
                    if (s > maxSlope) { maxSlope = s; slopeAt = $"({x1:F1},{y1:F1})"; }
                    double clear = 99;
                    foreach (Obstacle o in world.Obstacles)
                    {
                        if (o.Open || o.PedestrianOnly || o.Water) continue;
                        double dx = Math.Max(0, Math.Max(o.X0 - x1, x1 - o.X1)), dy = Math.Max(0, Math.Max(o.Y0 - y1, y1 - o.Y1));
                        clear = Math.Min(clear, Math.Sqrt(dx * dx + dy * dy));
                    }
                    if (clear < minClear) { minClear = clear; clearAt = $"({x1:F1},{y1:F1})"; }
                }
                pts += $" ({x:F0},{y:F0})";
                px = x; py = y;
            }
            double straight = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            output.WriteLine($"{file} ({ax},{ay})->({bx},{by}): celdas={cells.Length} largo={len:F1} recto={straight:F1} rodeo={len / straight:F2} pendiente_max={maxSlope:F2} en {slopeAt} ({Math.Atan(maxSlope) * 180 / Math.PI:F0} grados) holgura_min={minClear:F2} en {clearAt}");
            output.WriteLine("  " + pts);
        }
    }
}
