using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P2-07: transiciones de paso, carrera y franqueo del jugador. Entrenamiento, campo abierto en (60, 30),
    /// sin obstáculos en los metros que se recorren. Todo es determinista: no interviene el azar.
    /// </summary>
    public sealed class MovementTransitionTests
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

        /// <summary>Avanza hacia +x durante unos pasos y devuelve los metros recorridos.</summary>
        private static double Walk(Simulation sim, Soldier me, int ticks, bool run = false, bool crouch = false, bool prone = false, bool jumpFirst = false)
        {
            double sx = me.X, sy = me.Y;
            for (int i = 0; i < ticks; i++)
            {
                Intent intent = new Intent { LookX = 1.0, LookY = 0.0, MoveX = 1.0, MoveY = 0.0, Run = run, Crouch = crouch, Prone = prone, Jump = jumpFirst && i == 0 };
                sim.Submit(7, me.Id, intent);
                sim.Step();
            }
            return Math.Sqrt((me.X - sx) * (me.X - sx) + (me.Y - sy) * (me.Y - sy));
        }

        /// <summary>Ctrl izq. y Mayús mantenidos: 0,6 s por el suelo y 0,6 s saltando.</summary>
        private static (double ground, double air) CrouchHop(Simulation.CrouchJumpRule rule)
        {
            var (sim, me) = Recruit(60.0, 30.0);
            sim.CrouchJump = rule;
            // Estas medidas describen el paso instantáneo anterior al movimiento con peso.
            sim.Momentum = rule != Simulation.CrouchJumpRule.Original;
            Walk(sim, me, 20, run: true, crouch: true);
            double ground = Walk(sim, me, Simulation.JumpTicks, run: true, crouch: true);
            double air = Walk(sim, me, Simulation.JumpTicks, run: true, crouch: true, jumpFirst: true);
            Assert.False(sim.Airborne(me));
            return (ground, air);
        }

        [Fact]
        public void BeforeP207ACrouchedJumpCrossedThreeTimesTheGround()
        {
            // El problema reproducido: 0,9 m agachado por el suelo, 3,12 m en el aire.
            var (ground, air) = CrouchHop(Simulation.CrouchJumpRule.Original);
            Assert.Equal(0.9, ground, 3);
            Assert.True(air > 3.0 * ground, "aire " + air + " suelo " + ground);
        }

        [Fact]
        public void A1KeepsTheCrouchedSpeedInTheAir()
        {
            var (ground, air) = CrouchHop(Simulation.CrouchJumpRule.KeepTakeoffSpeed);
            Assert.Equal(ground, air, 3);
        }

        [Fact]
        public void A1LeavesTheStandingRunningJumpAlone()
        {
            var (sim, me) = Recruit(60.0, 30.0);
            sim.CrouchJump = Simulation.CrouchJumpRule.KeepTakeoffSpeed;
            Walk(sim, me, 20, run: true);
            double air = Walk(sim, me, Simulation.JumpTicks, run: true, jumpFirst: true);
            Assert.Equal(5.2 * Simulation.JumpTicks / Simulation.TicksPerSecond, air, 3);
        }

        [Fact]
        public void A2RefusesTheCrouchedJumpAndTheVault()
        {
            var (ground, air) = CrouchHop(Simulation.CrouchJumpRule.NoCrouchedJump);
            Assert.Equal(ground, air, 3);
            // Parapeto bajo del entrenamiento (x 30-38, y 54-56): agachado no lo cruza; de pie, sí.
            var (sim, me) = Recruit(34.0, 53.2);
            sim.CrouchJump = Simulation.CrouchJumpRule.NoCrouchedJump;
            Intent crouched = new Intent { LookX = 0.0, LookY = 1.0, MoveY = 1.0, Crouch = true, Jump = true };
            sim.Submit(7, me.Id, crouched);
            sim.Step();
            Assert.False(sim.Airborne(me));
            Assert.False(me.Vaulting);
            Intent standing = new Intent { LookX = 0.0, LookY = 1.0, MoveY = 1.0, Jump = true };
            sim.Submit(7, me.Id, standing);
            sim.Step();
            Assert.True(me.Vaulting);
        }

        [Fact]
        public void TheDefaultRuleIsTheOneNewMatchesUse()
        {
            var (sim, _) = Recruit(60.0, 30.0);
            Assert.Equal(Simulation.DefaultCrouchJump, sim.CrouchJump);
            Assert.Equal(Simulation.DefaultProneRise, sim.ProneRise);
        }

        /// <summary>1 s tumbado y después Mayús con movimiento, como hace PlayerInput: devuelve lo recorrido al levantarse y después.</summary>
        private static (double rising, double after) RiseAndRun(Simulation.ProneRiseRule rule)
        {
            var (sim, me) = Recruit(60.0, 30.0);
            sim.ProneRise = rule;
            // Aquí se mide solo la regla de levantarse; la inercia tiene sus pruebas en MovementWeightTests.
            sim.Momentum = false;
            Walk(sim, me, 20, prone: true);
            Assert.True(me.Prone);
            double rising = Walk(sim, me, Simulation.RiseTicks, run: true);
            Assert.False(me.Prone);
            double after = Walk(sim, me, 10, run: true);
            return (rising, after);
        }

        private const double ProneStep = 0.7 / Simulation.TicksPerSecond;
        private const double RunStep = 5.2 / Simulation.TicksPerSecond;

        [Fact]
        public void BeforeP207RisingFromProneRanAtFullSpeedAtOnce()
        {
            // El problema reproducido: 5,2 m/s desde el primer paso tras levantarse.
            var (rising, _) = RiseAndRun(Simulation.ProneRiseRule.Original);
            Assert.Equal(RunStep * Simulation.RiseTicks, rising, 3);
        }

        [Fact]
        public void B1CrawlsWhileGettingUpAndThenRuns()
        {
            var (rising, after) = RiseAndRun(Simulation.ProneRiseRule.Crawl);
            Assert.Equal(ProneStep * Simulation.RiseTicks, rising, 3);
            Assert.Equal(RunStep * 10, after, 3);
        }

        [Fact]
        public void B2RampsFromProneToRunningSpeed()
        {
            var (rising, after) = RiseAndRun(Simulation.ProneRiseRule.Ramp);
            // Pasos de 0,7 + 4,5·k/9 m/s, con k de 1 a 9: 1,44 m en total.
            Assert.Equal(1.44, rising, 3);
            Assert.Equal(RunStep * 10, after, 3);
        }
    }
}
