using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Errores de armas y movimiento de la revisión de diciembre de 2026.</summary>
    public class HandlingFixesTests
    {
        private const int Me = 7;

        private static (Simulation sim, Soldier me) Camp(int kind = 0, string weapon = null)
        {
            Simulation sim = Scenario.Read(File.ReadAllText("Scenarios/training.scenario")).Scenario.Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Kind == kind);
            Assert.True(sim.AssignController(me.Id, Me));
            if (weapon != null)
            {
                int v = Enumerable.Range(0, sim.Arsenal.LongCount(0, kind)).First(i => sim.Arsenal.Long(0, kind, i).Name == weapon);
                Assert.Equal("", sim.ChooseWeapon(Me, me.Id, v));
            }
            foreach (Soldier s in sim.Soldiers) if (s != me) { s.X = 4.0; s.Y = 4.0; }
            me.X = 60.0;
            me.Y = 30.0;
            return (sim, me);
        }

        private static void Do(Simulation sim, Soldier me, int ticks, Intent intent)
        {
            for (int i = 0; i < ticks; i++)
            {
                sim.Submit(Me, me.Id, intent);
                sim.Step();
            }
        }

        private static int Shots(Simulation sim, Soldier me) { return sim.Events.Count(e => e.Type == GameEvent.Shot && e.A == me.Id); }

        [Theory]
        [InlineData(1.0, 0.0, true)]
        [InlineData(1.0, 1.0, true)]
        [InlineData(0.0, 1.0, false)]
        [InlineData(-1.0, 0.0, false)]
        public void SprintingOnlyWorksForward(double moveX, double moveY, bool sprints)
        {
            var (sim, me) = Camp();
            Do(sim, me, 20, new Intent { LookX = 1.0, MoveX = moveX, MoveY = moveY, Run = true });
            Assert.Equal(sprints, me.Running);
            Assert.Equal(sprints, me.Speed > 4.0);
        }

        [Fact]
        public void FiringCutsTheSprintAndTheWeaponMustComeUpFirst()
        {
            var (sim, me) = Camp();
            Do(sim, me, 20, new Intent { LookX = 1.0, MoveX = 1.0, Run = true });
            Do(sim, me, 2, new Intent { LookX = 1.0, MoveX = 1.0, Run = true, Fire = true });
            Assert.False(me.Running);
            Assert.Equal(0, Shots(sim, me));
            Do(sim, me, Simulation.RaiseTicks, new Intent { LookX = 1.0, MoveX = 1.0, Run = true, Fire = true });
            Assert.Equal(1, Shots(sim, me));
        }

        [Fact]
        public void NobodyLiesDownInTheAir()
        {
            var (sim, me) = Camp();
            Do(sim, me, 1, new Intent { LookX = 1.0, Jump = true });
            Do(sim, me, 3, new Intent { LookX = 1.0, Prone = true });
            Assert.True(sim.Airborne(me));
            Assert.False(me.Prone);
            Do(sim, me, 30, new Intent { LookX = 1.0, Prone = true });
            Assert.True(me.Prone);
        }

        [Fact]
        public void TheGrenadeLeavesAfterTheGestureAndHoldsFire()
        {
            var (sim, me) = Camp();
            Do(sim, me, 1, new Intent { LookX = 1.0, Throw = true, ThrowDistance = 20.0 });
            Assert.Empty(sim.Grenades);
            Do(sim, me, Simulation.WindupTicks + 2, new Intent { LookX = 1.0, Fire = true });
            Assert.Single(sim.Grenades);
            Assert.Equal(80.0, sim.Grenades[0].X, 3);
            Assert.Equal(0, Shots(sim, me));
            Do(sim, me, Simulation.ThrowRecoverTicks, new Intent { LookX = 1.0, Fire = true });
            Assert.Equal(1, Shots(sim, me));
        }

        [Fact]
        public void DyingInTheMiddleOfTheGestureThrowsNothing()
        {
            var (sim, me) = Camp();
            Do(sim, me, 1, new Intent { LookX = 1.0, Throw = true, ThrowDistance = 20.0 });
            me.PendingDamage = 500.0;
            me.PendingFrom = sim.Soldiers.First(s => s.Side == 1).Id;
            Do(sim, me, 20, new Intent { LookX = 1.0 });
            Assert.Empty(sim.Grenades);
        }

        [Theory]
        [InlineData(1, "Fusil ametrallador", 500)]
        [InlineData(Arsenal.Assault, "Subfusil", 550)]
        [InlineData(Arsenal.Assault, "Subfusil tubular", 650)]
        [InlineData(Arsenal.Assault, "Subfusil de tambor", 700)]
        public void TheRealCadenceMatchesTheTable(int kind, string weapon, double rpm)
        {
            var (sim, me) = Camp(kind, weapon);
            int first = -1, last = -1, n = 0;
            for (int i = 0; i < 400; i++)
            {
                me.Rounds = 10;
                int before = me.LastShotTick;
                Do(sim, me, 1, new Intent { LookX = 1.0, Fire = true });
                if (me.LastShotTick == before) continue;
                if (first < 0) first = me.LastShotTick;
                last = me.LastShotTick;
                n++;
            }
            double real = (n - 1) * 60.0 * Simulation.TicksPerSecond / (last - first);
            Assert.InRange(real, rpm * 0.985, rpm * 1.015);
        }

        [Theory]
        [InlineData(Arsenal.Sniper, "Fusil antitanque", 16)]
        [InlineData(Arsenal.Assault, "Escopeta recortada", 26)]
        [InlineData(Arsenal.Engineer, "Escopeta de dos cañones", 26)]
        public void OneAndTwoShotWeaponsCarryEnough(int kind, string weapon, int total)
        {
            var (_, me) = Camp(kind, weapon);
            Assert.Equal(total, me.Rounds + me.Reserve);
            Assert.True(Simulation.RefillOf(me.Primary) >= 4);
        }

        [Fact]
        public void AJumpRaisesTheEyesAndTheBody()
        {
            var (sim, me) = Camp();
            double eyes = sim.Eyes(me), feet = sim.Feet(me);
            Do(sim, me, 1, new Intent { LookX = 1.0, Jump = true });
            Do(sim, me, 4, new Intent { LookX = 1.0 });
            Assert.True(sim.Feet(me) > feet + 0.2, "pies a " + (sim.Feet(me) - feet));
            Assert.Equal(sim.Feet(me) - feet, sim.Eyes(me) - eyes, 6);
        }

        [Fact]
        public void AimingWaitsForTheWeaponToBeDrawn()
        {
            var (sim, me) = Camp(Arsenal.Officer);
            Do(sim, me, 1, new Intent { LookX = 1.0, SwitchWeapon = true });
            Do(sim, me, 3, new Intent { LookX = 1.0, Aim = true });
            double early = me.Steady;
            Do(sim, me, 40, new Intent { LookX = 1.0, Aim = true });
            Assert.True(me.Steady > early);
        }

        [Fact]
        public void NobodyBoardsATruckWithTheGunMounted()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/training.scenario") + "\ntruck 64 30 0 0\n");
            Assert.Equal("", read.Error);
            Simulation sim = read.Scenario.Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Kind == Arsenal.Heavy);
            Assert.True(sim.AssignController(me.Id, Me));
            Vehicle v = sim.World.Vehicles[0];
            me.X = v.X;
            me.Y = v.Y + 2.4;
            Assert.NotNull(sim.MountableBy(me));
            me.Deployed = true;
            Assert.Null(sim.MountableBy(me));
        }
    }
}
