using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisiones 7 y 8: conectividad y relieve del mapa principal, distinto de Arén.</summary>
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
            Connected(world, 99, 114, 94, 128);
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
        public void RaisedCenterAndLowCountryShareTheSameTerrain()
        {
            Scenario scenario = Load();
            Assert.Single(scenario.Mesas);
            World world = scenario.CreateWorld();
            Assert.Equal(5.5, world.Ground(111, 70), 2);
            Assert.Equal(5.5, world.Ground(106, 55), 2);
            string vegaHeights = "Plaza=" + world.Ground(111, 70) + " iglesia=" + world.Ground(106, 55)
                + " era=" + world.Ground(47, 72) + " huerta=" + world.Ground(111, 122) + " este=" + world.Ground(146, 109);
            Assert.True(world.Ground(47, 72) < 1.0, vegaHeights);
            Assert.True(world.Ground(94, 128) < 1.0, vegaHeights);
            Assert.Equal(0.0, world.Ground(8, 75), 2);
            Assert.Equal(0.0, world.Ground(208, 83), 2);
            // El casco llega también bajo las casas orientales; no es una plataforma solo de la Plaza.
            Assert.True(world.Ground(146, 109) > 2.5, vegaHeights);
            // El relieve cambia la visión sin convertir el mapa en un muro: se valida con una
            // meseta equivalente al sur del casco, sin confundir una colisión rectangular con la loma.
            World slope = new World(100, 100, new Obstacle[0], new Sector[0]);
            slope.SetRelief(new[] { new Mesa(50, 50, 12, 34, 5.5) });
            Assert.Equal(5.5, slope.Ground(50, 50), 2);
            Assert.True(slope.Ground(50, 90) < 1.0);
            string profile = "base=" + slope.Ground(50, 85) + " centro=" + slope.Ground(50, 50) + " borde=" + slope.Ground(50, 20)
                + " mitad=" + slope.Ground(50, 52) + " ladera=" + slope.Ground(50, 65);
            Assert.False(slope.TerrainClear(50, 85, 50, 20), profile);
            // Todas las esquinas de cada casa comparten la misma rejilla y tienen cimiento.
            foreach (House h in world.Houses)
            {
                foreach (double[] p in new[] { new[] { h.X0, h.Y0 }, new[] { h.X1, h.Y0 }, new[] { h.X1, h.Y1 }, new[] { h.X0, h.Y1 } })
                {
                    Assert.True(world.Ground(p[0], p[1]) >= 0.0);
                    Assert.False(world.Collides(p[0], p[1]) == false && double.IsNaN(world.Ground(p[0], p[1])));
                }
            }
        }

        [Fact]
        public void ChurchAndHallAreUsefulInteriorsWithTwoDoors()
        {
            World world = Load().CreateWorld();
            House church = Array.Find(world.Houses, h => h.X0 == 97 && h.Y0 == 49);
            Assert.NotNull(church);
            Assert.Equal(2, church.Doors.Length);
            Assert.False(world.Collides(106, 61), "entrada sur de la iglesia");
            Assert.False(world.Collides(115, 54), "salida este de la iglesia");
            Assert.True(world.Collides(106, 49.2), "el altar no es una puerta falsa");
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(106, 64, 1), world.NearestFree(117, 54, 1), 1));
            House hall = Array.Find(world.Houses, h => h.X0 == 118 && h.Y0 == 88);
            Assert.NotNull(hall);
            Assert.Equal(2, hall.Doors.Length);
            Assert.False(world.Collides(123, 88));
            Assert.False(world.Collides(118, 94));
            House passage = Array.Find(world.Houses, h => h.X0 == 84 && h.Y0 == 108);
            Assert.NotNull(passage);
            Assert.Equal(2, passage.Doors.Length);
            Assert.False(world.Collides(90, 114));
            Assert.False(world.Collides(96, 113));
        }

        [Fact]
        public void PatioIsAFootShortcutNotATruckRoad()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Contains(scenario.Dresses, d => d.Kind == "steps" && d.X0 == 76.5 && d.Y0 == 106.5);
            Assert.False(world.Collides(77.5, 111));
            Assert.True(world.Touches(77.5, 111, 1.15), "el camión no cabe por los escalones");
            Assert.False(world.IsTruckFree(world.CellAt(77.5, 111)));
            Connected(world, 106, 76, 77, 105);
            Connected(world, 77, 105, 99, 114);
            Connected(world, 99, 114, 94, 128);
            // La calzada paralela sí es un recorrido de camiones de principio a fin.
            Connected(world, 8, 75, 94, 128, true);
            Connected(world, 208, 83, 94, 128, true);
            Assert.Equal(47, world.Sectors[0].X);
            Assert.Equal(72, world.Sectors[0].Y);
        }

        [Fact]
        public void TheBlockMetadataDoesNotChangeTheBattle()
        {
            Scenario scenario = Load();
            Assert.Equal("Pueblo de la Vega", scenario.MapName);
            Assert.Equal(216, scenario.Width);
            Assert.Equal(150, scenario.Height);
            Assert.Equal(5, scenario.Features.Count);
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
