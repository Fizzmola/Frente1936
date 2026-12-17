using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Salto y franqueo con Espacio: una pulsación, solo obstáculos bajos, nunca a través de muros.</summary>
    public sealed class JumpTests
    {
        private static (Simulation sim, Soldier me) Recruit(double x, double y)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/training.scenario"));
            Assert.Equal("", read.Error);
            Simulation sim = read.Scenario.Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0);
            Assert.True(sim.AssignController(me.Id, 7));
            me.X = x;
            me.Y = y;
            return (sim, me);
        }

        private static void Press(Simulation sim, Soldier me, double moveX, double moveY, bool jump)
        {
            Intent intent = new Intent { LookX = 0.0, LookY = 1.0, MoveX = moveX, MoveY = moveY, Jump = jump };
            sim.Submit(7, me.Id, intent);
            sim.Step();
        }

        [Fact]
        public void VaultsALowParapetAndLandsOnTheOtherSide()
        {
            // Parapeto bajo del entrenamiento: x 30-38, y 54-56.
            var (sim, me) = Recruit(34.0, 53.2);
            Press(sim, me, 0.0, 1.0, true);
            Assert.True(me.Vaulting);
            for (int i = 0; i < Simulation.JumpTicks + 2; i++) Press(sim, me, 0.0, 0.0, false);
            Assert.True(me.Y > 56.0, "aterriza en y = " + me.Y);
            Assert.False(sim.Collides(me.X, me.Y));
            Assert.False(sim.Airborne(me));
        }

        [Fact]
        public void TallWallIsNotVaultedButTheSoldierStillJumps()
        {
            // Muro alto: x 16-22, y 10-16. Delante, desde el norte.
            var (sim, me) = Recruit(19.0, 8.6);
            Press(sim, me, 0.0, 1.0, true);
            Assert.False(me.Vaulting);
            Assert.True(sim.Airborne(me));
            Assert.True(sim.JumpHeight(me, 0.5) > 0.0);
            for (int i = 0; i < Simulation.JumpTicks + 2; i++) Press(sim, me, 0.0, 1.0, false);
            Assert.True(me.Y < 10.0, "no atraviesa el muro: y = " + me.Y);
        }

        [Fact]
        public void HoldingTheKeyGivesOneJumpAndProneCannotJump()
        {
            var (sim, me) = Recruit(60.0, 30.0);
            Press(sim, me, 0.0, 0.0, true);
            int first = me.JumpTick;
            // El núcleo recibe pulsaciones: repetirlas en el aire no encadena saltos.
            for (int i = 0; i < 5; i++) Press(sim, me, 0.0, 0.0, true);
            Assert.Equal(first, me.JumpTick);
            for (int i = 0; i < Simulation.JumpTicks; i++) Press(sim, me, 0.0, 0.0, false);
            Intent prone = new Intent { LookX = 0.0, LookY = 1.0, Prone = true, Crouch = true };
            sim.Submit(7, me.Id, prone);
            sim.Step();
            Assert.True(me.Prone);
            prone.Jump = true;
            sim.Submit(7, me.Id, prone);
            sim.Step();
            Assert.False(sim.Airborne(me));
        }
    }
}
