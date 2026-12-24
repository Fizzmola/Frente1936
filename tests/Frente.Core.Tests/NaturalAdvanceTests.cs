using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public class NaturalAdvanceTests
    {
        private static Simulation Start(int force)
        {
            ScenarioResult read = Scenario.Read("version 1\nname Parejas\nsize 200 100\nside 0 A\nside 1 B\nsector C 120 50 6\nsquadsize 8\nmode conquest\nminutes 10\nforce 0 " + force + " 20\nforce 1 " + force + " 20\n");
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario.Start();
        }

        [Fact]
        public void PartnersPairUpAndBelongToDifferentHalves()
        {
            Simulation sim = Start(8);
            Squad q = sim.Squads[0];
            for (int i = 0; i < q.Members.Length; i++)
            {
                Soldier mate = BotBrain.Partner(q.Members[i], q);
                Assert.NotNull(mate);
                Assert.Same(q.Members[i], BotBrain.Partner(mate, q));
                Assert.NotEqual(q.Members[i].Member % 2, mate.Member % 2);
            }
        }

        [Fact]
        public void FallenPlayerCanSkipMostOfTheWait()
        {
            Simulation sim = Start(6);
            PlayerSeat seat = new PlayerSeat(7, 0) { RespawnDelay = 100 };
            Assert.True(seat.Enter(sim));
            Assert.False(seat.Hurry(sim));
            sim.Soldiers[seat.SoldierId].PendingDamage = 1000.0;
            sim.Soldiers[seat.SoldierId].PendingFrom = 8;
            sim.Step();
            seat.Update(sim);
            Assert.Equal(-1, seat.SoldierId);
            Assert.False(seat.Hurry(sim));
            for (int i = 0; i < Simulation.TicksPerSecond; i++) sim.Step();
            Assert.True(seat.Hurry(sim));
            Assert.True(sim.Soldiers[seat.SoldierId].Alive);
        }
    }
}
