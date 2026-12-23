using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>
    /// Uso: Frente.Headless 10|32|archivo.scenario[@soldados] semilla_inicial cantidad [repeticion.json]
    ///      Frente.Headless stuck archivo.scenario semilla_inicial cantidad [limite_top]
    ///      Frente.Headless bots archivo.scenario semilla [desde_s] [hasta_s] [bot|todos|ninguno] [cada_s]
    ///      Frente.Headless bots-buscar archivo.scenario semilla_inicial cantidad [top]
    ///      Frente.Headless auditar archivo.scenario|carpeta [--antes revision_git] [--todo]
    ///      Frente.Headless divergencia archivo.scenario semilla [cada_ticks] [guardar_en_tick] [regla_apagada]
    ///      Frente.Headless bench
    /// </summary>
    public static class Program
    {
        private static string F2(long total, int count)
        {
            return (total / (double)Math.Max(1, count)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Lee el escenario desde su carpeta, resolviendo plantas relativas sin salir de ella.</summary>
        internal static ScenarioResult ReadScenario(string path)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(path));
            ScenarioResult read = null;
            string error = "";
            read = Scenario.Read(File.ReadAllText(path), relative =>
            {
                try { return File.ReadAllText(Path.GetFullPath(Path.Combine(folder, relative))); }
                catch (IOException e) { error = e.Message; return null; }
                catch (UnauthorizedAccessException e) { error = e.Message; return null; }
            });
            if (read.Scenario == null && !string.IsNullOrEmpty(error) && read.Error.Contains("no se puede leer")) read.Error += ": " + error;
            return read;
        }

        /// <summary>FRENTE_SIN=reanimar,vista,alerta,pasos,contraataque,registro apaga reglas de la IA para comparar series.</summary>
        internal static void Disable(MatchConfig config, string more = "")
        {
            string off = (Environment.GetEnvironmentVariable("FRENTE_SIN") ?? "") + "," + more;
            if (off.Contains("reanimar")) config.BotRevival = false;
            if (off.Contains("vista")) config.GradualSight = false;
            if (off.Contains("alerta")) config.AlertLevels = false;
            if (off.Contains("pasos")) config.Footsteps = false;
            if (off.Contains("contraataque")) config.Counterattack = false;
            if (off.Contains("registro")) config.Sweep = false;
        }

        private static int Percent(double part, double total)
        {
            return total <= 0.0 ? 0 : (int)(100.0 * part / total + 0.5);
        }

        public static void Main(string[] args)
        {
            if (args.Length > 1 && args[0].Equals("bench"))
            {
                Benchmark.Map(args[1], args.Length > 2 ? long.Parse(args[2]) : 21, args.Length > 3 ? int.Parse(args[3]) : 5);
                return;
            }
            if (args.Length > 0 && args[0].Equals("bench"))
            {
                Benchmark.Run();
                return;
            }
            if (args.Length > 1 && args[0].Equals("auditar"))
            {
                Environment.ExitCode = AuditReport.Run(args);
                return;
            }
            if (args.Length > 2 && args[0].Equals("divergencia"))
            {
                Environment.ExitCode = DivergenceReport.Run(args);
                return;
            }
            if (args.Length > 1 && args[0].Equals("stuck"))
            {
                StuckReport.Run(args);
                return;
            }
            if (args.Length > 1 && args[0].Equals("bots"))
            {
                BotReport.Run(args);
                return;
            }
            if (args.Length > 1 && args[0].Equals("bots-buscar"))
            {
                BotReport.Search(args);
                return;
            }
            string choice = args.Length > 0 ? args[0] : "10";
            // archivo.scenario@50 juega el escenario con 50 soldados por bando.
            string[] sized = TextTools.Cut(choice, "@");
            choice = sized[0];
            int perSide = sized.Length > 1 ? int.Parse(sized[1]) : 0;
            bool preset = choice.Equals("10") || choice.Equals("32");
            string scenarioPath = preset ? "" : Path.GetFullPath(choice);
            long firstSeed = args.Length > 1 ? long.Parse(args[1]) : 1L;
            int count = args.Length > 2 ? int.Parse(args[2]) : 1;
            int[] wins = new int[3];
            int[,] flips = new int[7, 7];
            int[,] quickPairs = new int[7, 7];
            long reversals = 0;
            long quick = 0;
            long bounds = 0;
            long coveredBounds = 0;
            long streetDecisions = 0;
            long exposedStreet = 0;
            long allDecisions = 0;
            long changes = 0;
            long treatments = 0, surrenders = 0, revivals = 0, shouts = 0;
            double dragged = 0.0;
            long selfBandages = 0;
            long thrown = 0;
            long grenadeHits = 0;
            long friendlyHits = 0;
            long indoor = 0;
            long barricades = 0;
            long rebuilt = 0;
            long tPlanned = 0, tStarted = 0, tDone = 0, tCut = 0, tCancel = 0, tSoldiers = 0, tReverse = 0;
            long tHome = 0;
            long gaps = 0;
            long ammoBoxes = 0, resupplies = 0, loots = 0, dry = 0, structures = 0, repairs = 0;
            Console.WriteLine("semilla;ganador;segundos;motivo;bajas;disparos;acierto%;atasco%;cubierto%;cambios_min_bot;sectores_perdidos;respuestas;respuesta_s;margen%;lider_mitad_gana%;remontada%;vuelcos;cambios_sector;huella");
            for (int i = 0; i < count; i++)
            {
                long seed = firstSeed + i;
                MatchConfig config = choice.Equals("32") ? MatchConfig.Battle32(seed) : MatchConfig.Skirmish10(seed);
                Simulation sim;
                if (preset)
                {
                    sim = new Simulation(TestField.Create(), config, config.Conquest());
                }
                else
                {
                    ScenarioResult read = ReadScenario(scenarioPath);
                    if (read.Scenario == null)
                    {
                        Console.WriteLine("Escenario no válido. " + read.Error);
                        return;
                    }
                    if (perSide > 0) read.Scenario.Resize(perSide);
                    config = read.Scenario.Config;
                    config.Seed = seed;
                    Disable(config);
                    sim = read.Scenario.Start();
                }
                ReplayWriter replay = args.Length > 3 && i == 0 ? new ReplayWriter(sim) : null;
                // Peor desventaja de cada bando, en porcentaje de su fuerza inicial.
                double full = config.Size0 + config.Reinforcements0;
                double worst0 = 0.0;
                double worst1 = 0.0;
                int lead = 0;
                int leadChanges = 0;
                // Quién iba por delante cuando se había gastado la mitad de las fuerzas.
                int halfLeader = -2;
                while (!sim.Finished)
                {
                    if (replay != null) replay.Capture();
                    sim.Step();
                    if (sim.Tick % 20 != 0) continue;
                    double balance = (sim.Reinforcements[0] + sim.AliveCount(0) - sim.Reinforcements[1] - sim.AliveCount(1)) / full;
                    double left = sim.Reinforcements[0] + sim.AliveCount(0) + sim.Reinforcements[1] + sim.AliveCount(1);
                    if (halfLeader == -2 && left < full) halfLeader = balance > 0.0 ? 0 : balance < 0.0 ? 1 : -1;
                    worst0 = Math.Min(worst0, balance);
                    worst1 = Math.Min(worst1, -balance);
                    int now = balance > 0.05 ? 1 : balance < -0.05 ? -1 : 0;
                    if (now != 0 && now != lead)
                    {
                        if (lead != 0) leadChanges++;
                        lead = now;
                    }
                }
                double winnerWorst = sim.Winner == 0 ? worst0 : sim.Winner == 1 ? worst1 : 0.0;
                if (replay != null) File.WriteAllText(args[3], replay.Finish(config.Name, seed));
                wins[sim.Winner + 1]++;
                Metrics m = sim.Metrics;
                for (int a = 0; a < 7; a++) for (int b = 0; b < 7; b++) flips[a, b] += m.Transitions[a, b];
                for (int a = 0; a < 7; a++) for (int b = 0; b < 7; b++) quickPairs[a, b] += m.QuickPairs[a, b];
                reversals += m.Reversals;
                quick += m.QuickReversals;
                bounds += m.Bounds;
                coveredBounds += m.CoveredBounds;
                streetDecisions += m.StreetDecisions;
                exposedStreet += m.ExposedStreetDecisions;
                allDecisions += m.Decisions;
                changes += m.ActionChanges;
                surrenders += m.Surrenders;
                treatments += m.MedicTreatments;
                revivals += m.BotRevivals;
                shouts += m.Shouts;
                dragged += m.DragMetres;
                selfBandages += m.SelfBandages;
                thrown += m.GrenadesThrown;
                grenadeHits += m.GrenadeHits;
                friendlyHits += m.GrenadeFriendlyHits;
                indoor += m.IndoorDecisions;
                barricades += m.BarricadesBroken;
                rebuilt += m.BarricadesRebuilt;
                tPlanned += m.TransportsPlanned;
                tStarted += m.TransportsStarted;
                tDone += m.TransportsCompleted;
                tCut += m.TransportsAborted;
                tCancel += m.BoardingsCancelled;
                tSoldiers += m.TransportedSoldiers;
                tReverse += m.TruckReversals;
                tHome += m.TruckReturns;
                gaps += m.GapDecisions;
                ammoBoxes += m.AmmoBoxes;
                resupplies += m.Resupplies;
                loots += m.Loots;
                dry += m.DryReloads;
                structures += m.StructureChanges;
                repairs += m.StructureRepairs;
                double botMinutes = m.Decisions * 4.0 / Simulation.TicksPerSecond / 60.0;
                Console.WriteLine(seed + ";" + sim.Winner + ";" + sim.Tick / Simulation.TicksPerSecond + ";" + sim.EndReason + ";" + m.Deaths
                    + ";" + m.Shots + ";" + Percent(m.Hits, m.Shots) + ";" + Percent(m.StuckDecisions, m.TravelDecisions)
                    + ";" + Percent(m.CoveredDecisions, m.ThreatenedDecisions) + ";" + (int)(m.ActionChanges / botMinutes)
                    + ";" + m.SectorLosses + ";" + m.SectorResponses + ";"
                    + (m.SectorResponses == 0 ? 0 : m.ResponseTicks / m.SectorResponses / Simulation.TicksPerSecond)
                    + ";" + (sim.Winner < 0 ? 0 : Percent(sim.Reinforcements[sim.Winner] + sim.AliveCount(sim.Winner), full))
                    + ";" + (halfLeader == sim.Winner ? 100 : 0)
                    + ";" + (winnerWorst <= -0.1 ? 100 : 0) + ";" + leadChanges + ";" + m.SectorChanges + ";" + sim.Checksum());
            }
            Console.WriteLine("destrucción: cambios de estado " + structures + " · reparaciones " + repairs);
            Console.WriteLine("munición: cajas " + ammoBoxes + " · cargadores de caja " + resupplies + " · recogidos de caídos " + loots + " · intentos sin reserva " + dry);
            Console.WriteLine("victorias bando 0: " + wins[1] + " · bando 1: " + wins[2] + " · empates: " + wins[0]);
            // Qué acciones alternan más: para atacar las dudas donde están.
            // F02-013: segundos por bot y minuto en calle, y en calle amenazado sin cobertura.
            double perMinute = 60.0 / Math.Max(1, allDecisions);
            Console.WriteLine("calle (s por bot y minuto): " + (streetDecisions * perMinute).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + " · expuesto en calle: " + (exposedStreet * perMinute).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine("rendiciones por partida: " + (surrenders / (double)Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine("rescate por partida: reanimados por bots " + F2(revivals, count) + " · metros de arrastre "
                + (dragged / Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " · voces de alarma " + F2(shouts, count));
            Console.WriteLine("vendajes por partida: de sanitario a otro " + (treatments / (double)Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + " · propios " + (selfBandages / (double)Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine("granadas por partida: " + (thrown / (double)Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + " · heridos por granada: " + (grenadeHits / (double)Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + " · de ellos propios: " + (friendlyHits / (double)Math.Max(1, count)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine("barricadas rotas por partida: " + (barricades / (double)Math.Max(1, count)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + " · rehechas: " + (rebuilt / (double)Math.Max(1, count)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + " · en el hueco abierto (s por bot y minuto): " + (gaps * perMinute).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine("camión por partida: decididos " + F2(tPlanned, count) + " · salen " + F2(tStarted, count) + " · llegan " + F2(tDone, count)
                + " · cortados " + F2(tCut, count) + " · anulados al subir " + F2(tCancel, count) + " · soldados llevados " + F2(tSoldiers, count) + " · marchas atrás " + F2(tReverse, count)
                + " · vueltas a base " + F2(tHome, count));
            Console.WriteLine("dentro de casas (s por bot y minuto): " + (indoor * perMinute).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine("saltos bajo amenaza cubiertos por la otra mitad: " + Percent(coveredBounds, Math.Max(1, bounds)) + " % de " + bounds);
            Console.WriteLine("vueltas atras (A, B, A): " + Percent(reversals, Math.Max(1, changes)) + " % de los cambios · rápidas (menos de 2 s en B): " + Percent(quick, Math.Max(1, changes)) + " %");
            List<string> pairs = new List<string>();
            for (int a = 0; a < 7; a++)
            {
                for (int b = 0; b < 7; b++)
                {
                    if (flips[a, b] > 0) pairs.Add(flips[a, b].ToString("D9") + " " + (BotAction)a + " -> " + (BotAction)b + ": " + Percent(flips[a, b], Math.Max(1, changes)) + " %");
                }
            }
            pairs.Sort();
            pairs.Reverse();
            for (int i = 0; i < Math.Min(10, pairs.Count); i++) Console.WriteLine("cambio " + pairs[i].Substring(10));
            List<string> quickList = new List<string>();
            for (int a = 0; a < 7; a++)
                for (int b = 0; b < 7; b++)
                    if (quickPairs[a, b] > 0) quickList.Add(quickPairs[a, b].ToString("D9") + " " + (BotAction)a + " -> " + (BotAction)b + " -> " + (BotAction)a + ": " + Percent(quickPairs[a, b], Math.Max(1, changes)) + " %");
            quickList.Sort();
            quickList.Reverse();
            for (int i = 0; i < Math.Min(6, quickList.Count); i++) Console.WriteLine("vuelta rápida " + quickList[i].Substring(10));
        }
    }
}
