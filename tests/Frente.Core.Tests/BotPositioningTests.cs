using System;
using System.IO;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Puestos, rutas y coberturas a los que de verdad se llega.</summary>
    public class BotPositioningTests
    {
        private static Simulation Aren()
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game"))) folder = Path.GetDirectoryName(folder);
            folder = Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.Combine(folder, "aren_real.scenario")), f => File.ReadAllText(Path.Combine(folder, f)));
            read.Scenario.Config.Seed = 301;
            return read.Scenario.Start();
        }

        [Fact]
        public void LosPatiosCerradosNoSonDestino()
        {
            World w = Aren().World;
            Pathfinder finder = new Pathfinder(w);
            int home = w.NearestFree(w.BaseX[0], w.BaseMiddle(0), 1);
            // Dentro de un patio sin puerta: el destino pasa a ser una casilla a la que se llega.
            foreach (double[] p in new[] { new[] { 125.0, 177.0 }, new[] { 119.0, 210.0 }, new[] { 40.0, 179.0 }, new[] { 279.0, 53.0 } })
            {
                Assert.False(w.IsCoverCell(w.CellAt(p[0], p[1])));
                int cell = w.NearestFree(p[0], p[1], 1);
                Assert.True(finder.Find(home, cell, 1).Length > 0, "sin ruta a " + p[0] + " " + p[1]);
            }
        }

        [Fact]
        public void EnArenLosBotsNoSeQuedanEmpujandoContraUnaTapia()
        {
            Simulation sim = Aren();
            while (!sim.Finished && sim.Tick < 6000) sim.Step();
            double stuck = 100.0 * sim.Metrics.StuckDecisions / sim.Metrics.TravelDecisions;
            Assert.True(stuck < 4.0, "atascos: " + stuck + " %");
        }

        [Fact]
        public void CadaSoldadoTieneSuRutaYLaMantiene()
        {
            World w = TestField.Create();
            Pathfinder finder = new Pathfinder(w);
            int from = w.NearestFree(20, 80, 1), to = w.NearestFree(200, 80, 1);
            int[] direct = finder.Find(from, to, 1);
            int different = 0;
            for (int taste = 1; taste <= 8; taste++)
            {
                int[] route = finder.Find(from, to, 1, taste);
                Assert.Equal(route, finder.Find(from, to, 1, taste));
                Assert.True(route.Length <= direct.Length * 1.5, "rodeo de " + route.Length + " frente a " + direct.Length);
                if (string.Join(",", route) != string.Join(",", direct)) different++;
            }
            Assert.True(different >= 6, "rutas distintas: " + different);
        }

        [Fact]
        public void LoQueSeAndaCuentaLosMuros()
        {
            World w = Scenario.Read(File.ReadAllText(Field()), null).Scenario.CreateWorld();
            Pathfinder finder = new Pathfinder(w);
            int start = w.NearestFree(20, 80, 1);
            finder.Survey(start, 9.0);
            Assert.Equal(0.0, finder.Walk(start), 6);
            Assert.True(finder.Walk(w.NearestFree(120, 80, 1)) < 0.0);
            for (int cell = 0; cell < w.Columns * w.Rows; cell++)
            {
                double walk = finder.Walk(cell);
                if (walk < 0.0) continue;
                double dx = (cell % w.Columns - start % w.Columns) * World.CellSize, dy = (cell / w.Columns - start / w.Columns) * World.CellSize;
                Assert.True(walk + 1e-6 >= Math.Sqrt(dx * dx + dy * dy));
                Assert.True(walk <= 18.0 + 1e-6);
            }
        }

        private static string Field()
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game"))) folder = Path.GetDirectoryName(folder);
            return Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios", "conquest_32.scenario");
        }
    }
}
