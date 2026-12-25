using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Clasificación común de los recintos de los tres tipos de edificio y auditor de mapas.</summary>
    public sealed class MapAuditTests
    {
        private const string Flat = "version 1\nname Prueba\nsize 400 100\nbase 10 390 20 60 40 80\nrelevos\nsector A 100 50 8\nsector B 200 50 8\nsector C 300 50 8\nforce 0 4 20\nforce 1 4 20\n";

        private static Scenario Load(string file)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.GetFullPath("Scenarios/" + file + ".scenario")), name => File.ReadAllText(Path.GetFullPath("Scenarios/" + name)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        private static Scenario Text(string text)
        {
            ScenarioResult read = Scenario.Read(text);
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        [Theory]
        [InlineData("pueblo_de_la_vega")]
        [InlineData("pueblo_de_la_vega_ofensiva")]
        [InlineData("aren_real")]
        [InlineData("aren_grande")]
        [InlineData("aren_grande_v2")]
        [InlineData("aren_pequeno_v2")]
        [InlineData("comarca_galeria")]
        [InlineData("pueblo_mediterraneo")]
        public void PlayableMapsHaveNoSeriousFaults(string file)
        {
            MapAudit audit = MapAudit.Run(Load(file));
            Assert.True(audit.Graves == 0, string.Join("\n", audit.Issues.Where(i => i.Grave)));
        }

        [Theory]
        [InlineData("comarca_galeria")]
        [InlineData("pueblo_de_la_vega")]
        [InlineData("aren_real")]
        public void EveryKindOfBuildingAnswersWhetherAPointIsIndoors(string file)
        {
            World world = Load(file).CreateWorld();
            int indoors = 0;
            for (int cell = 0; cell < world.Columns * world.Rows; cell++)
            {
                double x = world.CellX(cell), y = world.CellY(cell);
                Recinto r = world.RecintoAt(x, y);
                Assert.Equal(r == Recinto.Interior || r == Recinto.Macizo, world.InsideHouse(x, y));
                if (r == Recinto.Interior && world.IsFree(cell)) indoors++;
            }
            Assert.True(indoors > 20, "solo " + indoors + " casillas bajo techo");
        }

        [Fact]
        public void ACourtyardIsNeitherIndoorsNorStreet()
        {
            World world = Load("comarca_galeria").CreateWorld();
            int yards = 0;
            for (int cell = 0; cell < world.Columns * world.Rows; cell++)
            {
                double x = world.CellX(cell), y = world.CellY(cell);
                if (world.RecintoAt(x, y) != Recinto.Patio) continue;
                yards++;
                Assert.False(world.Covered(x, y));
                Assert.False(world.OpenGround(x, y));
            }
            Assert.True(yards > 0);
        }

        /// <summary>El herraje de la hoja quedaba de poste invisible en la puerta y ningún bot entraba en un pajar.</summary>
        [Fact]
        public void BotsCanEnterEveryHaybarnAndNarrowHouse()
        {
            World world = Load("comarca_galeria").CreateWorld();
            List<string> shut = new List<string>();
            foreach (Edificio e in world.Edificios.Where(e => e.Name.Contains("pajar_aragones") || e.Name.Contains("casa_estrecha_medianeras")))
            {
                bool room = false;
                for (int cell = 0; cell < world.Columns * world.Rows && !room; cell++)
                    room = world.IsFree(cell) && e.At(world.CellX(cell), world.CellY(cell)) == Recinto.Interior;
                if (!room) shut.Add(e.Name + " " + e.X0 + " " + e.Y0);
            }
            Assert.True(shut.Count == 0, string.Join("\n", shut));
        }

        [Fact]
        public void RoofsAndFloorsSurviveWritingAndReading()
        {
            Scenario first = Load("comarca_galeria"), again = Text(Scenario.Write(first));
            Assert.Equal(Scenario.Write(first), Scenario.Write(again));
            Edificio[] a = first.CreateWorld().Edificios, b = again.CreateWorld().Edificios;
            Assert.Equal(a.Select(e => e.Kind), b.Select(e => e.Kind));
            Assert.Contains(a, e => e.Floors.Length > 1);
        }

        /// <summary>Una partida anterior a la orden 'techo' no la trae: el edificio hueco cuenta como abierto, igual que entonces.</summary>
        [Fact]
        public void MapsWithoutRoofDataStillLoad()
        {
            string old = string.Join("\n", Scenario.Write(Load("comarca_galeria")).Split('\n').Where(l => !l.StartsWith("techo ")));
            Scenario s = Text(old);
            Assert.Contains(s.CreateWorld().Edificios, e => e.Kind == Recinto.Exterior);
            Assert.True(s.Start().World.Columns > 0);
        }

        [Fact]
        public void SoldiersOfComarcaStartInTheOpen()
        {
            Simulation sim = Load("comarca_galeria").Start();
            Assert.All(sim.Soldiers, s => Assert.True(sim.World.OpenGround(s.X, s.Y), "aparece en " + s.X + " " + s.Y));
        }

        [Fact]
        public void TheAuditorFindsAHouseShutByAWallAndAMissingOne()
        {
            Scenario clean = Text(Flat + "house 150 40 10 10 x0@5\n"), shut = Text(Flat + "house 150 40 10 10 x0@5\npared 148.5 42 1 6\npared 149 39 1 3\npared 149 47 1 3\n");
            Assert.Equal(0, MapAudit.Run(clean).Graves);
            Assert.Contains(MapAudit.Run(shut).Issues, i => i.Grave && (i.Check == "puerta" || i.Check == "interior"));
            Assert.NotEmpty(MapAudit.Missing(clean, Text(Flat)));
            Assert.Empty(MapAudit.Missing(clean, clean));
        }

        [Fact]
        public void TheAuditorFindsAnEnclosedField()
        {
            Assert.True(MapAudit.Run(Text(Flat + "pared 320 5 30 1\npared 320 30 30 1\npared 320 5 1 26\npared 349 5 1 26\n")).Graves > 0);
        }
    }
}
