using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisión jugable del Pueblo: plazas de especialista y mira en tercera persona.</summary>
    public sealed class ClassAndAimTests
    {
        private static Scenario Load(string file)
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        [Theory]
        [InlineData(Arsenal.Engineer)]
        [InlineData(Arsenal.Sniper)]
        [InlineData(Arsenal.Assault)]
        [InlineData(Arsenal.Medic)]
        public void RequestedSpecialistWinsOverStayingInTheSameSquad(int kind)
        {
            Simulation sim = Load("pueblo_de_la_vega.scenario").Start();
            // El jugador venía de la escuadra 1, que no tiene ese especialista en todas las variantes.
            PlayerSeat seat = new PlayerSeat(7, 0) { WantedSquad = 0, WantedKind = kind, WantedLeader = false, ClassFirst = true };
            Assert.True(seat.Enter(sim));
            Assert.Equal(kind, sim.Soldiers[seat.SoldierId].Kind);
        }

        [Fact]
        public void RiflemanRequestStaysInTheChosenSquad()
        {
            Simulation sim = Load("pueblo_de_la_vega.scenario").Start();
            PlayerSeat seat = new PlayerSeat(7, 0) { WantedSquad = 2, WantedKind = 0, WantedLeader = false, ClassFirst = true };
            Assert.True(seat.Enter(sim));
            Soldier me = sim.Soldiers[seat.SoldierId];
            Assert.Equal(0, me.Kind);
            Assert.Equal(2, me.SquadIndex);
        }

        [Fact]
        public void TrainingOffersEverySeatAndTheEngineerWorks()
        {
            Scenario scenario = Load("training.scenario");
            Simulation sim = scenario.Start();
            int[] kinds = sim.Soldiers.Where(s => s.Side == 0).Select(s => s.Kind).Distinct().OrderBy(k => k).ToArray();
            Assert.Equal(Enumerable.Range(0, Arsenal.Classes.Length).ToArray(), kinds);
            Assert.Equal(5, sim.Soldiers.Count(s => s.Side == 0 && s.Kind == 0));
            Assert.NotEmpty(sim.World.Barricades);
        }

        [Fact]
        public void ThirdPersonAimConvergesOnTheEnemyUnderTheCrosshair()
        {
            Simulation sim = Load("training.scenario").Start();
            Soldier shooter = sim.Soldiers.First(s => s.Side == 0);
            Soldier target = sim.Soldiers.First(s => s.Side == 1);
            foreach (Soldier other in sim.Soldiers.Where(s => s.Side == 1 && s != target))
            {
                other.X = 250.0;
                other.Y = 5.0;
            }
            shooter.X = 100.0;
            shooter.Y = 60.0;
            // Cámara al hombro: 0,55 m a la derecha y 3,2 m detrás, mirando al norte (y decrece).
            double cameraX = 100.55, cameraY = 63.2;
            target.X = 100.55;
            target.Y = 43.2;
            // Sin converger, la recta del cañón pasa a 0,55 m del blanco: más que su anchura.
            Assert.True(Math.Abs(target.X - shooter.X) > 0.38);
            Assert.True(sim.ConvergeAim(shooter, cameraX, cameraY, 0.0, -1.0, out double ax, out double ay));
            double dx = target.X - shooter.X, dy = target.Y - shooter.Y;
            double across = Math.Abs(dx * ay - dy * ax);
            Assert.True(across < 0.05, "la recta del cañón pasa a " + across + " m del blanco");
        }

        [Fact]
        public void ThirdPersonAimWithNothingUnderTheCrosshairStillConverges()
        {
            Simulation sim = Load("training.scenario").Start();
            Soldier shooter = sim.Soldiers.First(s => s.Side == 0);
            foreach (Soldier other in sim.Soldiers.Where(s => s.Side == 1))
            {
                other.X = 250.0;
                other.Y = 5.0;
            }
            shooter.X = 100.0;
            shooter.Y = 60.0;
            Assert.True(sim.ConvergeAim(shooter, 100.55, 63.2, 0.0, -1.0, out double ax, out double ay));
            Assert.True(ax > 0.0 && ay < -0.99);
        }
    }
}
