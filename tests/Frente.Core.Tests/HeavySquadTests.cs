using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>La escuadra rara de armas pesadas: un especialista y dos fusileros por bando.</summary>
    public class HeavySquadTests
    {
        private static Simulation Town(long seed, int size = 32, bool heavy = true)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario"));
            Assert.Equal("", read.Error);
            MatchConfig c = read.Scenario.Config;
            c.Seed = seed;
            c.HeavySquad = heavy;
            c.Size0 = c.Size1 = size;
            return read.Scenario.Start();
        }

        [Fact]
        public void EachSideHasOneSquadOfThreeWithoutExtraSoldiers()
        {
            Simulation sim = Town(3);
            for (int side = 0; side < 2; side++)
            {
                Assert.Equal(32, sim.Soldiers.Count(s => s.Side == side));
                Squad q = Assert.Single(sim.Squads, x => x.Side == side && x.Heavy);
                Assert.Equal(new[] { Arsenal.Heavy, 0, 0 }, q.Members.Select(m => m.Kind).ToArray());
                Assert.Equal(q.Members[0].Id, q.LeaderId);
                Assert.True(q.Members[0].Primary.Special);
                Assert.True(q.Members[0].HasSidearm);
                Assert.Equal(1, sim.Soldiers.Count(s => s.Side == side && s.Kind == Arsenal.Heavy));
                Assert.All(sim.Squads.Where(x => x.Side == side && !x.Heavy), x => Assert.InRange(x.Members.Length, 4, 8));
            }
        }

        [Theory]
        [InlineData(31, true)]
        [InlineData(32, false)]
        public void ItIsMissingInSmallBattlesAndWhereTheScenarioDoesNotAskForIt(int size, bool asked)
        {
            Assert.DoesNotContain(Town(3, size, asked).Soldiers, s => s.Kind == Arsenal.Heavy);
        }

        [Fact]
        public void TheOrderIsReadAndWritten()
        {
            Scenario one = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario") + "\npesadas\n").Scenario;
            Assert.True(one.Config.HeavySquad);
            ScenarioResult again = Scenario.Read(Scenario.Write(one));
            Assert.Equal("", again.Error);
            Assert.True(again.Scenario.Config.HeavySquad);
        }

        [Fact]
        public void SavingKeepsWhatEachWeaponIs()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/training.scenario"));
            Arsenal before = read.Scenario.Config.Arsenal, after = Scenario.Read(Scenario.Write(read.Scenario)).Scenario.Config.Arsenal;
            for (int side = 0; side < 2; side++)
                for (int kind = 0; kind < Arsenal.Classes.Length; kind++)
                {
                    Weapon a = before.Get(side, kind), b = after.Get(side, kind);
                    Assert.Equal(a.Model, b.Model);
                    Assert.Equal(a.Emplaced, b.Emplaced);
                    Assert.Equal(a.Spares, b.Spares);
                }
        }

        [Fact]
        public void AFallenSpecialistTakesThreeMinutesAndThenLeadsAgain()
        {
            Simulation sim = Town(5);
            Squad q = sim.Squads.First(x => x.Side == 0 && x.Heavy);
            Soldier boss = q.Members[0];
            boss.PendingDamage = 500.0;
            boss.PendingFrom = sim.Soldiers.First(s => s.Side == 1).Id;
            sim.Step();
            Assert.False(boss.Alive);
            Assert.NotEqual(0, boss.RespawnTick);
            Assert.InRange(boss.RespawnTick - sim.Tick, Simulation.HeavyRespawnTicks - 2, Simulation.HeavyRespawnTicks);
            for (int i = 0; i < Simulation.TicksPerSecond; i++) sim.Step();
            Assert.NotEqual(boss.Id, q.LeaderId);
            // Con el especialista otra vez en pie, el mando vuelve a él.
            boss.Alive = true;
            boss.Health = 100.0;
            q.Update(sim.World, sim.Tick);
            Assert.Equal(boss.Id, q.LeaderId);
        }

        /// <summary>
        /// Batallas sin nadie al mando: las armas pesadas de los bots se montan, disparan, y nadie las usa sin saber de un
        /// enemigo. La batalla sigue acabando sola.
        /// </summary>
        [Fact]
        public void BotsMountAndFireThemByThemselves()
        {
            int deployed = 0, fired = 0, flames = 0;
            for (long seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Town(seed);
                HashSet<int> gunners = new HashSet<int>(sim.Soldiers.Where(s => s.Kind == Arsenal.Heavy).Select(s => s.Id));
                while (!sim.Finished && sim.Tick < 12000) sim.Step();
                deployed += sim.Events.Count(e => e.Type == GameEvent.GunDeploy && gunners.Contains(e.A));
                fired += sim.Events.Count(e => (e.Type == GameEvent.Shot || e.Type == GameEvent.MortarFired) && gunners.Contains(e.A));
                flames += sim.Events.Count(e => e.Type == GameEvent.FlameShot);
            }
            Assert.True(deployed >= 3, "montajes: " + deployed);
            Assert.True(fired > 20, "disparos: " + fired + ", llamas " + flames);
        }
    }
}
