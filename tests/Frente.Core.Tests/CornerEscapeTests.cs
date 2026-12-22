using System;
using System.IO;
using Frente.Core;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P5-14: en La Vega · Conquista, semilla 59, el bot 33 se queda 106 s quieto en (125,0, 132,7), pegado al extremo
    /// del murete bajo [122–125, 132–132,3], y el 57 vuelve a quedarse en el mismo punto 66 s. Su casilla está marcada
    /// como ocupada; la libre más cercana está justo al norte, al otro lado de la esquina, y el paso recto hacia ella
    /// choca. Sin componente lateral, el movimiento no se desliza y el bot empuja contra el murete sin fin.
    /// </summary>
    public sealed class CornerEscapeTests
    {
        private readonly ITestOutputHelper output;

        public CornerEscapeTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private static Simulation Vega(long seed)
        {
            string folder = Path.GetFullPath("Scenarios");
            ScenarioResult r = Scenario.Read(File.ReadAllText(Path.Combine(folder, "pueblo_de_la_vega.scenario")), rel => File.ReadAllText(Path.Combine(folder, rel)));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario.Start();
        }

        /// <summary>
        /// Lleva a un soldado con la misma rutina de viaje que usa la IA (<see cref="BotBrain.TravelTo"/>) desde el punto
        /// exacto del atasco hacia la Plaza, que era su destino. Sin control de la IA, para que solo cuente el viaje.
        /// </summary>
        private double Escape(double x, double y, double goalX, double goalY)
        {
            Simulation sim = Vega(59);
            Soldier s = null;
            foreach (Soldier c in sim.Soldiers)
            {
                if (c.Alive && c.Riding < 0) { s = c; break; }
            }
            Assert.NotNull(s);
            s.ControllerId = 7;
            s.X = x;
            s.Y = y;
            Assert.False(sim.World.Collides(s.X, s.Y));
            Assert.False(sim.World.IsFree(sim.World.CellAt(s.X, s.Y)));
            BotBrain brain = new BotBrain(sim.World);
            for (int i = 0; i < 6 * Simulation.TicksPerSecond; i++)
            {
                brain.TravelTo(s, sim.World, goalX, goalY, false, sim.Tick);
                sim.Step();
            }
            double moved = Math.Sqrt((s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y));
            output.WriteLine("de (" + x + ", " + y + ") a (" + s.X.ToString("0.00") + ", " + s.Y.ToString("0.00") + "): " + moved.ToString("0.00") + " m en 6 s");
            return moved;
        }

        [Theory]
        [InlineData(125.0, 132.717, 109.0, 67.0)] // bot 33, hacia la Plaza
        [InlineData(125.0, 132.717, 89.0, 135.0)] // bot 33, hacia la Huerta
        public void UnBotPegadoAlExtremoDeUnMuretoSaleDeLaEsquina(double x, double y, double goalX, double goalY)
        {
            // A paso normal (3 m/s) en 6 s recorre 18 m; basta con exigir que salga de la esquina y se aleje 3 m.
            Assert.True(Escape(x, y, goalX, goalY) > 3.0);
        }
    }
}
