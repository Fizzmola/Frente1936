using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>P1 · Era: dos escuadras de la defensa empiezan junto a la Era, fuera de la vista del ataque.</summary>
    public sealed class GarrisonTests
    {
        private static Scenario Load(string file)
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        [Fact]
        public void TheVegaGarrisonStartsNextToTheEraUnseenAndOutOfHouses()
        {
            Scenario off = Load("pueblo_de_la_vega_ofensiva.scenario");
            Assert.Equal(2, off.Config.Garrison);
            Simulation sim = off.Start();
            Sector era = sim.World.Sectors[sim.Offensive.Phases[0].Sectors[0]];
            Soldier[] garrison = sim.Soldiers.Where(s => s.Side == 1 && s.SquadIndex < 2).ToArray();
            // Dos de las cuatro escuadras corrientes (29 soldados, más los tres de armas pesadas): 8 y 7.
            Assert.Equal(15, garrison.Length);
            foreach (Soldier d in garrison)
            {
                double dx = d.X - era.X, dy = d.Y - era.Y;
                double gap = System.Math.Sqrt(dx * dx + dy * dy) - era.Radius;
                Assert.InRange(gap, 0.0, Simulation.GarrisonGap + Simulation.GarrisonSearch + 10.0);
                Assert.True(d.X > era.X, "la guarnición queda del lado de la defensa");
                Assert.False(sim.World.Collides(d.X, d.Y));
                Assert.False(sim.World.InsideHouse(d.X, d.Y));
            }
            // El resto de la defensa sigue en su línea.
            Assert.All(sim.Soldiers.Where(s => s.Side == 1 && s.SquadIndex >= 2), s => Assert.True(s.X > 150.0));
        }

        [Fact]
        public void TheGarrisonGetsThereFirstAndTheFirstShotComesBeforeTheAttackEnters()
        {
            Simulation sim = Load("pueblo_de_la_vega_ofensiva.scenario").Start();
            Sector era = sim.World.Sectors[sim.Offensive.Phases[0].Sectors[0]];
            int shot = -1, entry = -1;
            while ((shot < 0 || entry < 0) && sim.Tick < 60 * Simulation.TicksPerSecond)
            {
                sim.Step();
                if (shot < 0 && sim.Metrics.Shots > 0) shot = sim.Tick;
                if (entry < 0 && sim.Soldiers.Any(s => s.Alive && s.Side == 0 && era.Contains(s.X, s.Y))) entry = sim.Tick;
            }
            Assert.True(shot >= 0 && entry >= 0, "disparo " + shot + " entrada " + entry);
            Assert.True(shot < entry, "primer disparo en " + shot + ", entrada del ataque en " + entry);
        }

        [Fact]
        public void GarrisonIsWrittenWithTheScenarioAndZeroKeepsTheOldStart()
        {
            Scenario off = Load("pueblo_de_la_vega_ofensiva.scenario");
            ScenarioResult again = Scenario.Read(Scenario.Write(off));
            Assert.Equal("", again.Error);
            Assert.Equal(2, again.Scenario.Config.Garrison);
            off.Config.Garrison = 0;
            Simulation sim = off.Start();
            Assert.All(sim.Soldiers.Where(s => s.Side == 1), s => Assert.True(s.X > 150.0));
            Assert.Contains("garrison escuadras", Scenario.Read(File.ReadAllText("Scenarios/pueblo_de_la_vega_ofensiva.scenario").Replace("garrison 2", "garrison 9"),
                relative => File.ReadAllText(Path.Combine("Scenarios", relative))).Error);
        }
    }
}
