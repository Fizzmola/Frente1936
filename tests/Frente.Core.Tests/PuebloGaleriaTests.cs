using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// Mapa de pruebas con los edificios de la galería: la orden 'edificio' crea un muro alto macizo con el modelo encima,
    /// se conserva al reescribir el escenario y el pueblo queda conectado entre las bases y los tres sectores.
    /// </summary>
    public sealed class PuebloGaleriaTests
    {
        private static Scenario Load(string file = "pueblo_galeria")
        {
            string path = Path.GetFullPath("Scenarios/" + file + ".scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(path));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void EachBuildingIsATallSolidBlockWithItsModel(string file)
        {
            Scenario s = Load(file);
            Dressing[] buildings = s.Dresses.Where(d => d.Kind.StartsWith("edificio:")).ToArray();
            Assert.True(buildings.Length >= 25);
            foreach (Dressing d in s.Dresses.Where(d => d.Kind.StartsWith("decorado:")))
                Assert.DoesNotContain(s.Pieces, o => o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1);
            World world = s.CreateWorld();
            foreach (Dressing d in buildings)
            {
                Assert.Contains(world.Obstacles, o => o.Tall && o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1);
                Assert.True(world.Collides((d.X0 + d.X1) / 2.0, (d.Y0 + d.Y1) / 2.0), d.Kind + " no es macizo");
            }
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void BuildingsDoNotOverlapEachOther(string file)
        {
            Dressing[] b = Load(file).Dresses.Where(d => d.Kind.StartsWith("edificio:")).ToArray();
            for (int i = 0; i < b.Length; i++)
                for (int j = i + 1; j < b.Length; j++)
                {
                    bool overlap = b[i].X0 < b[j].X1 && b[j].X0 < b[i].X1 && b[i].Y0 < b[j].Y1 && b[j].Y0 < b[i].Y1;
                    Assert.False(overlap, b[i].Kind + " se solapa con " + b[j].Kind);
                }
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void BothBasesReachEverySector(string file)
        {
            Scenario s = Load(file);
            World world = s.CreateWorld();
            foreach (double bx in new[] { s.Base0, s.Base1 })
                foreach (Sector q in world.Sectors)
                {
                    int start = world.NearestFree(bx, world.Height / 2.0, 1);
                    int goal = world.NearestFree(q.X, q.Y, 1);
                    Assert.NotEmpty(new Pathfinder(world, false).Find(start, goal, 1));
                }
            foreach (ScenarioCamera camera in s.Cameras)
                if (camera.Height < 3) Assert.False(world.Collides(camera.X, camera.Y), camera.Name + " está dentro de un muro");
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void RewritingKeepsTheBuildings(string file)
        {
            Scenario s = Load(file);
            ScenarioResult again = Scenario.Read(Scenario.Write(s));
            Assert.True(again.Scenario != null, again.Error);
            Assert.Equal(s.Dresses.Count(d => d.Kind.StartsWith("edificio:")), again.Scenario.Dresses.Count(d => d.Kind.StartsWith("edificio:")));
            Assert.Equal(s.Dresses.Count(d => d.Kind.StartsWith("decorado:")), again.Scenario.Dresses.Count(d => d.Kind.StartsWith("decorado:")));
            Assert.Equal(s.Pieces.Count, again.Scenario.Pieces.Count);
        }

        [Fact]
        public void ARotationThatIsNotAQuarterTurnIsRefused()
        {
            ScenarioResult read = Scenario.Read("version 1\nname x\nsize 50 50\nedificio Casas__casa_aragonesa 10 10 8 8 45\nsector A 25 25 5\nmode conquest\n");
            Assert.Null(read.Scenario);
            Assert.Contains("90", read.Error);
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void TwoMinutesOfBattleRunAndSomeoneTakesASector(string file)
        {
            Simulation sim = Load(file).Start();
            for (int i = 0; i < 120 * Simulation.TicksPerSecond && !sim.Finished; i++) sim.Step();
            Assert.True(sim.SectorsOwned(0) + sim.SectorsOwned(1) > 0, "nadie ha tomado un sector en dos minutos");
        }
    }
}
