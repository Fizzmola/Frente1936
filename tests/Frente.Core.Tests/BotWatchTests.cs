using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>P5-01: el observador de bots explica sin cambiar nada y detecta los tres casos que busca.</summary>
    public sealed class BotWatchTests
    {
        private static Simulation Start(string file, long seed)
        {
            string folder = Path.GetFullPath("Scenarios");
            ScenarioResult r = Scenario.Read(File.ReadAllText(Path.Combine(folder, file)), rel => File.ReadAllText(Path.Combine(folder, rel)));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario.Start();
        }

        private static Soldier Walker(Simulation sim)
        {
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Alive && s.Riding < 0 && s.ControllerId == Soldier.AiController) return s;
            }
            throw new System.InvalidOperationException("sin soldado a pie");
        }

        [Theory]
        [InlineData("village_32.scenario", 3L)]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario", 57L)]
        public void ObservarNoCambiaLaPartida(string file, long seed)
        {
            Simulation plain = Start(file, seed);
            Simulation seen = Start(file, seed);
            BotWatch watch = new BotWatch(seen) { Follow = -2 };
            for (int i = 0; i < 60 * Simulation.TicksPerSecond; i++)
            {
                plain.Step();
                seen.Step();
                watch.Observe();
                foreach (Soldier s in seen.Soldiers)
                {
                    if (s.Alive) Assert.False(string.IsNullOrEmpty(watch.Describe(s)));
                }
            }
            Assert.Equal(plain.Checksum(), seen.Checksum());
            Assert.NotEmpty(watch.Log);
        }

        [Fact]
        public void ElMotivoDelCambioQuedaAnotado()
        {
            Simulation sim = Start("village_32.scenario", 3L);
            BotWatch watch = new BotWatch(sim);
            for (int i = 0; i < 40 * Simulation.TicksPerSecond; i++)
            {
                sim.Step();
                watch.Observe();
            }
            int changed = 0;
            foreach (Soldier s in sim.Soldiers)
            {
                BotWatch.Track t = watch.Of(s.Id);
                if (t.Changes == 0) continue;
                // Si cae en el mismo paso en que cambia, el observador ya no lo anota.
                if (!s.Alive) continue;
                changed++;
                Assert.Equal(s.Mind.Action, t.Action);
                Assert.Contains("último cambio: " + BotWatch.ActionNames[(int)t.FromAction], watch.Describe(s));
            }
            Assert.True(changed > 0);
        }

        /// <summary>Un bot que «avanza» con el destino lejos y no se mueve en 5 s queda como parado, con su sitio.</summary>
        [Fact]
        public void DetectaUnBotParado()
        {
            Simulation sim = Start("village_32.scenario", 3L);
            BotWatch watch = new BotWatch(sim);
            Soldier s = Walker(sim);
            watch.Observe();
            s.Mind.Action = BotAction.Advance;
            s.Mind.GoalX = s.X + 30.0;
            s.Mind.GoalY = s.Y;
            for (int i = 0; i < 7 * Simulation.TicksPerSecond; i++)
            {
                sim.Tick++;
                watch.Observe();
            }
            Assert.Contains("PARADO", watch.Warnings(s));
            s.X += 3.0;
            sim.Tick++;
            watch.Observe();
            sim.Tick += Simulation.TicksPerSecond;
            watch.Observe();
            BotWatch.Episode e = watch.Episodes.Find(x => x.Kind == "parado" && x.Soldier == s.Id);
            Assert.NotNull(e);
            Assert.True(e.Seconds >= BotWatch.StuckSeconds);
        }

        /// <summary>Dar vueltas: 10 s moviéndose en un círculo de 2 m sin alejarse.</summary>
        [Fact]
        public void DetectaVueltasSinAvanzar()
        {
            Simulation sim = Start("village_32.scenario", 3L);
            BotWatch watch = new BotWatch(sim);
            Soldier s = Walker(sim);
            double cx = s.X, cy = s.Y;
            watch.Observe();
            for (int k = 0; k <= 14; k++)
            {
                s.Mind.Action = BotAction.Advance;
                s.Mind.GoalX = cx + 40.0;
                s.Mind.GoalY = cy;
                double a = k * System.Math.PI / 2.0;
                s.X = cx + 0.9 * System.Math.Cos(a);
                s.Y = cy + 0.9 * System.Math.Sin(a);
                sim.Tick += Simulation.TicksPerSecond;
                watch.Observe();
            }
            Assert.Contains("VUELTAS", watch.Warnings(s));
        }
    }
}
