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

        private static double At(double[] sorted, double fraction)
        {
            return sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * fraction))];
        }
    }
}
