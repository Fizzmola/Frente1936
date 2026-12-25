using System;
using System.IO;
using Frente.Core;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    /// <summary>Los cuatro caminos que salen de la pista republicana: se suben, caben un camión y un tanque y llevan a donde deben.</summary>
    public class CaminosTests
    {
        private readonly ITestOutputHelper output;
        public CaminosTests(ITestOutputHelper output) { this.output = output; }

        private static Scenario Read(string file)
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game", "Assets"))) folder = Path.GetDirectoryName(folder);
            folder = Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.Combine(folder, file)), name => File.ReadAllText(Path.Combine(folder, name)));
            Assert.Equal("", read.Error);
            return read.Scenario;
        }

        private static readonly double[][] Routes =
        {
            new double[] { 2903, 1550, 2918, 1499, 2965.5, 1445.5, 3001, 1428.5 },
            new double[] { 2953.4, 1559, 3028, 1518, 3077, 1491, 3110.6, 1470.8 },
            new double[] { 2977, 1600, 3088.6, 1611, 3198.5, 1611, 3253, 1617, 3271, 1597 },
            new double[] { 2981, 1601.5, 3029, 1734, 3157.5, 1854, 3302.7, 1906, 3430, 1910.7, 3491.5, 1870.7 }
        };

        [Fact]
        public void TrucksAndTanksCanDriveTheFourRoads()
        {
            World world = Read("aren_grande.scenario").CreateWorld();
            foreach (VehicleModel model in new[] { VehicleModel.Truck, VehicleModel.Tank })
            {
                RoadField field = new RoadField(world, model);
                for (int k = 0; k < Routes.Length; k++)
                {
                    double[] r = Routes[k];
                    for (int leg = 0; leg + 3 < r.Length; leg += 2)
                    {
                        RoadRoute way = field.To(r[leg + 2], r[leg + 3]);
                        int cell = field.Near(world.CellAt(r[leg], r[leg + 1]), way);
                        Assert.True(cell >= 0, model.Key + ": no se entra en el camino " + k);
                        double meters = 0.0, steepest = 0.0, off = 0.0, sx = 0.0, sy = 0.0, straight = Math.Sqrt(Math.Pow(r[leg + 2] - r[leg], 2) + Math.Pow(r[leg + 3] - r[leg + 1], 2));
                        while (way[cell] > 0)
                        {
                            int next = field.Next(way, cell);
                            Assert.NotEqual(cell, next);
                            double x0 = field.X(cell), y0 = field.Y(cell), x1 = field.X(next), y1 = field.Y(next), d = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                            meters += d;
                            if (!RoadField.Paved(world, x1, y1)) off += d;
                            // En tramos de ocho metros, que es lo que pisa un camión.
                            double slope = Math.Abs(world.Ground(x1 + (x1 - x0) * 4 / d, y1 + (y1 - y0) * 4 / d) - world.Ground(x1 - (x1 - x0) * 4 / d, y1 - (y1 - y0) * 4 / d)) / 8.0;
                            if (slope > steepest) { steepest = slope; sx = x1; sy = y1; }
                            cell = next;
                        }
                        output.WriteLine($"{model.Key} camino {k} tramo {leg / 2}: {meters:0} m (recto {straight:0}), fuera {off:0} m, cuesta {steepest:P0} en {sx:0} {sy:0}");
                        Assert.True(meters < straight * 1.45 + 12, model.Key + ": da un rodeo en el camino " + k);
                        Assert.True(off < 12, model.Key + ": se sale del camino " + k + ", " + off + " m");
                        Assert.True(steepest < 0.33, model.Key + ": cuesta de " + steepest + " en el camino " + k);
                    }
                }
            }
        }
    }
}
