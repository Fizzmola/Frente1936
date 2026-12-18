using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Datos compartidos, relieve y pasos fluviales de la revisión 6.</summary>
    public sealed class TerrainTests
    {
        private static string River(string bridge = "dress footbridge 97 173 3 14\n", string extra = "")
        {
            return "version 1\nname Rio\nsize 360 260\nsector A 194 20 8\nsector B 194 238 8\nforce 0 5 5\nforce 1 5 5\nmode conquest\n"
                + "water 0 174 97 12\nwater 100 174 88 12\n" + bridge + extra;
        }

        private static Scenario Load(string name)
        {
            string path = Path.GetFullPath("Scenarios/" + name + ".scenario");
            string folder = Path.GetDirectoryName(path);
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(folder, relative)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        [Fact]
        public void BridgeCrossesHorizontalRiverInEitherDirection()
        {
            Dressing bridge = new Dressing("footbridge", 97, 173, 100, 187, 0);
            Obstacle water = new Obstacle(0, 174, 97, 186, false) { Water = true };
            bool northSouth;
            bool x = bridge.X1 >= water.X0 && bridge.X0 <= water.X1;
            bool y = bridge.Y0 <= water.Y0 + 0.600001 && bridge.Y1 >= water.Y1 - 0.600001;
            Assert.True(x && y, "componentes: x=" + x + ", y=" + y);
            Assert.True(bridge.Crosses(water, out northSouth), "el primer tramo del río de Arén");
            Assert.True(northSouth);
            Assert.True(bridge.Crosses(new Obstacle(100, 174, 188, 186, false), out northSouth), "el segundo tramo contiguo");
            Assert.True(northSouth);
        }

        [Fact]
        public void WaterBlocksMovementButNotSightAndOnlyTheBridgeIsPassable()
        {
            Scenario scenario = Scenario.Read(River()).Scenario;
            Assert.NotNull(scenario);
            World world = scenario.CreateWorld();
            Assert.True(world.Collides(20, 180));
            Assert.False(world.Collides(98.5, 180));
            Assert.True(world.LineOfSight(20, 160, 20, 200));
            Assert.Equal(0, world.CoverAgainst(20, 170, 20, 190));
            Assert.False(world.WalkableLine(20, 160, 20, 200));
            Assert.True(world.WalkableLine(98.5, 160, 98.5, 200));
            Pathfinder path = new Pathfinder(world);
            Assert.NotEmpty(path.Find(world.CellAt(98.5, 160), world.CellAt(98.5, 200), 1));
            int[] detour = path.Find(world.CellAt(20, 160), world.CellAt(20, 200), 1);
            Assert.NotEmpty(detour);
            foreach (int cell in detour)
            {
                if (world.CellY(cell) < 174 || world.CellY(cell) > 186) continue;
                Assert.False(world.Collides(world.CellX(cell), world.CellY(cell)), "la ruta pisa agua fuera de un puente");
                Assert.True(world.CellX(cell) > 96 && world.CellX(cell) < 101, "el camino cruza por la pasarela");
            }
            ScenarioResult again = Scenario.Read(Scenario.Write(scenario));
            Assert.Equal("", again.Error);
            Assert.False(again.Scenario.CreateWorld().Collides(98.5, 180));
        }

        [Fact]
        public void InvalidRiverAndBridgeDataIsRejected()
        {
            Assert.Contains("cauce", Scenario.Read(River("dress footbridge 97 174 3 8\n")).Error);
            Assert.Contains("meseta", Scenario.Read(River(extra: "mesa 50 50 10 5 2\n")).Error);
            Assert.Contains("fuera", Scenario.Read(River(extra: "dress castle 10 10 460 6\n")).Error);
            Assert.Contains("coincide", Scenario.Read(River(extra: "dress warehouse 10 10 6 6\n")).Error);
        }

        [Fact]
        public void ReliefUsesAGridAndAHillCanHideTheLowGround()
        {
            World world = new World(100, 100, new Obstacle[0], new Sector[0]);
            Assert.Equal(0.0, world.Ground(50, 50));
            world.SetRelief(new[] { new Mesa(50, 50, 10, 30, 12) });
            Assert.Equal(12.0, world.Ground(50, 50), 3);
            Assert.Equal(0.0, world.Ground(0, 0), 3);
            Assert.True(world.Ground(50, 65) > 0.0 && world.Ground(50, 65) < 12.0);
            Assert.False(world.TerrainClear(10, 50, 90, 50));
            Assert.True(world.TerrainClear(50, 50, 55, 50));
            Assert.True(world.TerrainClear(10, 10, 20, 10));
        }

        [Fact]
        public void IncludesAreValidatedExpandedAndIndependentFromTheOriginalFiles()
        {
            string tail = "name Compartido\nsize 100 80\nsector A 50 40 10\nforce 0 5 5\nforce 1 5 5\n";
            Dictionary<string, string> files = new Dictionary<string, string>
            {
                ["maps/planta.inc"] = tail + "include ../extra/rio.inc\n",
                ["extra/rio.inc"] = "water 0 35 47 10\nwater 53 35 47 10\ndress footbridge 47 33 6 14\n"
            };
            ScenarioResult read = Scenario.Read("version 1\ninclude maps/planta.inc\nmode conquest\n", path => files[path]);
            Assert.Equal("", read.Error);
            Assert.False(read.Scenario.CreateWorld().Collides(50, 40));
            string saved = SaveGame.Save(read.Scenario, read.Scenario.Start());
            Assert.DoesNotContain("include", saved);
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Equal("", loaded.Error);
            Assert.False(loaded.Sim.World.Collides(50, 40));

            files["maps/planta.inc"] = "include planta.inc\n";
            Assert.Contains("circular", Scenario.Read("version 1\ninclude maps/planta.inc\n", path => files[path]).Error);
            Assert.Contains("carpeta", Scenario.Read("version 1\ninclude ../fuera.inc\n", path => null).Error);
            Assert.Contains("no se puede", Scenario.Read("version 1\ninclude maps/planta.inc\n", path => null).Error);
            Assert.Contains("include", Scenario.Read("version 1\ninclude maps/planta.inc\n").Error);
        }

        [Fact]
        public void ArenLoadsItsSharedLayoutAndKeepsTheThreeCrossings()
        {
            Scenario scenario = Load("aren");
            Assert.Equal("Arén", scenario.MapName);
            Assert.Equal(5, scenario.Sectors.Count);
            Assert.True(scenario.Mesas.Count >= 2);
            foreach (double x in new[] { 98.5, 194.0, 301.0 }) Assert.False(scenario.CreateWorld().Collides(x, 180));
            World world = scenario.CreateWorld();
            foreach (double x in new[] { 20.0, 140.0, 250.0, 340.0 }) Assert.True(world.Collides(x, 180));
            Assert.True(world.IsTruckFree(world.CellAt(194, 175)), "el puente de piedra admite camiones");
            Assert.True(world.IsTruckFree(world.CellAt(194, 185)), "el puente de piedra termina en la otra orilla");
            Assert.False(world.IsTruckFree(world.CellAt(98.5, 180)), "la pasarela no admite camiones");
            Assert.False(world.IsTruckFree(world.CellAt(301, 180)), "el puente ferroviario no admite camiones");
            Assert.True(world.Touches(301, 180, 0.2), "un camión no puede vadear la plataforma peatonal");
            Assert.False(Vehicle.Blocked(world, 194, 180, System.Math.PI / 2.0), "el puente de piedra no está cerrado a los camiones");
            // Los escalones de Vega reutilizan esta restricción sin retirar las pasarelas de Arén.
            Assert.True(world.Touches(301, 180, 0.2), "el puente ferroviario sigue siendo solo peatonal");
            foreach (Sector sector in world.Sectors)
            {
                int target = world.NearestFree(sector.X, sector.Y, 1);
                foreach (int side in new[] { 0, 1 })
                {
                    int start = world.NearestFree(side == 0 ? scenario.Base0 : scenario.Base1, world.Height / 2.0, 1);
                    Assert.NotEmpty(new Pathfinder(world).Find(start, target, 1));
                }
            }
        }
    }
}
