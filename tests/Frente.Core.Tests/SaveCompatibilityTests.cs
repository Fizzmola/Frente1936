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
        /// Huella medida con ese mismo commit al cargarlo. Tras 200 pasos daba 1120745831978862751 en 64fbbba,
        /// y también aquí hasta que cambió la IA de llegada a destino (P1 · Plaza): seguir igual que la versión
        /// antigua ya no es lo esperado; lo que se exige es cargar el mismo estado y seguir de forma determinista.
        /// </summary>
        private const string Format16Save = "Saves/vega_ofensiva_f16.save";
        private const long Format16AtLoad = 3919011438503699541L;

        [Fact]
        public void ASaveFrom64fbbbaLoadsTheSameStateAndContinuesDeterministically()
        {
            string text = File.ReadAllText(Format16Save);
            Assert.StartsWith("FRENTE-1936-BATALLA 16\n", text);
            LoadResult loaded = SaveGame.Load(text);
            Assert.Equal("", loaded.Error);
            Assert.Equal(600, loaded.Sim.Tick);
            // El guardado sí incluye quién controla a cada soldado (ControllerId); al cargar, GameSession devuelve
            // a la IA al que llevaba el jugador y abre el despliegue para que vuelva a ocupar una plaza.
            // El formato 16 no trae pendiente: el soldado dispara como en la versión que lo guardó.
            Assert.False(loaded.Sim.Soldiers[2].Intent.HasAimSlope);
            Assert.Equal(Format16AtLoad, loaded.Sim.Checksum());
            LoadResult twin = SaveGame.Load(text);
            for (int t = 0; t < 200; t++)
            {
                loaded.Sim.Step();
                twin.Sim.Step();
            }
            Assert.Equal(twin.Sim.Checksum(), loaded.Sim.Checksum());
        }

        /// <summary>
        /// P6-06: generado con 5a487a6 (formato 17, el que escribía el juego hasta P6-06): tramo de la casa
        /// aragonesa, semilla 1936, tic 300, soldado 0 llevado por el jugador (mando 7) con pendiente de mira.
        /// Huella medida con ese mismo commit al cargarlo; tras 200 pasos daba 6821102180334042704.
        /// </summary>
        private const string Format17Save = "Saves/tramo_casa_f17.save";
        private const long Format17AtLoad = 8156632038384677438L;

        [Fact]
        public void ASaveFrom5a487a6LoadsTheSameStateAndContinuesDeterministically()
        {
            string text = File.ReadAllText(Format17Save);
            Assert.StartsWith("FRENTE-1936-BATALLA 17\n", text);
            LoadResult loaded = SaveGame.Load(text);
            Assert.Equal("", loaded.Error);
            Assert.Equal(300, loaded.Sim.Tick);
            Assert.True(loaded.Sim.Soldiers[0].Intent.HasAimSlope);
            Assert.Equal(0.05, loaded.Sim.Soldiers[0].Intent.AimSlope);
            Assert.Equal(Format17AtLoad, loaded.Sim.Checksum());
            LoadResult twin = SaveGame.Load(text);
            for (int t = 0; t < 200; t++)
            {
                loaded.Sim.Step();
                twin.Sim.Step();
            }
            Assert.Equal(twin.Sim.Checksum(), loaded.Sim.Checksum());
        }

        /// <summary>
        /// Generado con 58e76d9 (formato 21, el anterior a las reglas de rescate y alarma): campo de pruebas,
        /// semilla 1936, tic 1200. Huella medida con ese mismo commit al guardarlo.
        /// </summary>
        private const string Format21Save = "Saves/campo_f21.save";
        private const long Format21AtSave = 2274639235152195065L;

        [Fact]
        public void ASaveFrom58e76d9LoadsTheSameStateAndContinuesDeterministically()
        {
            string text = File.ReadAllText(Format21Save);
            Assert.StartsWith("FRENTE-1936-BATALLA 21\n", text);
            LoadResult loaded = SaveGame.Load(text);
            Assert.Equal("", loaded.Error);
            Assert.Equal(1200, loaded.Sim.Tick);
            Assert.Equal(Format21AtSave, loaded.Sim.Checksum());
            LoadResult twin = SaveGame.Load(text);
            for (int t = 0; t < 200; t++)
            {
                loaded.Sim.Step();
                twin.Sim.Step();
            }
            Assert.Equal(twin.Sim.Checksum(), loaded.Sim.Checksum());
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
