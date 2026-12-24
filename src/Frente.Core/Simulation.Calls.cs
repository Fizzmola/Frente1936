using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Una nube de humo: tapa la vista de unos y de otros mientras dura.</summary>
    public sealed class SmokeCloud
    {
        public const double Radius = 7.0;
        public const int LastTicks = 32 * Simulation.TicksPerSecond;
        /// <summary>Tarda en espesar y se deshace al final: entonces ya no tapa.</summary>
        public const int GrowTicks = 3 * Simulation.TicksPerSecond;

        public double X;
        public double Y;
        public int From;

        public bool Thick(int tick) { return tick >= From + GrowTicks && tick < From + LastTicks - GrowTicks; }

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            From = c.Whole(From);
        }
    }

    /// <summary>Una bengala colgada de su paracaídas: a su alrededor se ve como de día.</summary>
    public sealed class SignalFlare
    {
        public const double Radius = 60.0;
        public const int LastTicks = 28 * Simulation.TicksPerSecond;
        public double X;
        public double Y;
        public int From;

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            From = c.Whole(From);
        }
    }

    /// <summary>
    /// Hora y tiempo de la partida, y los apoyos que pide un oficial: mortero, humo, pasada de avión y bengala. Cada
    /// bando tiene su espera por apoyo. Son reglas de juego con números de equilibrio, no procedimientos reales.
    /// </summary>
    public sealed partial class Simulation
    {
        public static readonly string[] WeatherNames = { "Tarde despejada", "Niebla de valle", "Lluvia", "Amanecer", "Noche" };
        /// <summary>Parte del alcance normal a la que ven los bots con cada tiempo.</summary>
        public static readonly double[] WeatherSight = { 1.0, 0.6, 0.78, 0.92, 0.5 };

        public const int CallMortar = 1;
        public const int CallSmoke = 2;
        public const int CallPlane = 3;
        public const int CallFlare = 4;
        public static readonly string[] CallNames = { "", "Mortero", "Humo", "Pasada de avión", "Bengala" };
        /// <summary>Espera del bando tras pedir cada apoyo, en segundos.</summary>
        public static readonly int[] CallWait = { 0, 80, 50, 210, 40 };
        public const double CallRange = 190.0;
        /// <summary>Largo de la hilera de bombas de una pasada, en metros.</summary>
        public const double PlaneRun = 56.0;
        public const int PlaneDelay = 7 * TicksPerSecond;
        private const double CallSafe = 26.0;

        public readonly List<SmokeCloud> Smokes = new List<SmokeCloud>();
        public readonly List<SignalFlare> Flares = new List<SignalFlare>();
        /// <summary>Paso en que cada bando vuelve a tener cada apoyo.</summary>
        private readonly int[] callReady = new int[10];

        public bool CallsEnabled { get { return Config.Calls; } }

        public static bool CanCall(Soldier s)
        {
            return s.Kind == Arsenal.Officer || s.Role == Role.Leader;
        }

        /// <summary>Segundos que faltan para que ese bando pueda volver a pedirlo.</summary>
        public int CallLeft(int side, int call)
        {
            return Math.Max(0, callReady[side * 5 + call] - Tick + TicksPerSecond - 1) / TicksPerSecond;
        }

        /// <summary>"" si puede pedir ese apoyo sobre ese punto; si no, el motivo.</summary>
        public string CallProblem(Soldier s, int call, double x, double y)
        {
            if (!Config.Calls || call < 1 || call > 4) return "no hay apoyos en esta partida";
            if (!s.Alive || !CanCall(s)) return "solo un oficial o jefe de escuadra";
            if (CallLeft(s.Side, call) > 0) return "disponible en " + CallLeft(s.Side, call) + " s";
            if (x < 0.0 || y < 0.0 || x > World.Width || y > World.Height) return "fuera del mapa";
            double d = Distance(s.X, s.Y, x, y);
            if (d > CallRange) return "demasiado lejos";
            if ((call == CallMortar || call == CallPlane) && d < 25.0) return "demasiado cerca";
            return "";
        }

        private void Call(Soldier s, int call, double x, double y)
        {
            if (CallProblem(s, call, x, y).Length > 0) return;
            callReady[s.Side * 5 + call] = Tick + CallWait[call] * TicksPerSecond;
            Metrics.Calls++;
            Events.Add(new GameEvent(Tick, GameEvent.SupportCalled, s.Id, call, x, y));
            if (call == CallMortar)
            {
                for (int k = 0; k < 6; k++)
                {
                    double a = rng.NextDouble() * 2.0 * Math.PI, off = Math.Sqrt(rng.NextDouble()) * 9.0;
                    Drop(s, x + Math.Cos(a) * off, y + Math.Sin(a) * off, Tick + (5 + k) * TicksPerSecond + k * 7);
                }
            }
            else if (call == CallSmoke)
            {
                double d = Math.Max(1.0, Distance(s.X, s.Y, x, y)), ux = (x - s.X) / d, uy = (y - s.Y) / d;
                // Una cortina de través, no un montón.
                for (int k = -1; k <= 1; k++) Smokes.Add(new SmokeCloud { X = x - uy * k * 9.0, Y = y + ux * k * 9.0, From = Tick + 40 + (k + 1) * 8 });
            }
            else if (call == CallPlane)
            {
                double d = Math.Max(1.0, Distance(s.X, s.Y, x, y)), ux = (x - s.X) / d, uy = (y - s.Y) / d;
                // Entra de través a la vista del oficial, así la hilera no camina hacia los suyos.
                for (int k = 0; k < 7; k++)
                {
                    double along = (k / 6.0 - 0.5) * PlaneRun;
                    Drop(s, x - uy * along + rng.NextCentered() * 3.0, y + ux * along + rng.NextCentered() * 3.0, Tick + PlaneDelay + k * 5);
                }
            }
            else Flares.Add(new SignalFlare { X = x, Y = y, From = Tick + 30 });
        }

        private void Drop(Soldier s, double x, double y, int land)
        {
            Grenade g = new Grenade { Shell = true, Owner = s.Id, Side = s.Side };
            g.X = Math.Max(0.5, Math.Min(World.Width - 0.5, x));
            g.Y = Math.Max(0.5, Math.Min(World.Height - 0.5, y));
            g.FromX = g.X;
            g.FromY = g.Y;
            g.ThrowTick = land - 40;
            g.LandTick = land;
            Grenades.Add(g);
        }

        private void UpdateCalls()
        {
            foreach (Soldier s in Soldiers)
            {
                if (s.Intent.Call == 0) continue;
                if (s.Alive) Call(s, s.Intent.Call, s.Intent.CallX, s.Intent.CallY);
                s.Intent.Call = 0;
            }
            for (int i = Smokes.Count - 1; i >= 0; i--) if (Tick >= Smokes[i].From + SmokeCloud.LastTicks) Smokes.RemoveAt(i);
            for (int i = Flares.Count - 1; i >= 0; i--) if (Tick >= Flares[i].From + SignalFlare.LastTicks) Flares.RemoveAt(i);
            if (!Config.Calls || Tick % 40 != 0) return;
            foreach (Soldier s in Soldiers) if (Bot(s) && CanCall(s) && s.Riding < 0) BotCall(s);
        }

        /// <summary>
        /// Un oficial bot pide apoyo solo con lo que sabe: enemigos recordados hace poco, juntos y lejos de los suyos.
        /// Humo si su escuadra ataca al descubierto; bengala si es de noche y ha oído a alguien.
        /// </summary>
        private void BotCall(Soldier s)
        {
            Knowledge k = s.Knowledge;
            int best = -1, crowd = 0, any = -1;
            for (int e = 0; e < k.Tick.Length; e++)
            {
                if (k.Tick[e] < 0 || Tick - k.Tick[e] > 160 || k.Confidence[e] < 0.3) continue;
                double d = Distance(s.X, s.Y, k.X[e], k.Y[e]);
                if (d < 30.0 || d > CallRange) continue;
                any = e;
                int n = 0;
                for (int o = 0; o < k.Tick.Length; o++)
                    if (k.Tick[o] >= 0 && Tick - k.Tick[o] < 200 && Distance(k.X[e], k.Y[e], k.X[o], k.Y[o]) < 14.0) n++;
                if (n > crowd) { crowd = n; best = e; }
            }
            if (any < 0) return;
            if (Config.Weather == 4 && CallLeft(s.Side, CallFlare) == 0) { Ask(s, CallFlare, k.X[any], k.Y[any]); return; }
            if (crowd >= 4 && CallLeft(s.Side, CallPlane) == 0 && Clear(s, k.X[best], k.Y[best], CallSafe + PlaneRun / 2.0)) { Ask(s, CallPlane, k.X[best], k.Y[best]); return; }
            if (crowd >= 2 && CallLeft(s.Side, CallMortar) == 0 && !World.Covered(k.X[best], k.Y[best]) && Clear(s, k.X[best], k.Y[best], CallSafe)) { Ask(s, CallMortar, k.X[best], k.Y[best]); return; }
            Squad q = SquadOf(s);
            if (q.InContact && q.SectorIndex >= 0 && World.Sectors[q.SectorIndex].Owner != s.Side && s.Mind.Action == BotAction.Advance && CallLeft(s.Side, CallSmoke) == 0)
            {
                double d = Distance(s.X, s.Y, k.X[any], k.Y[any]);
                if (d > 38.0) Ask(s, CallSmoke, s.X + (k.X[any] - s.X) * 0.6, s.Y + (k.Y[any] - s.Y) * 0.6);
            }
        }

        private void Ask(Soldier s, int call, double x, double y)
        {
            Call(s, call, x, y);
        }

        private bool Clear(Soldier s, double x, double y, double reach)
        {
            foreach (Soldier o in Soldiers) if (o.Side == s.Side && o.Alive && Distance(o.X, o.Y, x, y) < reach) return false;
            return true;
        }

        /// <summary>Si el humo corta la línea entre esos dos puntos.</summary>
        public bool Smoked(double ax, double ay, double bx, double by)
        {
            for (int i = 0; i < Smokes.Count; i++)
            {
                SmokeCloud c = Smokes[i];
                if (!c.Thick(Tick)) continue;
                double dx = bx - ax, dy = by - ay, n = dx * dx + dy * dy;
                double t = n < 0.01 ? 0.0 : Math.Max(0.0, Math.Min(1.0, ((c.X - ax) * dx + (c.Y - ay) * dy) / n));
                double px = ax + dx * t - c.X, py = ay + dy * t - c.Y;
                const double thick = SmokeCloud.Radius * 0.85;
                if (px * px + py * py < thick * thick) return true;
            }
            return false;
        }

        /// <summary>Si una bengala alumbra ese punto.</summary>
        public bool Lit(double x, double y)
        {
            foreach (SignalFlare f in Flares) if (Tick >= f.From && Distance(f.X, f.Y, x, y) < SignalFlare.Radius) return true;
            return false;
        }

        private void SyncCalls(StateCodec c)
        {
            c.Wholes(callReady);
            int smokes = c.Whole(Smokes.Count), flares = c.Whole(Flares.Count);
            if (!c.Writing())
            {
                Smokes.Clear();
                Flares.Clear();
                for (int i = 0; i < smokes && i < 64; i++) Smokes.Add(new SmokeCloud());
                for (int i = 0; i < flares && i < 64; i++) Flares.Add(new SignalFlare());
            }
            foreach (SmokeCloud s in Smokes) s.Sync(c);
            foreach (SignalFlare f in Flares) f.Sync(c);
        }
    }
}
