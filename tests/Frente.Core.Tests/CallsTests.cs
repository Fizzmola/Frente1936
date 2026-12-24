using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public class CallsTests
    {
        private static Scenario scenario;

        private static Simulation Start(string extra, int force = 1)
        {
            ScenarioResult read = Scenario.Read("version 1\nname Apoyos\nsize 260 100\nside 0 A\nside 1 B\nsector C 130 50 6\nsquadsize 8\nsquad officer support rifle rifle rifle rifle medic assault\n" + extra
                + "fieldkits\nmode conquest\nminutes 10\nforce 0 " + force + " 40\nforce 1 " + force + " 40\n");
            Assert.True(read.Scenario != null, read.Error);
            scenario = read.Scenario;
            scenario.Config.Seed = 5;
            return scenario.Start();
        }

        private static Simulation Face(string extra, double gap, out Soldier me, out Soldier enemy)
        {
            Simulation sim = Start(extra);
            me = sim.Soldiers.First(s => s.Side == 0);
            enemy = sim.Soldiers.First(s => s.Side == 1);
            enemy.ControllerId = 2;
            me.ControllerId = 1;
            me.X = 60; me.Y = 50; me.LookX = 1; me.LookY = 0;
            enemy.X = 60 + gap; enemy.Y = 50;
            me.Intent.LookX = 1; me.Intent.LookY = 0;
            return sim;
        }

        private static bool Sees(Simulation sim, Soldier me, Soldier enemy, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step();
                if (me.Knowledge.Visible[enemy.Id]) return true;
            }
            return false;
        }

        [Fact]
        public void FogShortensSightAndAFlareGivesItBack()
        {
            Soldier me, enemy;
            Assert.True(Sees(Face("", 50, out me, out enemy), me, enemy, 200));
            Assert.False(Sees(Face("tiempo 4\n", 50, out me, out enemy), me, enemy, 200));
            Simulation night = Face("tiempo 4\napoyos\n", 50, out me, out enemy);
            me.Intent.Call = Simulation.CallFlare;
            me.Intent.CallX = enemy.X;
            me.Intent.CallY = enemy.Y;
            Assert.True(Sees(night, me, enemy, 300));
        }

        [Fact]
        public void SmokeHidesAndThenClears()
        {
            Soldier me, enemy;
            Simulation sim = Face("apoyos\n", 50, out me, out enemy);
            sim.Smokes.Add(new SmokeCloud { X = 85, Y = 50, From = -SmokeCloud.GrowTicks });
            Assert.False(Sees(sim, me, enemy, 300));
            Assert.True(Sees(sim, me, enemy, SmokeCloud.LastTicks));
            for (int i = 0; i < SmokeCloud.GrowTicks + 5; i++) sim.Step();
            Assert.Empty(sim.Smokes);
        }

        [Fact]
        public void MortarHitsWhereAskedAndHasToWait()
        {
            Soldier me, enemy;
            Simulation sim = Face("apoyos\n", 90, out me, out enemy);
            Assert.Equal("demasiado cerca", sim.CallProblem(me, Simulation.CallMortar, 70, 50));
            me.Intent.Call = Simulation.CallMortar;
            me.Intent.CallX = enemy.X;
            me.Intent.CallY = enemy.Y;
            sim.Step();
            Assert.True(sim.CallLeft(0, Simulation.CallMortar) > 60);
            Assert.Equal(0, sim.CallLeft(1, Simulation.CallMortar));
            Assert.Equal(6, sim.Grenades.Count);
            for (int i = 0; i < 300; i++) sim.Step();
            Assert.Equal(6, sim.Events.Count(e => e.Type == GameEvent.Explosion));
            Assert.All(sim.Events.Where(e => e.Type == GameEvent.Explosion), e => Assert.True((e.X - 150) * (e.X - 150) + (e.Y - 50) * (e.Y - 50) < 100));
        }

        [Fact]
        public void SavedHalfwayWithSmokeAndCallsContinuesTheSame()
        {
            Simulation sim = Start("apoyos\ntiempo 1\n", 16);
            sim.Smokes.Add(new SmokeCloud { X = 130, Y = 50, From = 0 });
            for (int i = 0; i < 500; i++) sim.Step();
            string saved = SaveGame.Save(scenario, sim);
            Simulation other = SaveGame.Load(saved).Sim;
            Assert.NotNull(other);
            Assert.Equal(1, other.Config.Weather);
            for (int i = 0; i < 600; i++) { sim.Step(); other.Step(); }
            Assert.Equal(sim.Checksum(), other.Checksum());
        }
    }
}
