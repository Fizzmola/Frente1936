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
            Assert.Equal(new[] { "Era", "Plaza", "Corrales" }, world.Sectors.Select(sector => sector.Name));
            Assert.Equal(0, world.Sectors[1].X - world.Width / 2);
            Assert.Equal(world.Sectors[0].X, world.Width - world.Sectors[2].X);
            Assert.Equal(world.Sectors[0].Y, world.Sectors[2].Y);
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
            foreach (var (ax, ay, bx, by) in new[] { (43, 52, 173, 52), (67, 98, 149, 98), (96, 68, 108, 75), (120, 68, 108, 75) })
            {
                int[] route = finder.Find(world.CellAt(ax, ay), world.CellAt(bx, by), 1);
                Assert.NotEmpty(route);
                if (ay == 52 || ay == 98) Assert.All(route, cell => Assert.InRange(Math.Abs(world.CellY(cell) - ay), 0.0, 7.0));
            }

            Assert.True(world.Collides(82, 78)); // Molino
            Assert.True(world.Collides(108, 83)); // Capilla
            Assert.True(world.Collides(102.4, 76.2)); // Pozo
            Assert.True(world.Collides(104.6, 73.6)); // Olivo
            foreach (Obstacle obstacle in world.Obstacles)
            {
                Assert.Contains(world.Obstacles, other => obstacle.Tall == other.Tall
                    && Math.Abs(other.X0 - (world.Width - obstacle.X1)) <= 0.02
                    && Math.Abs(other.X1 - (world.Width - obstacle.X0)) <= 0.02
                    && Math.Abs(other.Y0 - obstacle.Y0) < 0.001 && Math.Abs(other.Y1 - obstacle.Y1) < 0.001);
            }
            Assert.Empty(Geometry.RoadProblems(world, world.Streets));
            Assert.Empty(Geometry.DuplicateRoads(world.Streets));
        }
    }
}
