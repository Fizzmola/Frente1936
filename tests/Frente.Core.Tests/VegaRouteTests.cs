using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisión 7: conectividad del mapa principal, distinto de Pueblo de pruebas y de Arén.</summary>
    public sealed class VegaRouteTests
    {
        private static Scenario Load()
        {
            string path = Path.GetFullPath("Scenarios/pueblo_de_la_vega.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), relative)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        private static void Connected(World world, double ax, double ay, double bx, double by, bool truck = false)
        {
            int start = truck ? world.CellAt(ax, ay) : world.NearestFree(ax, ay, 1);
            int goal = truck ? world.CellAt(bx, by) : world.NearestFree(bx, by, 1);
            if (truck)
            {
                Assert.True(world.IsTruckFree(start), "origen de camión inaccesible");
                Assert.True(world.IsTruckFree(goal), "destino de camión inaccesible");
            }
            Assert.NotEmpty(new Pathfinder(world, truck).Find(start, goal, 1));
        }

        [Fact]
        public void EntrancePlazaPatioAndHuertaAreConnected()
        {
            World world = Load().CreateWorld();
            Connected(world, 52, 77, 111, 76);
            Connected(world, 111, 76, 96, 100);
            Connected(world, 96, 100, 80, 110);
            Connected(world, 80, 110, 99, 114);
            Connected(world, 99, 114, 111, 122);
            // Las puertas reales están al sur y al este; las paredes norte y oeste permanecen cerradas.
            House passage = Array.Find(world.Houses, h => h.X0 == 84 && h.Y0 == 108);
            Assert.NotNull(passage);
            Assert.Equal(2, passage.Doors.Length);
            Assert.False(world.Collides(90, 114));
            Assert.False(world.Collides(96, 113));
            Assert.True(world.Collides(90, 108.2));
            Assert.True(world.Collides(84.2, 112));
        }

        [Fact]
        public void TheWellIsTheExistingLowCoverAndTheTownHallHasTwoDoors()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Contains(scenario.Dresses, d => d.Kind == "well" && d.X0 == 106 && d.Y0 == 73 && d.X1 == 108 && d.Y1 == 75);
            Obstacle well = Array.Find(world.Obstacles, o => o.X0 == 106 && o.Y0 == 73 && o.X1 == 108 && o.Y1 == 75);
            Assert.NotNull(well);
            Assert.False(well.Tall);
            House hall = Array.Find(world.Houses, h => h.X0 == 118 && h.Y0 == 88);
            Assert.NotNull(hall);
            Assert.Equal(2, hall.Doors.Length);
            Connected(world, 123, 86, 117, 94);
            Assert.Equal(4, scenario.Cameras.Count);
            foreach (ScenarioCamera camera in scenario.Cameras)
            {
                Assert.True(camera.Height > 0);
                if (camera.Height < 3) Assert.False(world.Collides(camera.X, camera.Y), camera.Name + " está dentro de un muro");
            }
        }

        [Fact]
        public void BothTrucksReachTheEntranceAndSouthwestDropoff()
        {
            World world = Load().CreateWorld();
            Assert.Equal(2, world.Vehicles.Length);
            foreach (Vehicle truck in world.Vehicles)
            {
                double[][] drops = Array.FindAll(world.Dropoffs, d => (int)d[2] == truck.Side);
                Assert.NotEmpty(drops);
                foreach (double[] drop in drops)
                {
                    Connected(world, truck.X, truck.Y, drop[0], drop[1], true);
                    Assert.False(Vehicle.Blocked(world, drop[0], drop[1], truck.Heading));
                }
            }
        }

        [Fact]
        public void TheBlockMetadataDoesNotChangeTheBattle()
        {
            Scenario scenario = Load();
            Assert.Equal("Pueblo de la Vega", scenario.MapName);
            Assert.Equal(216, scenario.Width);
            Assert.Equal(150, scenario.Height);
            Assert.Equal(4, scenario.Features.Count);
            Assert.DoesNotContain(scenario.Features, f => f.Contains("Arén"));
            scenario.Config.Seed = 57;
            Simulation sim = scenario.Start();
            string plain = File.ReadAllText("Scenarios/pueblo_de_la_vega.scenario");
            plain = System.Text.RegularExpressions.Regex.Replace(plain, "(?m)^(map|about|feature|camera) .*\r?\n", "");
            Scenario without = Scenario.Read(plain).Scenario;
            Assert.NotNull(without);
            without.Config.Seed = 57;
            Simulation other = without.Start();
            for (int tick = 0; tick < 600; tick++)
            {
                sim.Step();
                other.Step();
            }
            Assert.Equal(other.Checksum(), sim.Checksum());
        }
    }
}
