using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Tiempo de la partida. Cambia lo que se ve y lo que tarda en apagarse un fuego, igual para los dos bandos.</summary>
    public static class Weather
    {
        public const int Clear = 0, Rain = 1, Fog = 2, Dusk = 3, Night = 4;
        /// <summary>Palabras de la orden 'clima' del escenario y nombres para los menús, en el mismo orden.</summary>
        public static readonly string[] Keys = { "despejado", "lluvia", "niebla", "atardecer", "noche" };
        public static readonly string[] Names = { "Despejado", "Lluvia", "Niebla", "Atardecer", "Noche" };
        private static readonly double[] sight = { 1.0, 0.85, 0.6, 0.92, 0.65 };
        private static readonly double[] hearing = { 1.0, 0.75, 0.9, 1.0, 1.0 };

        /// <summary>Parte del alcance de la vista y del oído de los bots que queda con ese tiempo.</summary>
        public static double Sight(int weather) { return sight[weather]; }
        public static double Hearing(int weather) { return hearing[weather]; }
    }

    /// <summary>Punto de reunión de una escuadra: por él entran los refuerzos mientras esté tranquilo y le queden salidas.</summary>
    public sealed class Rally
    {
        public const int WorkTicks = 5 * Simulation.TicksPerSecond;
        public const int UsesWhenBuilt = 12;
        public const double Reach = 2.6;
        public int Side, Squad, Progress, Uses, Since;
        /// <summary>Bot al que le ha tocado levantarlo, o -1.</summary>
        public int Builder = -1;
        public double X, Y;

        public bool Built { get { return Progress >= WorkTicks; } }

        public void Sync(StateCodec c)
        {
            Side = c.Whole(Side);
            Squad = c.Whole(Squad);
            Progress = c.Whole(Progress);
            Uses = c.Whole(Uses);
            Since = c.Whole(Since);
            Builder = c.Whole(Builder);
            X = c.Real(X);
            Y = c.Real(Y);
        }
    }

    /// <summary>Casa ardiendo: pierde aguante hasta que se apaga o se viene abajo.</summary>
    public sealed class HouseFire
    {
        public const int BurnTicks = 80 * Simulation.TicksPerSecond;
        public const int Most = 10;
        public int House, Since, Until, Owner;

        public void Sync(StateCodec c)
        {
            House = c.Whole(House);
            Since = c.Whole(Since);
            Until = c.Whole(Until);
            Owner = c.Whole(Owner);
        }
    }

    /// <summary>
    /// Lo que solo tienen los mapas v2 (orden 'v2' del escenario): deslizarse, apoyar el arma, arrastrar y levantar a un
    /// compañero, puntos de reunión, casas que arden y tiempo que cambia lo que se ve. En los demás mapas nada de esto existe
    /// y la partida sale idéntica a la de antes, número a número.
    /// </summary>
    public sealed partial class Simulation
    {
        public readonly bool Modern;
        public readonly int Climate;

        // ---- deslizarse ----------------------------------------------------

        public const int SlideTicks = 14;
        private const int SlideRest = 24;
        private const double SlideFast = 7.0, SlideSlow = 2.2;

        public bool Sliding(Soldier s) { return Tick - s.SlideTick < SlideTicks; }

        /// <summary>A la carrera, agacharse es tirarse: sigue recto y cada vez más despacio.</summary>
        private void TrySlide(Soldier s)
        {
            if (!Modern || !s.Running || s.Winded || Airborne(s) || CarriesHeavy(s) || s.Dragging >= 0 || Tick - s.SlideTick < SlideTicks + SlideRest) return;
            double n = Math.Sqrt(s.Intent.MoveX * s.Intent.MoveX + s.Intent.MoveY * s.Intent.MoveY);
            if (n < 0.3) return;
            s.SlideTick = Tick;
            s.SlideX = s.Intent.MoveX / n;
            s.SlideY = s.Intent.MoveY / n;
            s.Fatigue = Math.Min(1.0, s.Fatigue + 0.05);
        }

        private double SlideSpeed(Soldier s)
        {
            double t = (Tick - s.SlideTick) / (double)SlideTicks;
            return SlideFast + (SlideSlow - SlideFast) * t * t;
        }

        // ---- apoyar el arma ------------------------------------------------

        /// <summary>Quieto y apuntando con algo delante en que apoyarse, o tumbado: el arma pesa menos y se va menos.</summary>
        public bool Rested(Soldier s)
        {
            if (!Modern || !s.Alive || s.Riding >= 0 || s.Speed > 0.3 || !s.Intent.Aim || s.Weapon.Sidearm || Airborne(s) || Sliding(s)) return false;
            return s.Prone || World.CoverAgainst(s.X, s.Y, s.X + s.LookX * 30.0, s.Y + s.LookY * 30.0) > 0;
        }

        // ---- compañeros caídos ---------------------------------------------

        /// <summary>Lo que aguanta como mucho un caído al que arrastran o curan.</summary>
        public const int BleedTicks = 30 * TicksPerSecond;
        /// <summary>Levantar a alguien de la escuadra sin ser sanitario: el doble de lento y queda peor.</summary>
        public const int MateReviveDuration = 6 * TicksPerSecond;
        private const double DragSpeed = 1.3, DragReach = 1.7;

        public int ReviveTicks(Soldier healer) { return Modern && !healer.IsMedic ? MateReviveDuration : ReviveDuration; }

        /// <summary>Compañero caído al que se puede agarrar, o null.</summary>
        public Soldier DragTarget(Soldier s)
        {
            if (!Modern || !s.Alive || s.Riding >= 0 || s.ControllerId == Soldier.AiController) return null;
            Soldier best = null;
            double nearest = DragReach * DragReach;
            foreach (Soldier t in Soldiers)
            {
                if (t == s || t.Side != s.Side || t.Alive || t.DownedAt < 0 || Tick >= t.RespawnTick) continue;
                double d = DistanceSquared(s.X, s.Y, t.X, t.Y);
                // Al que ya lleva no lo suelta por otro que esté más cerca.
                if (t.Id == s.Dragging && d < 9.0) return t;
                if (d >= nearest) continue;
                nearest = d;
                best = t;
            }
            return best;
        }

        /// <summary>Tras andar: el caído va detrás, a un brazo, y no se desangra mientras lo llevan.</summary>
        private void Haul(Soldier s, Soldier body)
        {
            s.Dragging = body.Id;
            double dx = body.X - s.X, dy = body.Y - s.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > 0.9)
            {
                double x = s.X + dx / d * 0.9, y = s.Y + dy / d * 0.9;
                if (!Collides(x, y)) { body.X = x; body.Y = y; }
            }
            Hold(body);
        }

        private void Hold(Soldier body)
        {
            if (Modern && Tick - body.DownedAt < BleedTicks) body.RespawnTick = Math.Max(body.RespawnTick, Tick + 3 * TicksPerSecond);
        }

        // ---- puntos de reunión ---------------------------------------------

        public readonly List<Rally> Rallies = new List<Rally>();
        private const double RallyQuiet = 30.0, RallyFar = 130.0;

        public Rally RallyOf(int side, int squad)
        {
            foreach (Rally r in Rallies) if (r.Side == side && r.Squad == squad) return r;
            return null;
        }

        /// <summary>Por qué no se puede poner ahí un punto de reunión; vacío si se puede.</summary>
        public string RallyProblem(Soldier s)
        {
            if (!Modern) return "en este mapa no hay puntos de reunión";
            if (!s.Alive || s.Riding >= 0) return "hay que estar a pie";
            if (Airborne(s) || World.InsideHouse(s.X, s.Y)) return "hace falta suelo a cielo abierto";
            if (World.SafeZoneAt(s.X, s.Y, s.Side) != null) return "ya estás en la salida";
            for (int e = 0; e < s.Knowledge.Tick.Length; e++)
                if (s.Knowledge.Visible[e] && Distance(s.X, s.Y, s.Knowledge.X[e], s.Knowledge.Y[e]) < RallyQuiet) return "hay enemigos demasiado cerca";
            return "";
        }

        /// <summary>Orden del jugador: «construid aquí». La cumple el ingeniero de la escuadra o, si no hay, quien esté más cerca.</summary>
        public string OrderRally(int controllerId, int soldierId)
        {
            Soldier s = Soldiers[soldierId];
            if (controllerId == Soldier.AiController || s.ControllerId != controllerId || !s.Alive) return "no controlas a ese soldado";
            if (s.Role != Role.Leader && s.Kind != Arsenal.Engineer) return "solo el jefe o el ingeniero";
            string problem = RallyProblem(s);
            if (problem == "") MarkRally(s);
            return problem;
        }

        private void MarkRally(Soldier s)
        {
            Rally old = RallyOf(s.Side, s.SquadIndex);
            if (old != null) Rallies.Remove(old);
            double x = s.X - s.LookX * 0.9, y = s.Y - s.LookY * 0.9;
            if (Collides(x, y)) { x = s.X; y = s.Y; }
            Rallies.Add(new Rally { Side = s.Side, Squad = s.SquadIndex, X = x, Y = y, Since = Tick });
            Events.Add(new GameEvent(Tick, GameEvent.RallyPlaced, s.Id, -1, x, y));
        }

        private void UpdateRallies()
        {
            for (int i = Rallies.Count - 1; i >= 0; i--)
            {
                Rally r = Rallies[i];
                bool lost = r.Built && r.Uses <= 0 || !r.Built && Tick - r.Since > 60 * TicksPerSecond;
                foreach (Soldier s in Soldiers)
                {
                    if (!s.Alive || s.Riding >= 0 || Math.Abs(s.X - r.X) > Rally.Reach || Distance(s.X, s.Y, r.X, r.Y) > Rally.Reach) continue;
                    // Un enemigo lo desbarata con solo llegar a él.
                    if (s.Side != r.Side) { if (Distance(s.X, s.Y, r.X, r.Y) < 1.6 && !s.Surrendered) lost = true; continue; }
                    if (r.Built || s.SquadIndex != r.Squad || s.Speed > 0.5 || s.Intent.Fire) continue;
                    r.Progress += s.Kind == Arsenal.Engineer ? 2 : 1;
                    if (!r.Built) continue;
                    r.Progress = Rally.WorkTicks;
                    r.Uses = Rally.UsesWhenBuilt;
                    r.Builder = -1;
                    Metrics.RalliesBuilt++;
                    Events.Add(new GameEvent(Tick, GameEvent.RallyBuilt, s.Id, -1, r.X, r.Y));
                    break;
                }
                if (!lost) continue;
                if (r.Built) Events.Add(new GameEvent(Tick, GameEvent.RallyLost, r.Side, r.Squad, r.X, r.Y));
                Rallies.RemoveAt(i);
            }
            if (Tick % (10 * TicksPerSecond) == 50) foreach (Squad q in Squads) PlanRally(q);
            foreach (Rally r in Rallies) if (!r.Built && r.Builder < 0) r.Builder = PickBuilder(r);
        }

        /// <summary>El jefe de una escuadra de bots pide uno cuando está lejos del último, con gente cerca y sin nadie a la vista.</summary>
        private void PlanRally(Squad q)
        {
            Soldier lead = null;
            int near = 0;
            foreach (Soldier s in q.Members) if (s.Id == q.LeaderId && s.Alive) lead = s;
            if (lead == null || lead.ControllerId != Soldier.AiController || lead.Surrendered || lead.Riding >= 0 || lead.Suppression > 0.1 || Threatened(lead) || q.TruckPhase != NoTransport) return;
            foreach (Soldier s in q.Members) if (s != lead && s.Alive && s.Riding < 0 && Distance(s.X, s.Y, lead.X, lead.Y) < 30.0) near++;
            Rally old = RallyOf(q.Side, q.Index);
            if (near < 3 || old != null && Distance(old.X, old.Y, lead.X, lead.Y) < RallyFar || RallyProblem(lead) != "") return;
            // Cerca de la salida no gana nada.
            if (Math.Abs(lead.X - World.BaseX[q.Side]) < RallyFar && Math.Abs(lead.Y - (World.Top(q.Side) + World.Bottom(q.Side)) / 2.0) < RallyFar) return;
            MarkRally(lead);
        }

        private int PickBuilder(Rally r)
        {
            int best = -1;
            double least = 45.0;
            foreach (Soldier s in Soldiers)
            {
                if (s.Side != r.Side || s.SquadIndex != r.Squad || !CanWork(s)) continue;
                double d = Distance(s.X, s.Y, r.X, r.Y) - (s.Kind == Arsenal.Engineer ? 25.0 : 0.0);
                if (d >= least) continue;
                least = d;
                best = s.Id;
            }
            return best;
        }

        private bool CanWork(Soldier s)
        {
            return s.Alive && s.ControllerId == Soldier.AiController && s.Riding < 0 && !s.Surrendered && s.Suppression < 0.3 && !s.Mind.Shaken && !Planted(s) && !InTransport(s)
                && !(s.Mind.Target >= 0 && s.Knowledge.Visible[s.Mind.Target]);
        }

        /// <summary>Tras decidir: al que le toca levantar el punto de su escuadra va y se queda hasta acabar.</summary>
        private void WorkOnRally(Soldier s)
        {
            foreach (Rally r in Rallies)
            {
                if (r.Builder != s.Id || r.Built) continue;
                if (!CanWork(s)) { r.Builder = -1; return; }
                if (Distance(s.X, s.Y, r.X, r.Y) > 1.6) brain.TravelTo(s, World, r.X, r.Y, true, Tick);
                else
                {
                    s.Intent.Stop();
                    s.Intent.Crouch = true;
                }
                s.Mind.Reason = "levanta el punto de reunión";
                return;
            }
        }

        /// <summary>Un refuerzo entra por el punto de su escuadra. Falso si no hay, no quedan salidas o hay enemigos encima.</summary>
        public bool JoinRally(Soldier s)
        {
            Rally r = Modern ? RallyOf(s.Side, s.SquadIndex) : null;
            if (r == null || !r.Built || r.Uses <= 0) return false;
            foreach (Soldier o in Soldiers)
                if (o.Side != s.Side && o.Alive && DistanceSquared(o.X, o.Y, r.X, r.Y) < RallyQuiet * RallyQuiet) return false;
            double a = s.Member * 2.39996, d = 1.6 + s.Member * 0.35;
            int cell = World.NearestFree(r.X + Math.Cos(a) * d, r.Y + Math.Sin(a) * d, s.Side == 0 ? 1 : -1, true);
            double x = World.CellX(cell), y = World.CellY(cell);
            if (Collides(x, y) || Distance(x, y, r.X, r.Y) > 12.0) return false;
            r.Uses--;
            s.X = x;
            s.Y = y;
            Metrics.RallySpawns++;
            return true;
        }

        private void BlastRallies(double x, double y, double reach)
        {
            for (int i = Rallies.Count - 1; i >= 0; i--)
            {
                if (Distance(Rallies[i].X, Rallies[i].Y, x, y) > reach) continue;
                if (Rallies[i].Built) Events.Add(new GameEvent(Tick, GameEvent.RallyLost, Rallies[i].Side, Rallies[i].Squad, x, y));
                Rallies.RemoveAt(i);
            }
        }

        // ---- casas que arden -----------------------------------------------

        public readonly List<HouseFire> HouseFires = new List<HouseFire>();
        private double[] heat;

        public bool HouseBurning(int house)
        {
            foreach (HouseFire f in HouseFires) if (f.House == house) return true;
            return false;
        }

        /// <summary>El lanzallamas calienta la casa que toca; con bastante, prende.</summary>
        private void HeatHouse(double x, double y, int owner)
        {
            if (!Modern) return;
            for (int i = 0; i < World.Plantas.Length && i < World.PlantaRuined.Length; i++)
            {
                Planta p = World.Plantas[i];
                if (x < p.X0 - 1.5 || x > p.X1 + 1.5 || y < p.Y0 - 1.5 || y > p.Y1 + 1.5 || World.PlantaRuined[i]) continue;
                if (!p.Contains(x, y) && Polygon.Distance(p.Points, x, y) > 1.5) continue;
                if (heat == null) heat = new double[World.Plantas.Length];
                heat[i] += 1.0;
                if (heat[i] >= (Climate == Weather.Rain ? 30.0 : 16.0)) Kindle(i, owner);
                return;
            }
        }

        private void Kindle(int house, int owner)
        {
            if (!Modern || World.PlantaRuined[house] || HouseBurning(house) || HouseFires.Count >= HouseFire.Most) return;
            // La sillería de la iglesia y las torres no arde.
            string style = World.Plantas[house].Style;
            if (style == "silleria" || style == "campanario") return;
            HouseFires.Add(new HouseFire { House = house, Since = Tick, Until = Tick + (Climate == Weather.Rain ? HouseFire.BurnTicks / 2 : HouseFire.BurnTicks), Owner = owner });
            Planta p = World.Plantas[house];
            Metrics.HousesBurned++;
            Events.Add(new GameEvent(Tick, GameEvent.HouseOnFire, house, owner, (p.X0 + p.X1) / 2.0, (p.Y0 + p.Y1) / 2.0));
        }

        private void UpdateHouseFires()
        {
            for (int i = HouseFires.Count - 1; i >= 0; i--)
            {
                HouseFire f = HouseFires[i];
                if (World.PlantaRuined[f.House] || Tick >= f.Until)
                {
                    HouseFires.RemoveAt(i);
                    if (heat != null) heat[f.House] = 0.0;
                    continue;
                }
                if (Tick % TicksPerSecond != 0) continue;
                // Una casa sana sale de un incendio en pie, con el tejado perdido; la que ya estaba tocada se cae.
                HurtHouse(f.House, World.PlantaHealth(f.House) / 120.0, f.Owner, false);
                if (Tick - f.Since < 6 * TicksPerSecond || World.PlantaRuined[f.House]) continue;
                Planta p = World.Plantas[f.House];
                foreach (Soldier t in Soldiers)
                {
                    if (!t.Alive || t.Riding >= 0 || t.X < p.X0 || t.X > p.X1 || t.Y < p.Y0 || t.Y > p.Y1 || !p.Contains(t.X, t.Y)) continue;
                    t.PendingDamage += 5.0;
                    t.PendingFrom = f.Owner >= 0 ? f.Owner : t.Id;
                    t.Suppression = Math.Max(t.Suppression, 0.5);
                }
            }
        }

        /// <summary>Un bot dentro de una casa que arde lo deja todo y sale a la calle.</summary>
        private bool FleeFire(Soldier s)
        {
            if (HouseFires.Count == 0 || s.Riding >= 0 || s.Surrendered) return false;
            foreach (HouseFire f in HouseFires)
            {
                Planta p = World.Plantas[f.House];
                if (s.X < p.X0 || s.X > p.X1 || s.Y < p.Y0 || s.Y > p.Y1 || !p.Contains(s.X, s.Y)) continue;
                double cx = (p.X0 + p.X1) / 2.0, cy = (p.Y0 + p.Y1) / 2.0, best = double.MaxValue, bx = 0.0, by = 0.0;
                for (int k = 0; k < 12; k++)
                {
                    double a = k * Math.PI / 6.0, r = Math.Max(p.X1 - p.X0, p.Y1 - p.Y0) / 2.0 + 4.0, x = cx + Math.Cos(a) * r, y = cy + Math.Sin(a) * r;
                    if (x < 2.0 || y < 2.0 || x > World.Width - 2.0 || y > World.Height - 2.0 || !World.IsFree(World.CellAt(x, y)) || World.InsideHouse(x, y)) continue;
                    double d = DistanceSquared(s.X, s.Y, x, y);
                    if (d < best) { best = d; bx = x; by = y; }
                }
                if (best == double.MaxValue) return false;
                Undeploy(s);
                brain.TravelTo(s, World, bx, by, true, Tick);
                s.Mind.Reason = "sale de la casa en llamas";
                return true;
            }
            return false;
        }

        private void SyncModern(StateCodec c)
        {
            int points = c.Whole(Rallies.Count), burning = c.Whole(HouseFires.Count);
            if (!c.Writing())
            {
                Rallies.Clear();
                HouseFires.Clear();
                for (int i = 0; i < points && i < 256; i++) Rallies.Add(new Rally());
                for (int i = 0; i < burning && i < HouseFire.Most; i++) HouseFires.Add(new HouseFire());
            }
            foreach (Rally r in Rallies) r.Sync(c);
            foreach (HouseFire f in HouseFires) f.Sync(c);
            // Solo lo templado: casi siempre ninguna casa.
            int warm = 0;
            if (heat != null) foreach (double h in heat) if (h > 0.0) warm++;
            warm = c.Whole(warm);
            if (c.Writing())
            {
                for (int i = 0; heat != null && i < heat.Length; i++) if (heat[i] > 0.0) { c.Whole(i); c.Real(heat[i]); }
                return;
            }
            heat = null;
            for (int k = 0; k < warm; k++)
            {
                int i = c.Whole(0);
                double h = c.Real(0.0);
                if (i < 0 || i >= World.Plantas.Length) continue;
                if (heat == null) heat = new double[World.Plantas.Length];
                heat[i] = h;
            }
        }
    }
}
