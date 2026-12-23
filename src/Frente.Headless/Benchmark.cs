using System;
using System.Diagnostics;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>
    /// Coste de la simulación sin gráficos, por escala. Caso 2 del protocolo:
    /// no dice nada del rendimiento del juego completo.
    /// </summary>
    public static class Benchmark
    {
        public static void Run()
        {
            Console.WriteLine("combatientes;pasos;media_ms;p50_ms;p95_ms;p99_ms;max_ms;bytes_por_paso;margen_frente_a_50ms");
            foreach (int side in new[] { 10, 32, 50, 100, 250, 500 })
            {
                MatchConfig config = new MatchConfig { Seed = 7, Size0 = side, Size1 = side, Reinforcements0 = side * 20, Reinforcements1 = side * 20 };
                Simulation sim = new Simulation(TestField.Create(), config, config.Conquest());
                int warm = 600;
                int count = side > 100 ? 400 : 1800;
                for (int i = 0; i < warm && !sim.Finished; i++) sim.Step();
                double[] ms = new double[count];
                int done = 0;
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (; done < count && !sim.Finished; done++)
                {
                    long start = Stopwatch.GetTimestamp();
                    sim.Step();
                    ms[done] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                }
                long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / Math.Max(1, done);
                Array.Resize(ref ms, done);
                Array.Sort(ms);
                double total = 0.0;
                foreach (double m in ms) total += m;
                double mean = total / done;
                Console.WriteLine(FormattableString.Invariant(
                    $"{side * 2};{done};{mean:F3};{At(ms, 0.5):F3};{At(ms, 0.95):F3};{At(ms, 0.99):F3};{ms[done - 1]:F3};{bytes};{50.0 / At(ms, 0.95):F0}x"));
            }
        }

        /// <summary>
        /// bench escenario [semilla] [minutos]: coste de cada paso en un mapa de verdad y los peores, con lo que pasó en ellos y
        /// si coincidió una recogida de memoria. Sirve para saber si un tirón nace en la simulación o en el dibujo.
        /// </summary>
        public static void Map(string path, long seed, int minutes)
        {
            Stopwatch clock = Stopwatch.StartNew();
            Simulation sim = BotReport.Start(System.IO.Path.GetFullPath(path), seed);
            long load = clock.ElapsedMilliseconds;
            int count = minutes * 60 * Simulation.TicksPerSecond;
            double[] ms = new double[count];
            string[] note = new string[count];
            int done = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (; done < count && !sim.Finished; done++)
            {
                int gc = GC.CollectionCount(0), full = GC.CollectionCount(2);
                long start = Stopwatch.GetTimestamp();
                sim.Step();
                ms[done] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                if (ms[done] < 4.0) continue;
                string what = "";
                foreach (GameEvent e in sim.Events) if (e.Tick == sim.Tick && e.Type != GameEvent.Shot) what += " " + e.Type;
                note[done] = "paso " + sim.Tick + (GC.CollectionCount(0) > gc ? " · memoria" + (GC.CollectionCount(2) > full ? " completa" : "") : "") + " · sucesos:" + what;
            }
            long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / Math.Max(1, done);
            double[] sorted = new double[done];
            Array.Copy(ms, sorted, done);
            Array.Sort(sorted);
            double total = 0.0;
            foreach (double m in sorted) total += m;
            Console.WriteLine("mapa;carga_ms;pasos;media_ms;p95_ms;p99_ms;max_ms;bytes_por_paso");
            Console.WriteLine(FormattableString.Invariant($"{System.IO.Path.GetFileNameWithoutExtension(path)};{load};{done};{total / done:F3};{At(sorted, 0.95):F3};{At(sorted, 0.99):F3};{sorted[done - 1]:F3};{bytes}"));
            for (int k = 0; k < 6; k++)
            {
                int worst = 0;
                for (int i = 1; i < done; i++) if (ms[i] > ms[worst]) worst = i;
                Console.WriteLine(FormattableString.Invariant($"  {ms[worst]:F1} ms · {note[worst] ?? "-"}"));
                ms[worst] = 0.0;
            }
        }

        private static double At(double[] sorted, double fraction)
        {
            return sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * fraction))];
        }
    }
}
