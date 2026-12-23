using System;
using System.Collections.Generic;
using System.Globalization;

namespace Frente.Core
{
    /// <summary>
    /// P5-01: explica por qué un bot hace lo que hace. Solo LEE el estado de la simulación después de cada paso:
    /// no decide, no escribe intenciones, no se suscribe a eventos y no toca el azar. La consola sin interfaz y la
    /// capa F1 del juego usan este mismo observador, así que lo que se lee en una y en otra es lo mismo.
    /// </summary>
    public sealed class BotWatch
    {
        /// <summary>Lo que se recuerda de cada soldado entre pasos.</summary>
        public sealed class Track
        {
            public BotAction Action;
            public string Reason = "";
            /// <summary>Acción y motivo anteriores al último cambio de acción, y cuándo cambió.</summary>
            public BotAction FromAction;
            public string FromReason = "";
            public int ChangedTick;
            public int Changes;
            /// <summary>Última vez que se alejó más de <see cref="StillRadius"/> del punto de anclaje.</summary>
            public double AnchorX, AnchorY;
            public int AnchorTick;
            /// <summary>Muestras de posición, una por segundo, para detectar vueltas sin avanzar.</summary>
            public readonly double[] RingX = new double[LoopWindow + 1];
            public readonly double[] RingY = new double[LoopWindow + 1];
            public int RingCount;
            /// <summary>Compañeros de bando a menos de <see cref="CrowdRadius"/> en la última muestra.</summary>
            public int Crowd;
            /// <summary>Episodios abiertos: parado, vueltas y agrupado.</summary>
            public readonly Episode[] Open = new Episode[3];
            /// <summary>Último episodio cerrado de cada tipo: si vuelve a cumplirse en 2 s o menos, es el mismo.</summary>
            public readonly Episode[] Closed = new Episode[3];
            public bool Seen;
        }

        /// <summary>Un episodio sospechoso ya cerrado o en curso: lo que se busca en P5-14.</summary>
        public sealed class Episode
        {
            public string Kind;
            public int Soldier;
            public int Side;
            public int StartTick;
            public int EndTick;
            public double X, Y;
            public double GoalX, GoalY;
            public BotAction Action;
            public string Reason;
            public int Extra;
            public int Seconds { get { return (EndTick - StartTick) / Simulation.TicksPerSecond; } }
        }

        public const double StillRadius = 0.5;
        /// <summary>Parado: acción de viaje, destino a más de 2 m y sin moverse 5 s.</summary>
        public const double StuckGoal = 2.0;
        public const int StuckSeconds = 5;
        /// <summary>Vueltas: en 10 s recorre al menos 10 m pero acaba a menos de 2 m de donde empezó.</summary>
        public const int LoopWindow = 10;
        public const double LoopPath = 10.0;
        public const double LoopNet = 2.0;
        /// <summary>Agrupado: al menos 4 del mismo bando a menos de 2 m durante 5 s.</summary>
        public const double CrowdRadius = 2.0;
        public const int CrowdCount = 4;
        public const int CrowdSeconds = 5;

        public static readonly string[] ActionNames = { "Mantiene", "Avanza", "Se cubre", "Dispara", "Suprime", "Investiga", "Se retira" };

        private readonly Simulation sim;
        private readonly Track[] tracks;
        private readonly Squad[] squadOf;
        private int nextSample;
        public readonly List<Episode> Episodes = new List<Episode>();
        /// <summary>Cambios de acción o de motivo desde la última llamada, para el volcado detallado.</summary>
        public readonly List<string> Log = new List<string>();
        /// <summary>Soldado cuyas decisiones se registran en <see cref="Log"/>; -1 ninguno, -2 todos.</summary>
        public int Follow = -1;

        public BotWatch(Simulation sim)
        {
            this.sim = sim;
            tracks = new Track[sim.Soldiers.Length];
            squadOf = new Squad[sim.Soldiers.Length];
            for (int i = 0; i < tracks.Length; i++) tracks[i] = new Track();
            foreach (Squad q in sim.Squads)
            {
                foreach (Soldier m in q.Members) squadOf[m.Id] = q;
            }
            nextSample = sim.Tick;
        }

        public Simulation Simulation { get { return sim; } }
        public Track Of(int id) { return tracks[id]; }
        public Squad SquadOf(int id) { return squadOf[id]; }

