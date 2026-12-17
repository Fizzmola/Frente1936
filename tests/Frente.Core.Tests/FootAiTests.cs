using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    /// <summary>F03-029: casos torpes de la IA a pie reproducidos en el Pueblo y corregidos.</summary>
    public sealed class FootAiTests
    {
        private readonly ITestOutputHelper output;

        public FootAiTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private static Simulation Village(long seed)
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario"));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario.Start();
        }

        /// <summary>
        /// Ida y vuelta: un bot cambia de destino A → B → A → B en 15 s o menos, con A y B a 3 m o más. Se mira cada
        /// segundo. Devuelve cuántas son entre avanzar y cubrirse y cuántas tocan el viaje a rehacer la barricada.
        /// </summary>
        public static void PingPong(Simulation sim, int seconds, out int advanceCover, out int rebuild)
        {
            advanceCover = 0;
            rebuild = 0;
            int n = sim.Soldiers.Length;
            var history = new List<int>[n];
            var why = new List<string>[n];
            for (int i = 0; i < n; i++)
            {
                history[i] = new List<int>();
                why[i] = new List<string>();
            }
            var ticks = new List<int>[n];
            for (int i = 0; i < n; i++) ticks[i] = new List<int>();
            for (int k = 0; k < seconds && !sim.Finished; k++)
            {
                for (int t = 0; t < Simulation.TicksPerSecond; t++) sim.Step();
                foreach (Soldier s in sim.Soldiers)
                {
                    List<int> h = history[s.Id];
                    if (!s.Alive || s.ControllerId != Soldier.AiController || s.Riding >= 0)
                    {
                        h.Clear();
                        why[s.Id].Clear();
                        ticks[s.Id].Clear();
                        continue;
                    }
                    int cell = sim.World.CellAt(s.Mind.GoalX, s.Mind.GoalY);
                    if (h.Count > 0 && h[h.Count - 1] == cell) continue;
                    h.Add(cell);
                    why[s.Id].Add(s.Mind.Action + " " + s.Mind.Reason);
                    ticks[s.Id].Add(sim.Tick);
                    if (h.Count > 4)
                    {
                        h.RemoveAt(0);
                        why[s.Id].RemoveAt(0);
                        ticks[s.Id].RemoveAt(0);
                    }
                    if (h.Count < 4 || h[0] != h[2] || h[1] != h[3] || ticks[s.Id][3] - ticks[s.Id][0] > 300) continue;
                    double apart = Math.Abs(sim.World.CellX(h[0]) - sim.World.CellX(h[1])) + Math.Abs(sim.World.CellY(h[0]) - sim.World.CellY(h[1]));
                    if (apart < 3.0) continue;
                    string pair = why[s.Id][0] + " | " + why[s.Id][1];
                    if (pair.Contains("rehace")) rebuild++;
                    else if (pair.Contains("Advance") && pair.Contains("TakeCover")) advanceCover++;
                    h.Clear();
                    why[s.Id].Clear();
                    ticks[s.Id].Clear();
                }
            }
        }

        [Fact]
        public void VillageBotsDoNotShuttleBetweenTheirSlotAndNearbyCover()
        {
            int advanceCover = 0;
            int rebuild = 0;
            for (long seed = 61; seed <= 66; seed++)
            {
                int a;
                int r;
                PingPong(Village(seed), 6 * 60, out a, out r);
                advanceCover += a;
                rebuild += r;
            }
            output.WriteLine("avanzar/cubrirse " + advanceCover + " · rehacer " + rebuild);
            Assert.True(advanceCover <= MaximumAdvanceCover, "idas y vueltas entre puesto y cobertura: " + advanceCover);
            Assert.True(rebuild <= MaximumRebuild, "idas y vueltas al rehacer la barricada: " + rebuild);
        }

        /// <summary>Semillas 61–66, 6 min: 665 y 13 antes de F03-029; 395 y 0 después.</summary>
        public const int MaximumAdvanceCover = 500;
        public const int MaximumRebuild = 3;
    }
}
