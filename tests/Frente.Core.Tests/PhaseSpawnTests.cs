using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>P1 · Era: en la primera fase de la Ofensiva de la Vega, el ataque aparece en un punto propio.</summary>
    public sealed class PhaseSpawnTests
    {
        private static Scenario Load(string file)
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        private static string Text(string file)
        {
            return File.ReadAllText("Scenarios/" + file);
        }

        private static ScenarioResult Read(string text)
        {
            return Scenario.Read(text, relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
        }

        [Fact]
        public void TheOffensiveAttackStartsGroupedAtItsPhaseOnePointAndConquestKeepsItsLine()
        {
            Simulation off = Load("pueblo_de_la_vega_ofensiva.scenario").Start();
            Phase first = off.Offensive.Phases[0];
            Assert.Equal(8.0, first.SpawnX[0]);
            Assert.Equal(118.0, first.SpawnY[0]);
            Assert.True(double.IsNaN(first.SpawnX[1]));
            Assert.All(off.Offensive.Phases.Skip(1), p => Assert.True(double.IsNaN(p.SpawnX[0])));
            foreach (Soldier s in off.Soldiers.Where(s => s.Side == 0))
            {
                double d = Math.Sqrt((s.X - 8.0) * (s.X - 8.0) + (s.Y - 118.0) * (s.Y - 118.0));
                Assert.True(d < 14.0, "soldado " + s.Id + " a " + d.ToString("0.0") + " m del punto");
            }
            // La Conquista del mismo pueblo sigue repartiendo al ataque por toda su línea de base.
            Simulation conquest = Load("pueblo_de_la_vega.scenario").Start();
            Soldier[] line = conquest.Soldiers.Where(s => s.Side == 0).ToArray();
            Assert.True(line.Max(s => s.Y) - line.Min(s => s.Y) > 80.0);
            Assert.All(line, s => Assert.InRange(s.X, 8.0, 16.0));
        }

        [Fact]
        public void BothSidesContestTheEraBeforeItFalls()
        {
            Scenario scenario = Load("pueblo_de_la_vega_ofensiva.scenario");
            scenario.Config.Seed = 57;
            Simulation sim = scenario.Start();
            Sector era = sim.World.Sectors[sim.Offensive.Phases[0].Sectors[0]];
            // Disputa: los dos bandos a menos de 15 m del borde de la Era a la vez. Dentro del círculo coinciden poco:
            // el tiroteo se decide en el borde y el ataque entra cuando la defensa ha caído o se ha retirado.
            double reach = era.Radius + 15.0;
            int defenders = 0, contested = 0;
            while (sim.Offensive.Current == 0 && sim.Tick < 6 * 60 * Simulation.TicksPerSecond)
            {
                sim.Step();
                int inside1 = sim.Soldiers.Count(s => s.Alive && s.Side == 1 && era.Contains(s.X, s.Y));
                bool near0 = sim.Soldiers.Any(s => s.Alive && s.Side == 0 && Near(s, era, reach));
                bool near1 = sim.Soldiers.Any(s => s.Alive && s.Side == 1 && Near(s, era, reach));
                defenders = Math.Max(defenders, inside1);
                if (near0 && near1) contested++;
            }
            Assert.True(defenders >= 3, "defensores dentro de la Era como máximo: " + defenders);
            Assert.True(contested >= 10 * Simulation.TicksPerSecond, "segundos con los dos bandos junto a la Era: " + contested / Simulation.TicksPerSecond);
            Assert.Equal(1, sim.Offensive.Current);
        }

        private static bool Near(Soldier s, Sector era, double reach)
        {
            double dx = s.X - era.X, dy = s.Y - era.Y;
            return dx * dx + dy * dy <= reach * reach;
        }

        [Fact]
        public void LaterPhasesSpawnOnTheirBaseLine()
        {
            Simulation sim = Load("pueblo_de_la_vega_ofensiva.scenario").Start();
            sim.Offensive.Current = 1;
            sim.World.BaseX[0] = sim.Offensive.Phases[1].Base0;
            Soldier s = sim.Soldiers.First(x => x.Side == 0);
            sim.Spawn(s);
            Assert.InRange(s.X, sim.Offensive.Phases[1].Base0 - 6.0, sim.Offensive.Phases[1].Base0 + 6.0);
        }

        [Fact]
        public void PhaseSpawnIsWrittenWithTheScenarioAndBadValuesAreRejected()
        {
            string once = Scenario.Write(Load("pueblo_de_la_vega_ofensiva.scenario"));
            Assert.Contains("phasespawn 1 0 8 118\n", once);
            ScenarioResult again = Read(once);
            Assert.Equal("", again.Error);
            Assert.Equal(once, Scenario.Write(again.Scenario));
            string text = Text("pueblo_de_la_vega_ofensiva.scenario");
            Assert.Contains("phasespawn: no existe la fase 4", Read(text + "\nphasespawn 4 0 8 118\n").Error);
            Assert.Contains("se sale del mapa", Read(text + "\nphasespawn 1 0 8 300\n").Error);
            Assert.Contains("se esperaba: phasespawn", Read(text + "\nphasespawn 1 2 8 118\n").Error);
        }
    }
}
