using System;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>RX-024: tipos de casa escritos en el escenario, sin tocar código.</summary>
    public sealed class HouseTypeTests
    {
        private static Ficha Read(string line, out string error) { return Ficha.Read(line.Split(' '), out error); }

        [Fact]
        public void AHouseTypeKeepsWhatIsNotWritten()
        {
            string error;
            Ficha f = Read("ficha solana revoco paso=2 ancho=1.1 balcones=0 tono=1@0.9@0.7", out error);
            Assert.Equal("", error);
            Assert.Equal("revoco", f.Style);
            Assert.Equal(2.0, f.Spacing);
            Assert.Equal(0.0, f.Balconies);
            Assert.Equal(-1.0, f.Shutters);
            Assert.Equal(2.9, f.Floor);
            Assert.Equal(new[] { 1.0, 0.9, 0.7 }, f.Tone);
            Assert.Null(f.Trim);
        }

        [Theory]
        [InlineData("ficha solana marmol")]
        [InlineData("ficha revoco revoco")]
        [InlineData("ficha solana revoco paso=99")]
        [InlineData("ficha solana revoco altura=3")]
        [InlineData("ficha solana revoco paso")]
        [InlineData("ficha solana revoco tono=1@1")]
        [InlineData("ficha solana revoco paso=1.7 ancho=1.5")]
        [InlineData("ficha solana revoco piso=2.4 alto=1.9")]
        public void AWrongHouseTypeSaysWhy(string line)
        {
            string error;
            Assert.Null(Read(line, out error));
            Assert.NotEqual("", error);
        }

        /// <summary>La ficha solo viste: la misma planta con y sin ficha da el mismo mundo.</summary>
        [Fact]
        public void AHouseTypeDoesNotTouchTheCollision()
        {
            string folder = System.IO.Path.Combine("Scenarios", "fichas_casas.scenario");
            string text = System.IO.File.ReadAllText(folder);
            Scenario typed = Scenario.Read(text, null).Scenario;
            Assert.NotNull(typed);
            string plain = System.Text.RegularExpressions.Regex.Replace(text, @"(?m)^ficha .*$", "");
            foreach (Ficha f in typed.Fichas.Values)
                plain = System.Text.RegularExpressions.Regex.Replace(plain, @"(?m)^(casa|solar) " + f.Name + " ", "$1 " + f.Style + " ");
            Scenario bare = Scenario.Read(plain, null).Scenario;
            Assert.NotNull(bare);
            Assert.True(typed.Plantas.Count >= 3);
            Assert.All(typed.Plantas, p => Assert.NotNull(p.Ficha));
            Assert.All(bare.Plantas, p => Assert.Null(p.Ficha));
            World a = typed.CreateWorld(), b = bare.CreateWorld();
            for (double y = 0.5; y < a.Height; y += 1.0)
                for (double x = 0.5; x < a.Width; x += 1.0)
                    Assert.Equal(b.Covered(x, y), a.Covered(x, y));
            Simulation s = typed.Start(), t = bare.Start();
            for (int i = 0; i < 400; i++) { s.Step(); t.Step(); }
            Assert.Equal(t.Checksum(), s.Checksum());
        }
    }
}
