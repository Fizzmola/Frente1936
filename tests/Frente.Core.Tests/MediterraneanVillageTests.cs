using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public sealed class MediterraneanVillageTests
    {
        private static Scenario Load()
        {
            string directory = Path.GetFullPath("Scenarios");
            ScenarioResult result = Scenario.Read(File.ReadAllText(Path.Combine(directory, "pueblo_mediterraneo.scenario")),
                file => File.ReadAllText(Path.Combine(directory, file)));
            Assert.True(result.Scenario != null, result.Error);
            return result.Scenario;
        }

        [Fact]
        public void BothTeamsReachTheThreeFlagsFromEverySpawn()
        {
            Scenario map = Load();
            Simulation sim = map.Start();
            World world = sim.World;
            Assert.False(map.Config.Offensive);
            Assert.Equal(new[] { "Molino", "Plaza", "Huertas" }, world.Sectors.Select(sector => sector.Name));
            Assert.All(world.Sectors, sector => Assert.InRange(Math.Abs(world.Width / 2 - sector.X), 0.0, 5.0));
            Assert.True(world.Sectors[0].Y < world.Sectors[1].Y && world.Sectors[1].Y < world.Sectors[2].Y);
            Assert.Equal(64, sim.Soldiers.Length);
            Assert.Equal(64, sim.Soldiers.Select(s => (s.X, s.Y)).Distinct().Count());
            Assert.True(sim.Soldiers.Where(s => s.Side == 1).Min(s => s.X)
                - sim.Soldiers.Where(s => s.Side == 0).Max(s => s.X) > 185);

            Pathfinder finder = new Pathfinder(world);
            foreach (Sector flag in world.Sectors)
            {
                Assert.False(world.Collides(flag.X, flag.Y));
                Assert.True(world.IsFree(world.CellAt(flag.X, flag.Y)));
                foreach (Soldier soldier in sim.Soldiers)
                {
                    Assert.False(world.Collides(soldier.X, soldier.Y));
                    Assert.False(world.InsideHouse(soldier.X, soldier.Y));
                    Assert.False(flag.Contains(soldier.X, soldier.Y));
                    Assert.NotEmpty(finder.Find(world.CellAt(soldier.X, soldier.Y), world.CellAt(flag.X, flag.Y),
                        soldier.Side == 0 ? 1 : -1));
                }
            }
        }

        [Fact]
        public void ThePlazaHasTwoUsableFlanksAndTheVillageFootprintsMatchTheLayout()
        {
            World world = Load().CreateWorld();
            Pathfinder finder = new Pathfinder(world);
            foreach (var (ax, ay, bx, by) in new[] { (48, 30, 168, 31), (48, 91, 168, 88), (96, 40, 108, 58), (120, 40, 108, 58) })
            {
                int[] route = finder.Find(world.CellAt(ax, ay), world.CellAt(bx, by), 1);
                Assert.NotEmpty(route);
                if (ay == 30 || ay == 91) Assert.All(route, cell => Assert.InRange(Math.Abs(world.CellY(cell) - ay), 0.0, 12.0));
            }

            Assert.True(world.Collides(103, 19)); // Molino
            Assert.True(world.Collides(108, 68)); // Capilla
            Assert.True(world.Collides(102.4, 61.2)); // Pozo
            Assert.True(world.Collides(104.6, 58.6)); // Olivo
            Assert.Empty(Geometry.RoadProblems(world, world.Streets));
            Assert.Empty(Geometry.DuplicateRoads(world.Streets));
        }

        [Fact]
        public void TheIrrigationChannelSeparatesTheFieldsAndHasThreeWalkableBridges()
        {
            Scenario map = Load();
            World world = map.CreateWorld();
            Assert.Equal(3, map.Dresses.Count(d => d.Kind == "footbridge"));
            foreach (double x in new[] { 82.5, 108.0, 133.5 })
            {
                Assert.True(world.WalkableLine(x, 84.5, x, 91.0));
                Assert.False(world.IsTruckFree(world.CellAt(x, 87.5)));
            }
            foreach (double x in new[] { 74.0, 95.0, 120.0, 142.0 })
            {
                Assert.True(world.Collides(x, 87.5));
                Assert.False(world.WalkableLine(x, 84.5, x, 91.0));
            }
            foreach (StreetSegment route in world.Streets.Where(s => s.Area != "exterior"))
                Assert.True(world.WalkableLine(route.Ax, route.Ay, route.Bx, route.By));
        }

        [Fact]
        public void AllLaborBuildingsHaveAnExitOnTheOtherSide()
        {
            World world = Load().CreateWorld();
            Assert.Equal(10, world.Houses.Length);
            foreach (House house in world.Houses)
            {
                Assert.Equal(2, house.Doors.Length);
                bool lateral = house.Doors[0].Edge < 2;
                double cx = (house.X0 + house.X1) / 2.0;
                if (lateral)
                    Assert.True(world.WalkableLine(house.X0 - 0.45, house.Y0 + house.Doors[0].Offset,
                        house.X1 + 0.45, house.Y0 + house.Doors[1].Offset));
                else
                    Assert.True(world.WalkableLine(cx, house.Y0 - 0.45, cx, house.Y1 + 0.45));
            }
        }
    }
}
