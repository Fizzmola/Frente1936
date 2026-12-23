using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Los bots de la comarca caben por las puertas de 1,5 m y no se quedan sin ruta en nichos entre muros.</summary>
    public sealed class ComarcaBotsTests
    {
        private static Simulation Start(int seed)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.GetFullPath("Scenarios/comarca_galeria.scenario")));
            Assert.True(read.Scenario != null, read.Error);
            read.Scenario!.Config.Seed = seed;
            return read.Scenario.Start();
        }

        [Fact]
        public void BotsFightWithoutGettingStuck()
        {
            Simulation sim = Start(3);
            while (!sim.Finished && sim.Tick < 6 * 60 * Simulation.TicksPerSecond) sim.Step();
            Assert.True(sim.Metrics.StuckDecisions < sim.Metrics.TravelDecisions * 0.06, sim.Metrics.StuckDecisions + " de " + sim.Metrics.TravelDecisions);
        }

        [Fact]
        public void ThePlazaFlagStandsInTheMiddleOfTheSquare()
        {
            // Estaba 8 m hacia la base del este y ayudaba a que ese bando ganara 29 de 32 batallas.
            Sector plaza = System.Linq.Enumerable.Single(Start(1).World.Sectors, s => s.Name == "Plaza");
            Assert.Equal((186.0 + 234.0) / 2.0, plaza.X, 3);
        }

        [Fact]
        public void ARouteGoesThroughADoorOneMetreAndAHalfWide()
        {
            // Muro de lado a lado con un hueco de 1,5 m que no coincide con el centro de ninguna casilla de 2 m.
            Obstacle[] walls =
            {
                new Obstacle(0, 19.9, 20.3, 20.15, true) { Unseen = true },
                new Obstacle(21.8, 19.9, 40, 20.15, true) { Unseen = true }
            };
            World world = new World(40, 40, walls, new Sector[0]);
            Assert.NotEmpty(new Pathfinder(world).Find(world.CellAt(21, 11), world.CellAt(21, 29), 1));
        }

        [Fact]
        public void ACellShutBetweenWallsIsNeverADestination()
        {
            Obstacle[] box =
            {
                new Obstacle(16, 16, 24, 16.25, true) { Unseen = true }, new Obstacle(16, 23.75, 24, 24, true) { Unseen = true },
                new Obstacle(16, 16, 16.25, 24, true) { Unseen = true }, new Obstacle(23.75, 16, 24, 24, true) { Unseen = true }
            };
            World world = new World(40, 40, box, new Sector[0]);
            int inside = world.CellAt(20.5, 20.5);
            Assert.False(world.Collides(20.5, 20.5));
            Assert.False(world.IsFree(inside));
            int near = world.NearestFree(20.5, 20.5, 1);
            Assert.True(world.CellX(near) < 16 || world.CellX(near) > 24 || world.CellY(near) < 16 || world.CellY(near) > 24);
        }
    }
}