        public static bool Traveling(BotAction a)
        {
            return a == BotAction.Advance || a == BotAction.Investigate || a == BotAction.TakeCover || a == BotAction.Withdraw;
        }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = ax - bx, dy = ay - by;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static bool Watched(Soldier s)
        {
            return s.Alive && s.ControllerId == Soldier.AiController && s.Riding < 0;
        }

        /// <summary>Llamar después de cada <c>Simulation.Step</c> (o una vez por fotograma en el juego).</summary>
        public void Observe()
        {
            int tick = sim.Tick;
            foreach (Soldier s in sim.Soldiers)
            {
                Track t = tracks[s.Id];
                if (!s.Alive)
                {
                    if (t.Seen) CloseAll(t, s, tick);
                    for (int k = 0; k < t.Closed.Length; k++) t.Closed[k] = null;
                    t.Seen = false;
                    continue;
                }
                string reason = s.Mind.Reason ?? "";
                if (!t.Seen)
                {
                    t.Seen = true;
                    t.Action = s.Mind.Action;
                    t.Reason = reason;
                    t.FromAction = s.Mind.Action;
                    t.FromReason = "";
                    t.ChangedTick = tick;
                    t.AnchorX = s.X;
                    t.AnchorY = s.Y;
                    t.AnchorTick = tick;
                    t.RingCount = 0;
                    continue;
                }
                if (s.Mind.Action != t.Action)
                {
                    if (Follow == -2 || Follow == s.Id)
                        Log.Add(Clock(tick) + " bot " + s.Id + ": " + ActionNames[(int)t.Action] + " -> " + ActionNames[(int)s.Mind.Action] + " · " + reason
                            + " (antes: " + t.Reason + ", " + Seconds(tick - t.ChangedTick) + " s)");
                    t.FromAction = t.Action;
                    t.FromReason = t.Reason;
                    t.Action = s.Mind.Action;
                    t.ChangedTick = tick;
                    t.Changes++;
                }
                else if (reason != t.Reason && (Follow == -2 || Follow == s.Id))
                {
                    Log.Add(Clock(tick) + " bot " + s.Id + ": " + ActionNames[(int)t.Action] + " · motivo " + t.Reason + " -> " + reason);
                }
                t.Reason = reason;
                if (Distance(s.X, s.Y, t.AnchorX, t.AnchorY) > StillRadius)
                {
                    t.AnchorX = s.X;
                    t.AnchorY = s.Y;
                    t.AnchorTick = tick;
                }
            }
            if (tick < nextSample) return;
            nextSample = tick - tick % Simulation.TicksPerSecond + Simulation.TicksPerSecond;
            Sample(tick);
        }

        private void Sample(int tick)
        {
            Soldier[] all = sim.Soldiers;
            for (int i = 0; i < all.Length; i++)
            {
                Soldier s = all[i];
                Track t = tracks[i];
                if (!s.Alive) continue;
                // Anillo de posiciones de un segundo.
                if (t.RingCount <= LoopWindow) t.RingCount++;
                else
                {
                    Array.Copy(t.RingX, 1, t.RingX, 0, LoopWindow);
                    Array.Copy(t.RingY, 1, t.RingY, 0, LoopWindow);
                }
                t.RingX[t.RingCount - 1] = s.X;
                t.RingY[t.RingCount - 1] = s.Y;
                int crowd = 0;
                for (int j = 0; j < all.Length; j++)
                {
                    Soldier o = all[j];
                    if (j == i || !o.Alive || o.Side != s.Side || o.Riding >= 0) continue;
                    if (Distance(s.X, s.Y, o.X, o.Y) < CrowdRadius) crowd++;
                }
                t.Crowd = crowd;
                bool watched = Watched(s);
                bool stuck = watched && Traveling(s.Mind.Action) && Distance(s.X, s.Y, s.Mind.GoalX, s.Mind.GoalY) > StuckGoal
                    && tick - t.AnchorTick >= StuckSeconds * Simulation.TicksPerSecond;
                Mark(t, 0, stuck, s, tick, t.AnchorTick, 0);
                double path = PathLength(t);
                bool loop = watched && Traveling(s.Mind.Action) && t.RingCount == LoopWindow + 1 && path >= LoopPath
                    && Distance(t.RingX[0], t.RingY[0], s.X, s.Y) <= LoopNet;
                Mark(t, 1, loop, s, tick, tick - LoopWindow * Simulation.TicksPerSecond, (int)Math.Round(path));
                Mark(t, 2, watched && crowd >= CrowdCount, s, tick, tick, crowd);
            }
        }

