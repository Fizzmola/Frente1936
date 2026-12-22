using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P6-06: guardar, cargar y seguir simulando da lo mismo que no haber guardado.
    /// Se compara la huella y además el estado completo que escribe el guardado, en varios escenarios y semillas.
    /// </summary>
    public sealed class SaveRoundTripTests
    {
        private static Scenario Load(string file, int seed)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.True(read.Scenario != null, read.Error);
            read.Scenario.Config.Seed = seed;
            return read.Scenario;
        }

        private static void Run(Simulation sim, int steps)
        {
            for (int i = 0; i < steps && !sim.Finished; i++) sim.Step();
        }

        [Theory]
        [InlineData("pueblo_de_la_vega.scenario", 1936, 300, 600)]
        [InlineData("pueblo_de_la_vega.scenario", 7, 900, 600)]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario", 1936, 600, 600)]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario", 42, 1500, 600)]
        [InlineData("tramo_casa_aragonesa.scenario", 1936, 300, 600)]
        [InlineData("tramo_casa_aragonesa.scenario", 3, 50, 900)]
        [InlineData("conquest_32.scenario", 11, 400, 600)]
        [InlineData("front_32.scenario", 5, 400, 600)]
        [InlineData("offensive_32.scenario", 23, 400, 600)]
        [InlineData("village_32.scenario", 5, 400, 600)]
        [InlineData("belchite_plaza.scenario", 1937, 400, 600)]
        [InlineData("pueblo_mediterraneo.scenario", 8, 400, 600)]
        [InlineData("aren.scenario", 2, 400, 600)]
        [InlineData("assault_10.scenario", 9, 400, 600)]
        [InlineData("training.scenario", 1, 200, 400)]
        public void SavingAndLoadingDoesNotChangeWhatHappensNext(string file, int seed, int before, int after)
        {
            Scenario scenario = Load(file, seed);
            Simulation original = scenario.Start();
            Run(original, before);
            string saved = SaveGame.Save(scenario, original);
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Equal("", loaded.Error);
            Assert.Equal(original.Tick, loaded.Sim.Tick);
            Assert.Equal(original.Checksum(), loaded.Sim.Checksum());
            Assert.Equal(saved, SaveGame.Save(loaded.Scenario, loaded.Sim));
            for (int t = 0; t < after; t++)
            {
                original.Step();
                loaded.Sim.Step();
                if (t % 50 == 49) Assert.True(original.Checksum() == loaded.Sim.Checksum(), file + " semilla " + seed + ": diverge antes del tic " + original.Tick);
            }
            Assert.Equal(original.Checksum(), loaded.Sim.Checksum());
            Assert.Equal(SaveGame.Save(scenario, original), SaveGame.Save(loaded.Scenario, loaded.Sim));
        }
    }
}
