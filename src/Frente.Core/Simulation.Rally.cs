using System;

namespace Frente.Core
{
    /// <summary>Punto de reaparición que levanta un Ingeniero: una tienda con cajas. Uno por bando.</summary>
    public sealed class RallyPost
    {
        public bool Up;
        public double X;
        public double Y;
        public int BuiltTick;
        /// <summary>Pasos seguidos con un enemigo encima.</summary>
        public int Trampled;
        /// <summary>Refuerzos que aún puede recibir antes de quedarse sin material.</summary>
        public int Left;

        public void Sync(StateCodec c)
        {
            Up = c.Flag(Up);
            X = c.Real(X);
            Y = c.Real(Y);
            BuiltTick = c.Whole(BuiltTick);
            Trampled = c.Whole(Trampled);
            Left = c.Whole(Left);
        }
    }

    /// <summary>
    /// El Ingeniero monta un puesto cerca del frente y los refuerzos entran por él en vez de desde la base. El enemigo lo
    /// deshace con una granada o llegando hasta él unos segundos; con enemigos al lado no entra nadie, y tras
    /// <see cref="RallyStock"/> entradas se agota: sin ese límite, medido en Arén, el defensor volvía sin fin.
    /// </summary>
    public sealed partial class Simulation
    {
        public const double RallyReach = 1.6;
        public const double RallyQuiet = 28.0;
        public const int RallyStock = 16;
        public const double RallyOverrun = 9.0;
        public const int RallyTrample = 3 * TicksPerSecond;
        public const int RallyWait = 45 * TicksPerSecond;
        public readonly RallyPost[] Rallies = { new RallyPost(), new RallyPost() };

        /// <summary>"" si puede montarlo aquí; si no, el motivo para enseñárselo al jugador.</summary>
        public string RallyProblem(Soldier s)
        {
            if (!s.Alive || s.Riding >= 0 || s.Kind != Arsenal.Engineer) return "solo un Ingeniero a pie";
            RallyPost r = Rallies[s.Side];
            if (r.BuiltTick > 0 && Tick - r.BuiltTick < RallyWait) return "espera para montar otro";
            if (s.Speed > 0.5) return "quieto";
            if (World.Covered(s.X, s.Y)) return "a cielo abierto";
            if (EnemyNear(s.Side, s.X, s.Y, RallyQuiet)) return "enemigos cerca";
            foreach (Sector q in World.Sectors) if (q.Owner != s.Side && Distance(q.X, q.Y, s.X, s.Y) < q.Radius + 8.0) return "demasiado cerca del objetivo";
            return "";
        }

        private bool EnemyNear(int side, double x, double y, double reach)
        {
            foreach (Soldier o in Soldiers)
                if (o.Side != side && o.Alive && !o.Surrendered && Distance(o.X, o.Y, x, y) < reach) return true;
            return false;
        }

        private void BuildRally(Soldier s)
        {
            if (RallyProblem(s).Length > 0) return;
            RallyPost r = Rallies[s.Side];
            r.Up = true;
            r.X = s.X;
            r.Y = s.Y;
            r.BuiltTick = Tick;
            r.Trampled = 0;
            r.Left = RallyStock;
            Metrics.RalliesBuilt++;
            Events.Add(new GameEvent(Tick, GameEvent.RallyBuilt, s.Id, s.Side, r.X, r.Y));
        }

        private void BreakRally(int side, int by)
        {
            RallyPost r = Rallies[side];
            if (!r.Up) return;
            r.Up = false;
            Metrics.RalliesLost++;
            Events.Add(new GameEvent(Tick, GameEvent.RallyLost, by, side, r.X, r.Y));
        }

        private void BlastRallies(Grenade g)
        {
            for (int side = 0; side < 2; side++)
                if (Rallies[side].Up && Distance(Rallies[side].X, Rallies[side].Y, g.X, g.Y) < (g.Shell ? 5.0 : 3.0)) BreakRally(side, g.Owner);
        }

        private void UpdateRallies()
        {
            for (int side = 0; side < 2; side++)
            {
                RallyPost r = Rallies[side];
                if (!r.Up) continue;
                Soldier enemy = null;
                foreach (Soldier o in Soldiers) if (o.Side != side && o.Alive && !o.Surrendered && Distance(o.X, o.Y, r.X, r.Y) < RallyOverrun && !World.InsideHouse(o.X, o.Y)) enemy = o;
                r.Trampled = enemy == null ? 0 : r.Trampled + 1;
                if (r.Trampled >= RallyTrample) BreakRally(side, enemy.Id);
            }
            if (Tick % 40 == 0) foreach (Soldier s in Soldiers) if (Bot(s) && s.Kind == Arsenal.Engineer && FieldKits) PlaceBotRally(s);
        }

        /// <summary>Un Ingeniero bot lo monta al llegar a unos 50 m del objetivo, si el que hay queda mucho más lejos.</summary>
        private void PlaceBotRally(Soldier s)
        {
            Squad q = SquadOf(s);
            if (q.SectorIndex < 0 || s.Riding >= 0) return;
            Sector goal = World.Sectors[q.SectorIndex];
            double d = Distance(s.X, s.Y, goal.X, goal.Y);
            if (d < 30.0 || d > 80.0) return;
            RallyPost r = Rallies[s.Side];
            if (r.Up && Distance(r.X, r.Y, goal.X, goal.Y) < d + 40.0) return;
            double speed = s.Speed;
            s.Speed = 0.0;
            BuildRally(s);
            s.Speed = speed;
        }

        /// <summary>Lleva al recién reaparecido al puesto de su bando. Falso si no hay o no es seguro.</summary>
        public bool EnterByRally(Soldier s)
        {
            RallyPost r = Rallies[s.Side];
            if (!r.Up || EnemyNear(s.Side, r.X, r.Y, RallyQuiet)) return false;
            for (int k = 0; k < 24; k++)
            {
                double a = (k + s.Id) * 2.399963, d = 1.8 + k * 0.18, x = r.X + Math.Cos(a) * d, y = r.Y + Math.Sin(a) * d;
                if (Collides(x, y) || !World.WalkableLine(r.X, r.Y, x, y)) continue;
                bool taken = false;
                foreach (Soldier o in Soldiers) taken |= o != s && o.Alive && Distance(o.X, o.Y, x, y) < 0.8;
                if (taken) continue;
                s.X = x;
                s.Y = y;
                Metrics.RallySpawns++;
                if (--r.Left <= 0) r.Up = false;
                return true;
            }
            return false;
        }

        private void SyncModern(StateCodec c)
        {
            foreach (RallyPost r in Rallies) r.Sync(c);
            SyncCalls(c);
            int count = c.Whole(World.Vehicles.Length);
            for (int i = 0; i < count; i++) (i < World.Vehicles.Length ? World.Vehicles[i] : new Vehicle(i, 0, 0, 0, 0)).SyncArmor(c);
        }
    }
}
