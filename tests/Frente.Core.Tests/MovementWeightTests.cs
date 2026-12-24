using System;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public class MovementWeightTests
    {
        private static Scenario scenario;

        private static Simulation Field(string extra, out Soldier me, double x = 20, double y = 30)
        {
            Simulation sim = Start("version 1\nname Paso\nsize 100 60\nside 0 A\nside 1 B\nsector C 50 30 6\n" + extra + "mode conquest\nminutes 10\nforce 0 1 5\nforce 1 1 5\n");
            me = sim.Soldiers[0];
            me.ControllerId = 1;
            me.X = x; me.Y = y; me.LookX = 1.0; me.LookY = 0.0;
            sim.Soldiers[1].X = 95; sim.Soldiers[1].Y = 55;
            sim.Soldiers[1].ControllerId = 2;
            return sim;
        }

        private static Simulation Start(string text)
        {
            ScenarioResult read = Scenario.Read(text);
            Assert.True(read.Scenario != null, read.Error);
            scenario = read.Scenario;
            scenario.Config.Seed = 5;
            return scenario.Start();
        }

        private static void Go(Simulation sim, Soldier s, int ticks, double mx, bool run = false, bool crouch = false)
        {
            for (int i = 0; i < ticks; i++)
            {
                s.Intent.MoveX = mx; s.Intent.MoveY = 0; s.Intent.LookX = 1.0; s.Intent.LookY = 0.0;
                s.Intent.Run = run; s.Intent.Crouch = crouch;
                sim.Step();
            }
        }

        [Fact]
        public void StartsAndStopsWithWeight()
        {
            Soldier me;
            Simulation sim = Field("", out me);
            Go(sim, me, 1, 1, true);
            Assert.InRange(me.Speed, 0.3, 1.5);
            Go(sim, me, 12, 1, true);
            Assert.InRange(me.Speed, 5.0, 5.3);
            Go(sim, me, 1, 0);
            Assert.True(me.Speed > 2.0);
            Go(sim, me, 8, 0);
            Assert.True(me.Speed < 0.01);
        }

        [Fact]
        public void DoesNotSprintBackwards()
        {
            Soldier me;
            Simulation sim = Field("", out me);
            Go(sim, me, 15, -1, true);
            Assert.InRange(me.Speed, 2.0, Simulation.BackWalk + 0.05);
        }

        [Fact]
        public void SlidesFromASprintOnlyOnce()
        {
            Soldier me;
            Simulation sim = Field("", out me);
            Go(sim, me, 12, 1, true);
            Go(sim, me, 1, 1, true, true);
            Assert.True(sim.Sliding(me));
            Assert.True(me.Crouched);
            double from = me.X;
            Go(sim, me, Simulation.SlideTicks - 1, 1, true, true);
            Assert.InRange(me.X - from, 2.0, 4.5);
            Go(sim, me, 2, 1, true, true);
            Assert.False(sim.Sliding(me));
            Assert.True(me.Speed < 2.3);
        }

        [Fact]
        public void ClimbsAGardenWallButNotAHouse()
        {
            Soldier me;
            Simulation sim = Field("tapia 2 25 10 25 50\n", out me, 24.0);
            me.Intent.Jump = true;
            Go(sim, me, Simulation.ClimbTicks + 2, 1);
            Assert.True(me.X > 25.4, "x=" + me.X);
            sim = Field("tapia 3 25 10 25 50\n", out me, 24.0);
            me.Intent.Jump = true;
            Go(sim, me, Simulation.ClimbTicks + 2, 1);
            Assert.True(me.X < 25.0);
        }

        [Fact]
        public void AWallLeavesNoSpeedStored()
        {
            Soldier me;
            Simulation sim = Field("tapia 3 25 10 25 50\n", out me, 22.0);
            Go(sim, me, 30, 1, true);
            Assert.True(Math.Abs(me.VelX) < 0.8);
            Assert.True(me.X < 25.0);
        }

        [Fact]
        public void SavingInTheMiddleOfAClimbGivesTheSameResult()
        {
            Soldier me;
            Simulation sim = Field("tapia 2 25 10 25 50\n", out me, 24.0);
            me.Intent.Jump = true;
            Go(sim, me, 10, 1);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Simulation other = loaded.Sim;
            Go(sim, me, 20, 1);
            Go(other, other.Soldiers[0], 20, 1);
            Assert.Equal(me.X, other.Soldiers[0].X, 9);
        }
    }
}
