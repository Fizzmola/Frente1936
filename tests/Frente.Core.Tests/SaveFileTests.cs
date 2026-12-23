using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>P6-06: el archivo del guardado nunca queda sin una batalla válida, aunque el juego se cierre a medias.</summary>
    public sealed class SaveFileTests : IDisposable
    {
        private readonly string folder;
        private readonly string path;

        public SaveFileTests()
        {
            folder = Path.Combine(Path.GetTempPath(), "frente-p6-06-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "batalla.guardado");
        }

        public void Dispose()
        {
            Directory.Delete(folder, true);
        }

        /// <summary>Mismo formato que escribe el juego: bando del jugador y después el guardado.</summary>
        private static string GameText(int seed, int ticks)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/tramo_casa_aragonesa.scenario"), r => File.ReadAllText(Path.Combine("Scenarios", r)));
            Assert.True(read.Scenario != null, read.Error);
            read.Scenario.Config.Seed = seed;
            Simulation sim = read.Scenario.Start();
            for (int t = 0; t < ticks; t++) sim.Step();
            return "0\n" + SaveGame.Save(read.Scenario, sim);
        }

        private static bool Valid(string text)
        {
            return SaveFile.Playable(text);
        }

        [Fact]
        public void OnlyAGameSaveIsPlayable()
        {
            string saved = GameText(1, 30);
            Assert.True(SaveFile.Playable(saved));
            Assert.True(SaveFile.Playable("-1" + saved.Substring(1)));
            Assert.False(SaveFile.Playable("2" + saved.Substring(1)));
            Assert.False(SaveFile.Playable(saved.Substring(2)));
            Assert.False(SaveFile.Playable(saved.Substring(0, saved.Length - 3)));
            Assert.False(SaveFile.Playable(""));
        }

        [Fact]
        public void LasCifrasPersonalesViajanConLaBatallaYLosGuardadosViejosSiguenValiendo()
        {
            string old = GameText(1, 30);
            string battle = old.Substring(old.IndexOf('\n') + 1);
            int side;
            int[] personal;
            string rest;
            string saved = SaveFile.Header(1, new[] { 7, 2, 40, 9 }) + battle;
            Assert.True(SaveFile.Playable(saved));
            Assert.True(SaveFile.Split(saved, out side, out personal, out rest));
            Assert.Equal(1, side);
            Assert.Equal(new[] { 7, 2, 40, 9 }, personal);
            Assert.Equal(battle, rest);
            Assert.True(SaveFile.Split(old, out side, out personal, out rest));
            Assert.Empty(personal);
            Assert.Equal(battle, rest);
            // Unas cifras dañadas se pierden, pero la batalla se carga.
            Assert.True(SaveFile.Split("0|7,x\n" + battle, out side, out personal, out rest));
            Assert.Empty(personal);
            Assert.False(SaveFile.Split("3|7\n" + battle, out side, out personal, out rest));
        }

        [Fact]
        public void WritingCreatesAndThenReplacesTheSaveWithoutLeavingThePendingFile()
        {
            string first = GameText(1, 30);
            string second = GameText(2, 60);
            SaveFile.Write(path, first);
            Assert.Equal(first, File.ReadAllText(path));
            SaveFile.Write(path, second);
            Assert.Equal(second, File.ReadAllText(path));
            Assert.False(File.Exists(path + SaveFile.Pending));
            Assert.Equal(second, SaveFile.Read(path, Valid));
        }

        /// <summary>
        /// Antes de P6-06 el juego borraba el principal y después renombraba el nuevo. Un cierre entre ambos pasos
        /// dejaba solo el <c>.nuevo</c>, que la carga no miraba: la batalla parecía perdida.
        /// </summary>
        [Fact]
        public void AClosedGameBetweenDeleteAndRenameIsRecoveredOnLoad()
        {
            string saved = GameText(1, 30);
            File.WriteAllText(path + SaveFile.Pending, saved);
            Assert.False(File.Exists(path));
            Assert.True(SaveFile.Exists(path));
            Assert.Equal(saved, SaveFile.Read(path, Valid));
            Assert.Equal(saved, File.ReadAllText(path));
            Assert.False(File.Exists(path + SaveFile.Pending));
        }

        [Fact]
        public void AnInvalidPendingFileIsNotRecovered()
        {
            string saved = GameText(1, 30);
            File.WriteAllText(path + SaveFile.Pending, saved.Substring(0, saved.Length / 2));
            Assert.Null(SaveFile.Read(path, Valid));
            Assert.False(File.Exists(path));
            Assert.True(File.Exists(path + SaveFile.Pending));
        }

        /// <summary>Si el cierre fue mientras se escribía el <c>.nuevo</c>, manda el principal.</summary>
        [Fact]
        public void TheMainSaveWinsOverALeftoverPendingFile()
        {
            string main = GameText(1, 30);
            SaveFile.Write(path, main);
            File.WriteAllText(path + SaveFile.Pending, "a medias");
            Assert.Equal(main, SaveFile.Read(path, Valid));
            SaveFile.Write(path, GameText(2, 30));
            Assert.False(File.Exists(path + SaveFile.Pending));
        }

        [Fact]
        public void NothingToLoad()
        {
            Assert.False(SaveFile.Exists(path));
            Assert.Null(SaveFile.Read(path, Valid));
        }
    }
}
