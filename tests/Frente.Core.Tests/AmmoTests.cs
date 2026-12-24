using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisión 5: munición limitada, caja del Apoyo y cargadores de los caídos.</summary>
    public sealed class AmmoTests
    {
        private static Scenario Load(string file)
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        private static void Steps(Simulation sim, int n)
        {
            for (int i = 0; i < n; i++) sim.Step();
        }

        [Fact]
        public void EveryClassStartsWithSpareMagazinesAndRiflemenCarryMost()
        {
            Simulation sim = Load("pueblo_de_la_vega.scenario").Start();
            foreach (Soldier s in sim.Soldiers)
            {
                Assert.Equal(s.Primary.Rounds * Simulation.SparesFor(s.Primary, s.Kind), s.MaxReserve);
                Assert.Equal(s.MaxReserve, s.Reserve);
            }
            for (int kind = 1; kind <= Arsenal.Officer; kind++) Assert.True(Simulation.SpareMagazines(0) > Simulation.SpareMagazines(kind));
        }

        [Fact]
        public void ReloadSpendsReserveAndStopsWhenItRunsOut()
        {
            Simulation sim = Load("training.scenario").Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Assert.True(sim.AssignController(me.Id, 7));
            me.Rounds = 0;
            me.Reserve = 3;
            sim.Submit(7, me.Id, new Intent { LookX = 1.0, Reload = true });
            Steps(sim, me.Weapon.ReloadTicks + 2);
            Assert.Equal(3, me.Rounds);
            Assert.Equal(0, me.Reserve);
            me.Rounds = 0;
            sim.Submit(7, me.Id, new Intent { LookX = 1.0, Reload = true });
            Steps(sim, 3);
            Assert.Equal(0, me.ReloadUntil);
            Assert.Equal(0, me.Rounds);
            Assert.True(me.PrimaryDry);
        }

        [Fact]
        public void SupportBoxRefillsANearbyMateOnceAndRespectsTheCooldown()
        {
            Simulation sim = Load("training.scenario").Start();
            Soldier support = sim.Soldiers.First(s => s.Side == 0 && s.Kind == Barricade.BuilderKind);
            Soldier mate = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Assert.True(sim.AssignController(support.Id, 7));
            support.X = 60.0; support.Y = 30.0;
            mate.X = 61.0; mate.Y = 30.0;
            mate.Reserve = 0;
            sim.Submit(7, support.Id, new Intent { LookX = 1.0, Supply = true });
            Steps(sim, 1);
            Assert.True(sim.AmmoBoxActive(support));
            Assert.False(sim.CanPlaceAmmo(support));
            mate.X = 61.0; mate.Y = 30.0;
            Steps(sim, Simulation.TicksPerSecond * 2);
            Assert.True(mate.Reserve > 0, "el compañero no recibió munición");
            Assert.True(sim.Metrics.Resupplies > 0);
            Assert.Contains(sim.Events, e => e.Type == GameEvent.Resupplied && e.A == mate.Id && e.B == support.Id);
        }

        [Fact]
        public void BotSupportDropsABoxWhenTwoMatesCallForAmmo()
        {
            Simulation sim = Load("pueblo_de_la_vega.scenario").Start();
            Soldier support = sim.Soldiers.First(s => s.Side == 0 && s.Kind == Barricade.BuilderKind);
            Soldier[] mates = sim.Soldiers.Where(s => s.Side == 0 && s.SquadIndex == support.SquadIndex && s != support).Take(2).ToArray();
            foreach (Soldier m in mates)
            {
                m.Reserve = 0;
                m.X = support.X;
                m.Y = support.Y + (m == mates[0] ? 1.0 : -1.0);
            }
            for (int i = 0; i < 4 * Simulation.TicksPerSecond && sim.Metrics.AmmoBoxes == 0; i++)
            {
                sim.Step();
                foreach (Soldier m in mates) m.Reserve = 0;
            }
            Assert.True(sim.Metrics.AmmoBoxes > 0, "el Apoyo no dejó caja");
        }

        [Fact]
        public void FallenSoldierGivesOneMagazineOnlyOnce()
        {
            Simulation sim = Load("training.scenario").Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Soldier fallen = sim.Soldiers.First(s => s.Side == 0 && s != me && s.Kind == 0);
            Assert.True(sim.AssignController(me.Id, 7));
            fallen.Alive = false;
            fallen.Deaths = 1;
            fallen.X = 60.0; fallen.Y = 30.0;
            me.X = 60.5; me.Y = 30.0;
            me.Reserve = 0;
            Steps(sim, Simulation.TicksPerSecond + 1);
            Assert.Equal(me.Primary.Rounds, me.Reserve);
            me.Reserve = 0;
            Steps(sim, Simulation.TicksPerSecond + 1);
            Assert.Equal(0, me.Reserve);
        }

        [Fact]
        public void ReserveAndAmmoBoxSurviveSavingAndLoading()
        {
            Scenario battle = Load("pueblo_de_la_vega.scenario");
            Simulation sim = battle.Start();
            Steps(sim, 40);
            Soldier s = sim.Soldiers[3];
            s.Reserve = 7;
            s.AmmoCharges = 5;
            s.AmmoUntil = sim.Tick + 100;
            LoadResult loaded = SaveGame.Load(SaveGame.Save(battle, sim));
            Assert.Equal("", loaded.Error);
            Soldier again = loaded.Sim.Soldiers[3];
            Assert.Equal(7, again.Reserve);
            Assert.Equal(5, again.AmmoCharges);
            Assert.Equal(s.AmmoUntil, again.AmmoUntil);
            Assert.Equal(s.MaxReserve, again.MaxReserve);
        }
    }
}