        public static readonly string[] KindNames = { "parado", "vueltas", "agrupado" };

        /// <summary>Abre el episodio con el estado del momento en que empieza; lo cierra cuando deja de cumplirse.</summary>
        private void Mark(Track t, int kind, bool on, Soldier s, int tick, int start, int extra)
        {
            Episode e = t.Open[kind];
            if (on)
            {
                Episode last = t.Closed[kind];
                if (e == null && last != null && tick - last.EndTick <= 2 * Simulation.TicksPerSecond)
                {
                    Episodes.Remove(last);
                    t.Closed[kind] = null;
                    t.Open[kind] = e = last;
                }
                // Sin solaparse con el anterior del mismo tipo.
                if (last != null) start = Math.Max(start, last.EndTick);
                if (e == null)
                {
                    e = new Episode();
                    e.Kind = KindNames[kind];
                    e.Soldier = s.Id;
                    e.Side = s.Side;
                    e.StartTick = start;
                    e.X = s.X;
                    e.Y = s.Y;
                    e.GoalX = s.Mind.GoalX;
                    e.GoalY = s.Mind.GoalY;
                    e.Action = s.Mind.Action;
                    e.Reason = s.Mind.Reason ?? "";
                    t.Open[kind] = e;
                }
                e.EndTick = tick;
                e.Extra = Math.Max(e.Extra, extra);
                return;
            }
            if (e != null) Close(t, kind, tick);
        }

        private void Close(Track t, int kind, int tick)
        {
            Episode e = t.Open[kind];
            t.Open[kind] = null;
            if (e == null) return;
            e.EndTick = tick;
            t.Closed[kind] = e;
            if (kind == 2 && e.EndTick - e.StartTick < CrowdSeconds * Simulation.TicksPerSecond) return;
            Episodes.Add(e);
        }

        private void CloseAll(Track t, Soldier s, int tick)
        {
            for (int k = 0; k < t.Open.Length; k++) Close(t, k, tick);
        }

        /// <summary>Cierra los episodios abiertos al acabar la partida.</summary>
        public void Finish()
        {
            foreach (Soldier s in sim.Soldiers) CloseAll(tracks[s.Id], s, sim.Tick);
        }

        private static double PathLength(Track t)
        {
            double sum = 0.0;
            for (int k = 1; k < t.RingCount; k++) sum += Distance(t.RingX[k - 1], t.RingY[k - 1], t.RingX[k], t.RingY[k]);
            return sum;
        }

        public int StillSeconds(int id)
        {
            return (sim.Tick - tracks[id].AnchorTick) / Simulation.TicksPerSecond;
        }

        /// <summary>Enemigos que ve ahora mismo y que recuerda (sin verlos).</summary>
        public static void Perceived(Soldier s, out int visible, out int remembered)
        {
            visible = 0;
            remembered = 0;
            Knowledge k = s.Knowledge;
            for (int e = 0; e < k.Tick.Length; e++)
            {
                if (k.Tick[e] < 0) continue;
                if (k.Visible[e]) visible++;
                else remembered++;
            }
        }

