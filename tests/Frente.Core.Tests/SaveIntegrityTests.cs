using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P6-06: un guardado dañado o de otra versión se rechaza con un motivo claro, y uno bueno no se rechaza
    /// por cambiar los saltos de línea. Los guardados antiguos siguen cargando (SaveCompatibilityTests).
    /// </summary>
    public sealed class SaveIntegrityTests
    {
        private const string Split = "\n=====\n";

        private static string NewSave()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/tramo_casa_aragonesa.scenario"), r => File.ReadAllText(Path.Combine("Scenarios", r)));
            Assert.True(read.Scenario != null, read.Error);
            read.Scenario.Config.Seed = 1936;
            Simulation sim = read.Scenario.Start();
            for (int t = 0; t < 120; t++) sim.Step();
            return SaveGame.Save(read.Scenario, sim);
        }

        /// <summary>La misma huella que el guardado, para fabricar archivos que solo fallen por lo que se prueba.</summary>
        private static long Fnv(string text)
        {
            long h = 1469598103934665603L;
            foreach (char c in text) h = (h ^ c) * 1099511628211L;
            return h;
        }

        private static string Join(string head, string scenario, string body)
        {
            return head + Split + scenario + Split + body + Split + Fnv(scenario + Split + body);
        }

        [Fact]
        public void TheFormatIs27AndANewSaveLoads()
        {
            string saved = NewSave();
            Assert.Equal(27, StateCodec.Version);
            Assert.StartsWith("FRENTE-1936-BATALLA 27\n", saved);
            Assert.Equal("", SaveGame.Load(saved).Error);
        }

        /// <summary>Antes de P6-06 la huella solo cubría el estado: un mapa de otro tamaño cargaba sin aviso.</summary>
        [Fact]
        public void AChangedScenarioInANewSaveIsRejected()
        {
            string saved = NewSave();
            string[] parts = TextTools.Cut(saved, Split);
            string tampered = saved.Replace(parts[1], parts[1].Replace("seed 1936", "seed 1937"));
            Assert.NotEqual(saved, tampered);
            LoadResult loaded = SaveGame.Load(tampered);
            Assert.Null(loaded.Sim);
            Assert.Equal("el archivo está dañado", loaded.Error);
        }

        /// <summary>Antes de P6-06 los datos que sobraban tras el estado se ignoraban.</summary>
        [Fact]
        public void LeftoverDataAfterTheStateIsRejected()
        {
            string[] parts = TextTools.Cut(NewSave(), Split);
            Assert.Equal("", SaveGame.Load(Join(parts[0], parts[1], parts[2])).Error);
            LoadResult loaded = SaveGame.Load(Join(parts[0], parts[1], parts[2] + "5 5 5 "));
            Assert.Null(loaded.Sim);
            Assert.Equal("guardado incompleto o dañado", loaded.Error);
        }

        [Fact]
        public void ACutStateIsRejected()
        {
            string[] parts = TextTools.Cut(NewSave(), Split);
            LoadResult loaded = SaveGame.Load(Join(parts[0], parts[1], parts[2].Substring(0, parts[2].Length / 2)));
            Assert.Null(loaded.Sim);
            Assert.NotEqual("", loaded.Error);
        }

        [Theory]
        [InlineData("")]
        [InlineData("FRENTE-1936-BATALLA 19")]
        [InlineData("hola\n=====\nmundo")]
        [InlineData("\0\0\0\u0001")]
        public void SomethingThatIsNotASaveIsRejected(string text)
        {
            LoadResult loaded = SaveGame.Load(text);
            Assert.Null(loaded.Sim);
            Assert.Equal("no es una batalla guardada o está incompleta", loaded.Error);
        }

        [Fact]
        public void ATruncatedFileIsRejected()
        {
            string saved = NewSave();
            LoadResult loaded = SaveGame.Load(saved.Substring(0, saved.Length - 4));
            Assert.Null(loaded.Sim);
            Assert.Equal("el archivo está dañado", loaded.Error);
            Assert.Null(SaveGame.Load(saved.Substring(0, saved.Length / 2)).Sim);
        }

        [Fact]
        public void AFlippedDigitInTheStateIsRejected()
        {
            string saved = NewSave();
            string[] parts = TextTools.Cut(saved, Split);
            int at = parts[2].IndexOf('7');
            Assert.True(at >= 0);
            string body = parts[2].Substring(0, at) + "8" + parts[2].Substring(at + 1);
            LoadResult loaded = SaveGame.Load(parts[0] + Split + parts[1] + Split + body + Split + parts[3]);
            Assert.Null(loaded.Sim);
            Assert.Equal("el archivo está dañado", loaded.Error);
        }

        [Theory]
        [InlineData("2", "la batalla se guardó con una versión del juego demasiado antigua")]
        [InlineData("28", "la batalla se guardó con una versión más nueva del juego")]
        [InlineData("99", "la batalla se guardó con una versión más nueva del juego")]
        [InlineData("26", "la batalla se guardó con otra versión del juego")]
        [InlineData("27 ", "la batalla se guardó con otra versión del juego")]
        [InlineData("x", "la batalla se guardó con otra versión del juego")]
        public void AnotherVersionIsRejectedWithItsReason(string version, string why)
        {
            string saved = NewSave().Replace("FRENTE-1936-BATALLA 27\n", "FRENTE-1936-BATALLA " + version + "\n");
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Null(loaded.Sim);
            Assert.Equal(why, loaded.Error);
        }

        /// <summary>Un guardado copiado o abierto con un editor de Windows pasa a CRLF: antes ya no se reconocía.</summary>
        [Fact]
        public void WindowsLineEndingsStillLoad()
        {
            string saved = NewSave();
            LoadResult loaded = SaveGame.Load(saved.Replace("\n", "\r\n"));
            Assert.Equal("", loaded.Error);
            Assert.Equal(SaveGame.Load(saved).Sim.Checksum(), loaded.Sim.Checksum());
            LoadResult old = SaveGame.Load(File.ReadAllText("Saves/vega_ofensiva_f16.save").Replace("\n", "\r\n"));
            Assert.Equal("", old.Error);
        }
    }
}
