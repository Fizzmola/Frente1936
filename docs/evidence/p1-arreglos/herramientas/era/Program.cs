using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Frente.Core;

// P1 · Era. Mide el arranque de la Ofensiva y la partida entera con las líneas del escenario tal cual
// o sustituidas en memoria (no escribe el escenario). Solo lee el estado tras cada Step().
// Uso: era escenario semillas(57,58,...) ["base 8 120" "phase 8 120 Era" ...]
//   Cada sustitución reemplaza la línea del escenario que empieza por sus dos primeras palabras.
public static class Program
{
    static string F(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

    public static int Main(string[] args)
    {
        string path = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(path);
        long[] seeds = args[1].Split(',').Select(long.Parse).ToArray();
        string[] lines = File.ReadAllLines(path);
        for (int a = 2; a < args.Length; a++)
        {
            string[] key = args[a].Split(' ');
            string head = key[0] + " " + key[1] + " ";
            if (key[0] == "phase") head = key[0] + " ";
            int found = -1;
            for (int i = 0; i < lines.Length && found < 0; i++)
            {
                if (!lines[i].StartsWith(head)) continue;
                if (key[0] == "phase" && !lines[i].EndsWith(" " + key[key.Length - 1])) continue;
                found = i;
            }
            if (found >= 0) lines[found] = args[a];
            else lines = lines.Concat(new[] { args[a] }).ToArray();
        }
        string text = string.Join("\n", lines);
        int tps = Simulation.TicksPerSecond;
        if (Environment.GetEnvironmentVariable("ERA_ESCUADRAS") == "1")
        {
            // Qué hace cada escuadra en la fase 1: sector asignado, reunión y centro, cada 5 s.
            ScenarioResult r = Scenario.Read(text, rel => File.ReadAllText(Path.Combine(folder, rel)));
            r.Scenario.Config.Seed = seeds[0];
            Simulation sim = r.Scenario.Start();
            for (int t = 0; t <= 30 * tps && !sim.Finished; t++)
            {
                if (t % (5 * tps) == 0)
                    foreach (Squad q in sim.Squads)
                        Console.WriteLine(F(t / (double)tps) + "s bando " + q.Side + " esc " + q.Index + " sector " + (q.SectorIndex < 0 ? "-" : sim.World.Sectors[q.SectorIndex].Name)
                            + " reunion (" + F(q.RallyX) + "," + F(q.RallyY) + ") llegada " + q.RallyReached + " centro (" + F(q.CenterX) + "," + F(q.CenterY) + ")"
                            + " guarnicion " + q.Garrison + " coordinada " + q.Coordinated + " mantiene " + q.Holding);
                sim.Step();
            }
            return 0;
        }
        if (Environment.GetEnvironmentVariable("ERA_VISTA") == "1")
        {
            // Rejilla: cuántos atacantes recién aparecidos ven cada punto (a menos de 185 m). '.' = ninguno.
            Simulation probe = Scenario.Read(text, rel => File.ReadAllText(Path.Combine(folder, rel))).Scenario.Start();
            for (int y = 40; y <= 110; y += 5)
            {
                string row = y.ToString("000") + " ";
                for (int x = 40; x <= 160; x += 4)
                {
                    int n = probe.Soldiers.Count(a => a.Side == 0 && (a.X - x) * (a.X - x) + (a.Y - y) * (a.Y - y) <= 185.0 * 185.0
                        && probe.World.LineOfSight(a.X, a.Y, x, y));
                    row += probe.World.Collides(x, y) ? "#" : n == 0 ? "." : n < 10 ? n.ToString() : "+";
                }
                Console.WriteLine(row);
            }
            return 0;
        }
        if (Environment.GetEnvironmentVariable("ERA_OCULTO") == "1")
        {
            // Rejilla del lado del ataque: cuántos de 25 puntos de la Era (y 6 m alrededor) se ven desde cada sitio.
            // '.' = ninguno: desde ahí, quien aparece no ve la Era.
            Simulation probe = Scenario.Read(text, rel => File.ReadAllText(Path.Combine(folder, rel))).Scenario.Start();
            Sector era = probe.World.Sectors[probe.Offensive.Phases[0].Sectors[0]];
            var marks = new List<(double X, double Y)>();
            for (int i = -2; i <= 2; i++)
            for (int j = -2; j <= 2; j++)
                marks.Add((era.X + i * (era.Radius + 6) / 2.0, era.Y + j * (era.Radius + 6) / 2.0));
            for (int y = 2; y <= 148; y += 4)
            {
                string row = y.ToString("000") + " ";
                for (int x = 2; x <= 70; x += 2)
                {
                    int n = marks.Count(m => probe.World.LineOfSight(x, y, m.X, m.Y));
                    row += probe.World.Collides(x, y) || probe.World.InsideHouse(x, y) ? "#" : n == 0 ? "." : n < 10 ? n.ToString() : "+";
                }
                Console.WriteLine(row);
            }
            return 0;
        }
        Console.WriteLine("semilla;tiro_a_la_vista_al_aparecer;primera_entrada_ataque_s;defensor_en_era_s;primer_disparo_s;era_tomada_s;fase2_s;bajas_fase1;max_defensores_dentro/a_15m;ganador;segundos;atasco%;huella;ambos_dentro_s;s_con_ambos_dentro;s_con_ambos_a_15m");
        foreach (long seed in seeds)
        {
            ScenarioResult read = Scenario.Read(text, rel => File.ReadAllText(Path.Combine(folder, rel)));
            if (read.Scenario == null) { Console.Error.WriteLine(read.Error); return 1; }
            read.Scenario.Config.Seed = seed;
            Simulation sim = read.Scenario.Start();
            OffensiveRule off = sim.Offensive;
            Sector era = sim.World.Sectors[off.Phases[0].Sectors[0]];
            int visible = 0;
            foreach (Soldier a in sim.Soldiers.Where(s => s.Side == 0))
            foreach (Soldier d in sim.Soldiers.Where(s => s.Side == 1))
            {
                double dx = a.X - d.X, dy = a.Y - d.Y;
                if (dx * dx + dy * dy <= 185.0 * 185.0 && sim.World.LineOfSight(a.X, a.Y, d.X, d.Y)) visible++;
            }
            int entry = -1, defender = -1, shot = -1, taken = -1, phase2 = -1, deaths1 = 0, maxInside = 0, maxNear = 0, both = -1, bothTicks = 0, closeTicks = 0;
            double near = era.Radius + 4.0;
            while (!sim.Finished && sim.Tick < 40 * 60 * tps)
            {
                sim.Step();
                if (off.Current == 0)
                {
                    foreach (Soldier s in sim.Soldiers)
                    {
                        if (!s.Alive) continue;
                        double dx = s.X - era.X, dy = s.Y - era.Y, d2 = dx * dx + dy * dy;
                        if (s.Side == off.Attacker && entry < 0 && d2 <= era.Radius * era.Radius) entry = sim.Tick;
                        if (s.Side != off.Attacker && defender < 0 && d2 <= near * near) defender = sim.Tick;
                    }
                    if (taken < 0) { int inside = 0, close = 0; foreach (Soldier s in sim.Soldiers) { if (!s.Alive || s.Side == off.Attacker) continue; double ex = s.X - era.X, ey = s.Y - era.Y, e2 = ex * ex + ey * ey; if (e2 <= era.Radius * era.Radius) inside++; if (e2 <= (era.Radius + 15.0) * (era.Radius + 15.0)) close++; } maxInside = Math.Max(maxInside, inside); maxNear = Math.Max(maxNear, close); }
                    if (taken < 0) { bool[] inn = new bool[2], cls = new bool[2]; foreach (Soldier s in sim.Soldiers) { if (!s.Alive) continue; double ex = s.X - era.X, ey = s.Y - era.Y, e2 = ex * ex + ey * ey; if (e2 <= era.Radius * era.Radius) inn[s.Side] = true; if (e2 <= (era.Radius + 15.0) * (era.Radius + 15.0)) cls[s.Side] = true; } if (inn[0] && inn[1]) { bothTicks++; if (both < 0) both = sim.Tick; } if (cls[0] && cls[1]) closeTicks++; }
                    if (shot < 0 && sim.Metrics.Shots > 0) shot = sim.Tick;
                    if (taken < 0 && era.Owner == off.Attacker) taken = sim.Tick;
                    deaths1 = sim.Metrics.Deaths;
                }
                else if (phase2 < 0) phase2 = sim.Tick;
            }
            Metrics m = sim.Metrics;
            string S(int t) => t < 0 ? "-" : F(t / (double)tps);
            double stuck = m.TravelDecisions == 0 ? 0.0 : 100.0 * m.StuckDecisions / m.TravelDecisions;
            Console.WriteLine(seed + ";" + visible + ";" + S(entry) + ";" + S(defender) + ";" + S(shot) + ";" + S(taken) + ";" + S(phase2)
                + ";" + deaths1 + ";" + maxInside + "/" + maxNear + ";" + (sim.Finished ? sim.Winner.ToString() : "sin_terminar") + ";" + S(sim.Tick) + ";" + F(stuck) + ";" + sim.Checksum() + ";" + S(both) + ";" + F(bothTicks / (double)tps) + ";" + F(closeTicks / (double)tps));
        }
        return 0;
    }
}
