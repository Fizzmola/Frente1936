using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public sealed class ScenarioTests
    {
        private static string Text(string name)
        {
            return File.ReadAllText("Scenarios/" + name + ".scenario");
        }

        private static Scenario Load(string name, long seed)
        {
            ScenarioResult r = Scenario.Read(Text(name));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario;
        }

        private static void Run(Simulation sim, int ticks)
        {
            for (int i = 0; i < ticks && !sim.Finished; i++) sim.Step();
        }

        [Fact]
        public void FileGivesTheSameBattleAsTheBuiltInPreset()
        {
            Simulation a = Load("conquest_10", 7).Start();
            MatchConfig c = MatchConfig.Skirmish10(7);
            Simulation b = new Simulation(TestField.Create(), c, c.Conquest());
            Run(a, 3000);
            Run(b, 3000);
            Assert.Equal(b.Checksum(), a.Checksum());
        }

        [Fact]
        public void EveryShippedScenarioIsValidAndFair()
        {
            string[] names = new string[] { "conquest_10", "conquest_32", "village_32" };
            foreach (string name in names)
            {
                World w = Load(name, 1).CreateWorld();
                for (double x = 1.0; x < w.Width; x += 2.0)
                {
                    for (double y = 1.0; y < w.Height; y += 2.0) Assert.True(w.Collides(x, y) == w.Collides(w.Width - x, w.Height - y), name);
                }
            }
        }

        [Fact]
        public void ScenarioSurvivesWritingAndReading()
        {
            string once = Scenario.Write(Load("offensive_32", 3));
            ScenarioResult again = Scenario.Read(once);
            Assert.Equal("", again.Error);
            Assert.Equal(once, Scenario.Write(again.Scenario));
        }

        private static void Rejects(string text, string expected)
        {
            ScenarioResult r = Scenario.Read(text);
            Assert.True(r.Scenario == null);
            Assert.True(r.Error.Contains(expected), r.Error);
        }

        [Fact]
        public void ImpossibleScenariosAreRejectedWithTheReason()
        {
            string ok = "version 1\nname X\nsize 100 80\nsector A 50 40 10\nforce 0 5 5\nforce 1 5 5\n";
            Assert.Equal("", Scenario.Read(ok).Error);
            Rejects("", "vacío");
            Rejects("version 99\n", "version 1");
            Rejects(ok + "fly 3\n", "línea 7: orden desconocida");
            Rejects(ok + "cover 1 2 x 4\n", "línea 7");
            Rejects(ok + "minutes 0\n", "duración");
            Rejects(ok + "force 0 0 5\n", "soldados");
            Rejects(ok + "mode offensive attacker 0\n", "fase");
            Rejects(ok + "mode offensive attacker 0\nphase 10 90 Z\n", "no existe");
            Rejects(ok + "sector A 20 20 8\n", "repetido");
            Rejects(ok + "sector B 98 40 10\n", "se sale");
            Rejects(ok + "wall 30 0 4 80\n", "no hay camino desde la base 0");
        }

        private static void ResumesIdentically(string name, int ticks)
        {
            Scenario scenario = Load(name, 11);
            Simulation a = scenario.Start();
            Run(a, ticks);
            string saved = SaveGame.Save(scenario, a);
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Equal("", loaded.Error);
            Assert.Equal(a.Checksum(), loaded.Sim.Checksum());
            Assert.Equal(saved, SaveGame.Save(scenario, loaded.Sim));
            Run(a, 3000);
            Run(loaded.Sim, 3000);
            Assert.Equal(a.Tick, loaded.Sim.Tick);
            Assert.Equal(a.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void LoadedBattleContinuesExactlyLikeTheOriginal()
        {
            ResumesIdentically("conquest_10", 1);
            ResumesIdentically("conquest_10", 2345);
            ResumesIdentically("conquest_32", 3001);
            ResumesIdentically("offensive_32", 4000);
        }

        [Fact]
        public void DamagedOrForeignSavesAreRejected()
        {
            Scenario scenario = Load("conquest_10", 1);
            Simulation sim = scenario.Start();
            Run(sim, 200);
            string saved = SaveGame.Save(scenario, sim);
            Assert.True(SaveGame.Load("").Sim == null);
            Assert.True(SaveGame.Load(saved.Substring(0, 900)).Sim == null);
            Assert.Equal("el archivo está dañado", SaveGame.Load(saved.Replace(" 100 ", " 101 ").Replace(" 10 ", " 11 ")).Error);
            Assert.Equal("la batalla se guardó con otra versión del juego", SaveGame.Load(saved.Replace("BATALLA 1", "BATALLA 2")).Error);
        }

        private static void ThirtyBattles(string name, int phases)
        {
            int attackers = 0;
            int advanced = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                Simulation sim = Load(name, seed).Start();
                while (!sim.Finished && sim.Tick < 60000)
                {
                    sim.Step();
                    Assert.True(sim.Reinforcements[0] >= 0 && sim.Reinforcements[1] >= 0);
                }
                Assert.True(sim.Finished, "sin final: semilla " + seed);
                Assert.True(sim.Winner == 0 || sim.Winner == 1);
                if (sim.Winner == 0) attackers++;
                foreach (GameEvent e in sim.Events)
                {
                    if (e.Type == GameEvent.PhaseChange) advanced++;
                }
            }
            // Asimétrico, pero ningún bando debe tener la partida ganada de antemano.
            Assert.True(attackers >= 5 && attackers <= 25, name + ": gana el ataque " + attackers + " de 30");
            if (phases > 1) Assert.True(advanced > 0);
        }

        [Fact]
        public void ThirtyOffensivesFinishWithAReason()
        {
            ThirtyBattles("offensive_32", 3);
        }

        [Fact]
        public void ThirtyAssaultsFinishWithAReason()
        {
            ThirtyBattles("assault_10", 1);
        }
    }
}