        private static string F(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        private static string Seconds(int ticks) { return (ticks / (double)Simulation.TicksPerSecond).ToString("0.0", CultureInfo.InvariantCulture); }
        public static string Clock(int tick) { return "t=" + Seconds(tick) + "s"; }

        private string Order(Squad q)
        {
            if (q == null) return "sin escuadra";
            string sector = q.SectorIndex >= 0 && q.SectorIndex < sim.World.Sectors.Length ? sim.World.Sectors[q.SectorIndex].Name : "ninguno";
            string mode = q.Holding ? "sostiene" : q.Following ? "sigue al jefe" : q.Regrouping ? "se reorganiza" : q.Committed ? "asalto general"
                : !q.RallyReached ? "reunión" : "ataque";
            return "escuadra " + q.Side + "." + q.Index + " → " + sector + " (" + mode + ")";
        }

        /// <summary>Lo que percibe: a cuántos ve, a cuántos recuerda y su objetivo, con distancia y antigüedad.</summary>
        public string Perception(Soldier s)
        {
            int visible, remembered;
            Perceived(s, out visible, out remembered);
            string text = "ve " + visible + " · recuerda " + remembered;
            int t = s.Mind.Target;
            if (t >= 0 && t < s.Knowledge.Tick.Length && s.Knowledge.Tick[t] >= 0)
            {
                text += " · objetivo " + t + " a " + F(Distance(s.X, s.Y, s.Knowledge.X[t], s.Knowledge.Y[t])) + " m"
                    + (s.Knowledge.Visible[t] ? " (a la vista)" : " (visto hace " + Seconds(sim.Tick - s.Knowledge.Tick[t]) + " s)");
            }
            return text;
        }

        /// <summary>Lo que se ha notado raro ahora mismo, o vacío.</summary>
        public string Warnings(Soldier s)
        {
            Track t = tracks[s.Id];
            string w = "";
            if (t.Open[0] != null) w += " ¡PARADO " + Seconds(sim.Tick - t.Open[0].StartTick) + " s!";
            if (t.Open[1] != null) w += " ¡VUELTAS!";
            if (t.Open[2] != null && sim.Tick - t.Open[2].StartTick >= CrowdSeconds * Simulation.TicksPerSecond) w += " ¡AGRUPADO con " + t.Crowd + "!";
            return w;
        }

        /// <summary>Una línea corta para encima de la cabeza del bot.</summary>
        public string Short(Soldier s)
        {
            int visible, remembered;
            Perceived(s, out visible, out remembered);
            return ActionNames[(int)s.Mind.Action] + ": " + s.Mind.Reason + " · ve " + visible
                + (StillSeconds(s.Id) >= 3 ? " · quieto " + StillSeconds(s.Id) + " s" : "") + Warnings(s);
        }

        /// <summary>Descripción completa, en varias líneas, de un bot.</summary>
        public string Describe(Soldier s)
        {
            Track t = tracks[s.Id];
            BotMind m = s.Mind;
            string goal = Traveling(m.Action) ? "destino (" + F(m.GoalX) + ", " + F(m.GoalY) + ") a " + F(Distance(s.X, s.Y, m.GoalX, m.GoalY)) + " m · ruta "
                + Math.Max(0, m.Path.Length - m.PathIndex) + " casillas" : "sin destino de viaje";
            return "bot " + s.Id + " · bando " + s.Side + " · " + s.Role + " · (" + F(s.X) + ", " + F(s.Y) + ") · salud " + (int)s.Health
                + " · carácter " + F(s.Temper) + " · moral " + F(s.Morale) + " · supresión " + F(s.Suppression) + "\n"
                + "  estado: " + ActionNames[(int)m.Action] + " desde hace " + Seconds(sim.Tick - t.ChangedTick) + " s · motivo: " + m.Reason + "\n"
                + "  último cambio: " + ActionNames[(int)t.FromAction] + " -> " + ActionNames[(int)m.Action] + (t.FromReason.Length > 0 ? " (venía de: " + t.FromReason + ")" : "")
                + " · cambios " + t.Changes + "\n"
                + "  orden: " + Order(squadOf[s.Id]) + " · " + goal + "\n"
                + "  percibe: " + Perception(s) + "\n"
                + "  quieto " + StillSeconds(s.Id) + " s · compañeros a menos de 2 m " + t.Crowd + Warnings(s);
        }

        /// <summary>Cabecera y fila del volcado en tabla del modo sin interfaz.</summary>
        public const string RowHeader = "t_s;bot;bando;accion;motivo;desde_s;anterior;motivo_anterior;x;y;destino_x;destino_y;a_destino;ve;recuerda;objetivo;quieto_s;agrupados;orden;alerta";

        public string Row(Soldier s)
        {
            Track t = tracks[s.Id];
            BotMind m = s.Mind;
            int visible, remembered;
            Perceived(s, out visible, out remembered);
            return Seconds(sim.Tick) + ";" + s.Id + ";" + s.Side + ";" + ActionNames[(int)m.Action] + ";" + Clean(m.Reason) + ";" + Seconds(sim.Tick - t.ChangedTick)
                + ";" + ActionNames[(int)t.FromAction] + ";" + Clean(t.FromReason) + ";" + F(s.X) + ";" + F(s.Y) + ";" + F(m.GoalX) + ";" + F(m.GoalY)
                + ";" + (Traveling(m.Action) ? F(Distance(s.X, s.Y, m.GoalX, m.GoalY)) : "-") + ";" + visible + ";" + remembered + ";" + m.Target
                + ";" + StillSeconds(s.Id) + ";" + t.Crowd + ";" + Clean(Order(squadOf[s.Id])) + ";" + Clean(Warnings(s).Trim());
        }

        private static string Clean(string text) { return (text ?? "").Replace(';', ','); }
    }
}
