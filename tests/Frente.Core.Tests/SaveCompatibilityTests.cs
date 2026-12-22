using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P1-04: la pendiente de la mira entró en el formato 17. Los guardados anteriores se siguen cargando
    /// y continúan igual que en la versión que los escribió.
    /// </summary>
    public sealed class SaveCompatibilityTests
    {
        /// <summary>
        /// Generado con 64fbbba (formato 16) por docs/evidence/p1-diagnostico/herramientas/guardado:
        /// Pueblo de la Vega · Ofensiva, semilla 1936, tic 600, jugador en el soldado 2.
        /// Huellas medidas con ese mismo commit al cargarlo y tras 200 pasos más.
        /// </summary>
        private const string Format16Save = "Saves/vega_ofensiva_f16.save";
        private const long Format16AtLoad = 3919011438503699541L;
        private const long Format16After200 = 1120745831978862751L;

        [Fact]
        public void ASaveFrom64fbbbaLoadsAndContinuesAsInThatVersion()
        {
            string text = File.ReadAllText(Format16Save);
            Assert.StartsWith("FRENTE-1936-BATALLA 16\n", text);
            LoadResult loaded = SaveGame.Load(text);
            Assert.Equal("", loaded.Error);
            Assert.Equal(600, loaded.Sim.Tick);
            // El guardado no incluye quién controla a cada soldado: al cargar, el juego vuelve a ocupar la plaza.
            // El formato 16 no trae pendiente: el soldado dispara como en la versión que lo guardó.
            Assert.False(loaded.Sim.Soldiers[2].Intent.HasAimSlope);
            Assert.Equal(Format16AtLoad, loaded.Sim.Checksum());
            for (int t = 0; t < 200; t++) loaded.Sim.Step();
            Assert.Equal(Format16After200, loaded.Sim.Checksum());
        }

        [Fact]
        public void AnOldSaveResavedInTheNewFormatStillLoads()
        {
            LoadResult old = SaveGame.Load(File.ReadAllText(Format16Save));
            string resaved = SaveGame.Save(old.Scenario, old.Sim);
            Assert.StartsWith("FRENTE-1936-BATALLA " + StateCodec.Version + "\n", resaved);
            LoadResult again = SaveGame.Load(resaved);
            Assert.Equal("", again.Error);
            Assert.Equal(old.Sim.Checksum(), again.Sim.Checksum());
        }

        [Fact]
        public void ANewSaveKeepsTheAimSlopeAndContinuesTheSame()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/training.scenario"), r => File.ReadAllText(Path.Combine("Scenarios", r)));
            Assert.Equal("", read.Error);
            Scenario scenario = read.Scenario;
            scenario.Config.Seed = 1936;
            scenario.Config.HumanSide = 0;
            Simulation sim = scenario.Start();
            int id = sim.Soldiers.First(s => s.Side == 0).Id;
            Assert.True(new PlayerSeat(7, 0).Take(sim, id));
            Intent wanted = new Intent { MoveX = 1.0, LookX = 1.0, Aim = true, Fire = true, HasAimSlope = true, AimSlope = 0.05 };
            for (int t = 0; t < 120; t++)
            {
                if (sim.Soldiers[id].Alive) sim.Submit(7, id, wanted);
                sim.Step();
            }
            string saved = SaveGame.Save(scenario, sim);
            Assert.StartsWith("FRENTE-1936-BATALLA " + StateCodec.Version + "\n", saved);
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Equal("", loaded.Error);
            Assert.True(loaded.Sim.Soldiers[id].Intent.HasAimSlope);
            Assert.Equal(0.05, loaded.Sim.Soldiers[id].Intent.AimSlope);
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
            for (int t = 0; t < 200; t++)
            {
                sim.Step();
                loaded.Sim.Step();
            }
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
        }
    }
}
