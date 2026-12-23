using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>
    /// P5-01: volcado legible de por qué decide cada bot, con <see cref="BotWatch"/>. Solo observa: la huella de cada
    /// partida es la misma que en la batería normal (se imprime para comprobarlo).
    ///
    ///   bots archivo.scenario semilla [desde_s] [hasta_s] [bot|todos|ninguno] [cada_s]
    ///     Tabla de estado cada cada_s segundos, cambios de decisión del bot seguido, su ficha al final y los episodios.
    ///   bots-buscar archivo.scenario semilla_inicial cantidad [top]
    ///     Partidas completas: episodios de bots parados, que dan vueltas o agrupados, de más largo a más corto.
    /// </summary>
    public static class BotReport
    {
        private static string F(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        internal static Simulation Start(string path, long seed)
        {
            string folder = Path.GetDirectoryName(path);
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(folder, relative)));
            if (read.Scenario == null) throw new InvalidDataException("Escenario no válido: " + read.Error);
            read.Scenario.Config.Seed = seed;
            return read.Scenario.Start();
        }

        public const string EpisodeHeader = "semilla;tipo;soldado;bando;inicio_s;fin_s;duracion_s;x;y;destino_x;destino_y;accion;motivo;dato";

        public static string EpisodeRow(long seed, BotWatch.Episode e)
        {
            return seed + ";" + e.Kind + ";" + e.Soldier + ";" + e.Side + ";" + e.StartTick / Simulation.TicksPerSecond + ";" + e.EndTick / Simulation.TicksPerSecond
                + ";" + e.Seconds + ";" + F(e.X) + ";" + F(e.Y) + ";" + F(e.GoalX) + ";" + F(e.GoalY) + ";" + BotWatch.ActionNames[(int)e.Action]
                + ";" + e.Reason.Replace(';', ',') + ";" + e.Extra;
        }

        public static void Run(string[] args)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            string path = Path.GetFullPath(args[1]);
            long seed = args.Length > 2 ? long.Parse(args[2]) : 57;
            int from = args.Length > 3 ? int.Parse(args[3]) : 0;
            int to = args.Length > 4 ? int.Parse(args[4]) : int.MaxValue;
            string who = args.Length > 5 ? args[5] : "ninguno";
            int every = args.Length > 6 ? Math.Max(1, int.Parse(args[6])) : 10;
            Simulation sim = Start(path, seed);
            BotWatch watch = new BotWatch(sim);
            int follow = who.Equals("todos") ? -2 : who.Equals("ninguno") ? -1 : int.Parse(who);
            Console.WriteLine("Diagnóstico de bots (P5-01), solo observa. Escenario " + Path.GetFileName(path) + " · semilla " + seed
                + " · segundos " + from + "–" + (to == int.MaxValue ? "fin" : to.ToString()) + " · bot " + who + " · cada " + every + " s");
            Console.WriteLine(BotWatch.RowHeader);
            while (!sim.Finished)
            {
                sim.Step();
                int second = sim.Tick / Simulation.TicksPerSecond;
                watch.Follow = second >= from && second <= to ? follow : -1;
                watch.Observe();
                foreach (string line in watch.Log) Console.WriteLine("decisión " + line);
                watch.Log.Clear();
                if (sim.Tick % (every * Simulation.TicksPerSecond) != 0 || second < from || second > to) continue;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (!s.Alive || (follow >= 0 && s.Id != follow)) continue;
                    Console.WriteLine(watch.Row(s));
                }
                if (follow >= 0 && sim.Soldiers[follow].Alive) Console.WriteLine(watch.Describe(sim.Soldiers[follow]));
            }
            watch.Finish();
            Console.WriteLine("fin " + BotWatch.Clock(sim.Tick) + " · ganador " + sim.Winner + " · " + sim.EndReason + " · huella " + sim.Checksum());
            Console.WriteLine(EpisodeHeader);
            foreach (BotWatch.Episode e in watch.Episodes)
            {
                if (follow >= 0 && e.Soldier != follow) continue;
                Console.WriteLine(EpisodeRow(seed, e));
            }
        }

        public static void Search(string[] args)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            string path = Path.GetFullPath(args[1]);
            long first = args.Length > 2 ? long.Parse(args[2]) : 57;
            int count = args.Length > 3 ? int.Parse(args[3]) : 6;
            int top = args.Length > 4 ? int.Parse(args[4]) : 20;
            List<KeyValuePair<long, BotWatch.Episode>> all = new List<KeyValuePair<long, BotWatch.Episode>>();
            Console.WriteLine("Búsqueda de comportamientos raros (P5-01), solo observa. Escenario " + Path.GetFileName(path));
            Console.WriteLine("semilla;segundos;ganador;huella;parado;parado_s;vueltas;vueltas_s;agrupado;agrupado_s");
            long[] totals = new long[6];
            for (long seed = first; seed < first + count; seed++)
            {
                Simulation sim = Start(path, seed);
                BotWatch watch = new BotWatch(sim);
                while (!sim.Finished)
                {
                    sim.Step();
                    watch.Observe();
                }
                watch.Finish();
                int[] n = new int[3];
                int[] secs = new int[3];
                foreach (BotWatch.Episode e in watch.Episodes)
                {
                    int k = e.Kind == "parado" ? 0 : e.Kind == "vueltas" ? 1 : 2;
                    n[k]++;
                    secs[k] += e.Seconds;
                    all.Add(new KeyValuePair<long, BotWatch.Episode>(seed, e));
                }
                for (int k = 0; k < 3; k++)
                {
                    totals[2 * k] += n[k];
                    totals[2 * k + 1] += secs[k];
                }
                Console.WriteLine(seed + ";" + sim.Tick / Simulation.TicksPerSecond + ";" + sim.Winner + ";" + sim.Checksum() + ";" + n[0] + ";" + secs[0]
                    + ";" + n[1] + ";" + secs[1] + ";" + n[2] + ";" + secs[2]);
            }
            Console.WriteLine("total;;;;" + totals[0] + ";" + totals[1] + ";" + totals[2] + ";" + totals[3] + ";" + totals[4] + ";" + totals[5]);
            all.Sort((a, b) => b.Value.Seconds != a.Value.Seconds ? b.Value.Seconds.CompareTo(a.Value.Seconds) : a.Key.CompareTo(b.Key));
            // Los más largos de cada tipo, para que los cortos y frecuentes (vueltas) no queden tapados.
            foreach (string kind in BotWatch.KindNames)
            {
                Console.WriteLine("== " + kind + ": los " + top + " más largos");
                Console.WriteLine(EpisodeHeader);
                int shown = 0;
                for (int i = 0; i < all.Count && shown < top; i++)
                {
                    if (all[i].Value.Kind != kind) continue;
                    Console.WriteLine(EpisodeRow(all[i].Key, all[i].Value));
                    shown++;
                }
            }
        }
    }
}
