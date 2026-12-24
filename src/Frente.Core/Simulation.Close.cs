using System;

namespace Frente.Core
{
    /// <summary>
    /// Combate cercano: asomarse por una esquina, contener la respiración, culatazo, aturdimiento por explosión,
    /// calentamiento de la ametralladora y balas que atraviesan madera. Valores de juego, no reales.
    /// Nada de esto gasta números aleatorios, salvo el daño de una bala que atraviesa y acierta.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Lo que se inclina por tick: de recto a asomado en un cuarto de segundo.</summary>
        public const double LeanStep = 0.2;
        /// <summary>Asomado no se anda deprisa.</summary>
        public const double LeanWalk = 1.5;
        /// <summary>Distancia que la cabeza guarda con la pared al asomarse.</summary>
        private const double LeanGap = 0.2;
        /// <summary>Media anchura de lo que enseña quien se asoma: cabeza y hombro.</summary>
        public const double LeanWidth = 0.22;

        /// <summary>Cinco segundos de aire; con el aire agotado hay que recuperar la mitad antes de repetir.</summary>
        public const double BreathUse = 1.0 / (5 * TicksPerSecond);
        public const double BreathGain = 1.0 / (7 * TicksPerSecond);
        public const double BreathSpread = 0.6;

        public const double MeleeReach = 1.9;
        public const int MeleeTicks = 18;
        public const double MeleeDamage = 60.0;

        public const double ShockReach = 8.0;
        public const double ShellShockReach = 14.0;
        public const int ShockTicks = 80;

        public const double HeatCooling = 0.003;
        /// <summary>Recalentada, no dispara hasta bajar de aquí.</summary>
        public const double HeatResume = 0.35;

        /// <summary>Daño que conserva una bala de fusil tras una barricada de madera.</summary>
        public const double WoodKeep = 0.5;

        /// <summary>Se asoma hacia donde pide si nada se lo impide; la cabeza nunca entra en un muro.</summary>
        private void UpdateLean(Soldier s, bool allowed)
        {
            double wanted = allowed ? Math.Max(-1.0, Math.Min(1.0, s.Intent.Lean)) : 0.0;
            if (wanted == 0.0 && s.Lean == 0.0) return;
            double next = s.Lean + Math.Max(-LeanStep, Math.Min(LeanStep, wanted - s.Lean));
            if (Math.Abs(next) < 1e-6) next = 0.0;
            if (next != 0.0)
            {
                double side = next > 0.0 ? 1.0 : -1.0;
                double free = World.Reach(s.X, s.Y, -s.LookY * side, s.LookX * side, Soldier.LeanReach + LeanGap) - LeanGap;
                next = side * Math.Min(Math.Abs(next), Math.Max(0.0, free / Soldier.LeanReach));
            }
            s.Lean = next;
        }

        /// <summary>
        /// Desde un punto se ve a ese soldado: el cuerpo o, si se asoma, la cabeza. Devuelve lo que se ve. Quien se asoma
        /// para disparar se puede alcanzar por donde asoma: sin esto tiraría sin riesgo desde detrás de la esquina.
        /// </summary>
        public static bool Exposes(World world, double fromX, double fromY, Soldier t, out double x, out double y)
        {
            x = t.X;
            y = t.Y;
            if (world.LineOfSight(fromX, fromY, x, y)) return true;
            if (t.Lean == 0.0) return false;
            x = t.EyeX;
            y = t.EyeY;
            return world.LineOfSight(fromX, fromY, x, y);
        }

        /// <summary>Contiene la respiración quien apunta quieto y con aire.</summary>
        private void UpdateBreath(Soldier s, bool aiming)
        {
            s.HoldingBreath = s.Intent.HoldBreath && aiming && s.Speed < 0.5 && !s.OutOfBreath && !s.Winded;
            s.Breath = Math.Max(0.0, Math.Min(1.0, s.Breath + (s.HoldingBreath ? -BreathUse : BreathGain)));
            if (s.Breath <= 0.0) s.OutOfBreath = true;
            else if (s.Breath >= 0.5) s.OutOfBreath = false;
        }

        public bool Shocked(Soldier s)
        {
            return Tick < s.ShockUntil;
        }

        /// <summary>Una explosión cerca aturde: menos pulso y paso más lento unos segundos.</summary>
        private void Shock(Soldier t, Grenade g, double distance)
        {
            double near = 1.0 - distance / (g.Shell ? ShellShockReach : ShockReach);
            if (near > 0.0) t.ShockUntil = Math.Max(t.ShockUntil, Tick + (int)(ShockTicks * near));
        }

        public bool CanStrike(Soldier s)
        {
            return s.Alive && !s.Surrendered && s.Riding < 0 && !s.Prone && !Planted(s) && !Airborne(s) && s.Dragging < 0
                && Tick - s.MeleeTick >= MeleeTicks;
        }

        /// <summary>A quién alcanzaría un golpe ahora: el adversario más cercano que tiene delante, o null.</summary>
        public Soldier StrikeTarget(Soldier s)
        {
            Soldier best = null;
            double nearest = MeleeReach;
            foreach (Soldier t in Soldiers)
            {
                if (t.Side == s.Side || !t.Alive || t.Surrendered || t.Riding >= 0) continue;
                double dx = t.X - s.X, dy = t.Y - s.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d >= nearest || (d > 0.3 && (dx * s.LookX + dy * s.LookY) / d < 0.75)) continue;
                if (Math.Abs(World.Ground(t.X, t.Y) - World.Ground(s.X, s.Y)) > 1.2 || !World.LineOfSight(s.X, s.Y, t.X, t.Y)) continue;
                nearest = d;
                best = t;
            }
            return best;
        }

        /// <summary>Culatazo: corta la recarga y retrasa el disparo. Por la espalda hace el doble.</summary>
        private void Strike(Soldier s)
        {
            if (!CanStrike(s)) return;
            s.MeleeTick = Tick;
            s.ReloadUntil = 0;
            s.NextShotTick = Math.Max(s.NextShotTick, Tick + MeleeTicks);
            s.Steady = 0.0;
            s.Fatigue = Math.Min(1.0, s.Fatigue + 0.05);
            s.BandageProgress = 0;
            s.BandageTarget = -1;
            Soldier t = StrikeTarget(s);
            Metrics.Strikes++;
            Events.Add(new GameEvent(Tick, GameEvent.Melee, s.Id, t == null ? -1 : t.Id, s.X + s.LookX, s.Y + s.LookY));
            if (t == null) return;
            bool behind = t.LookX * s.LookX + t.LookY * s.LookY > 0.5;
            t.PendingDamage += MeleeDamage * (behind ? 2.0 : 1.0);
            t.PendingFrom = s.Id;
            t.Suppression = Math.Min(1.0, t.Suppression + 0.4);
            Events.Add(new GameEvent(Tick, GameEvent.Hit, t.Id, s.Id, t.X, t.Y));
        }

        private static void Cool(Soldier s)
        {
            if (s.Heat <= 0.0) return;
            s.Heat = Math.Max(0.0, s.Heat - HeatCooling);
            if (s.Heat < HeatResume) s.Overheated = false;
        }

        private static void Warm(Soldier s)
        {
            if (s.Slot != 0 || s.Primary.HeatPerShot <= 0.0) return;
            s.Heat = Math.Min(1.0, s.Heat + s.Primary.HeatPerShot);
            if (s.Heat >= 1.0) s.Overheated = true;
        }

        /// <summary>El jefe de escuadra más adelantado toca el silbato al empezar el asalto general.</summary>
        private void Whistle(Commander c)
        {
            if (c.WhistleTick != Tick) return;
            Soldier first = null;
            foreach (Squad q in c.Squads)
            {
                if (!q.Committed) continue;
                Soldier leader = Soldiers[q.LeaderId];
                if (leader.Alive && (first == null || (leader.X - first.X) * (leader.Side == 0 ? 1.0 : -1.0) > 0.0)) first = leader;
            }
            if (first == null) return;
            Metrics.Charges++;
            Events.Add(new GameEvent(Tick, GameEvent.Whistle, first.Id, first.Side, first.X, first.Y));
        }

        // ---- alambradas ------------------------------------------------------------------------

        public const int WireTarget = 3000;

        /// <summary>Alambrada que este Ingeniero puede cortar ahora, o -1.</summary>
        public int WireSite(Soldier s)
        {
            if (!s.Alive || s.Kind != Arsenal.Engineer || s.Riding >= 0) return -1;
            int best = -1;
            double nearest = Wire.CutReach;
            for (int i = 0; i < World.Wires.Length; i++)
            {
                double d = World.Wires[i].DistanceTo(s.X, s.Y);
                if (World.Wires[i].Cut || d > nearest) continue;
                nearest = d;
                best = i;
            }
            return best;
        }

        private void FinishWire(Soldier s)
        {
            if (s.RebuildProgress < Wire.CutTicks) return;
            int index = s.RebuildTarget - WireTarget;
            s.RebuildProgress = 0;
            s.RebuildTarget = -1;
            s.Intent.Rebuild = false;
            if (s.Alive) CutWire(index, s.Id);
        }

        private void CutWire(int index, int by)
        {
            Wire w = World.Wires[index];
            if (w.Cut) return;
            World.CutWire(w, true);
            Metrics.WiresCut++;
            Events.Add(new GameEvent(Tick, GameEvent.WireCut, by, index, (w.X0 + w.X1) / 2.0, (w.Y0 + w.Y1) / 2.0));
            foreach (Soldier t in Soldiers) t.Mind.RepathTick = Tick;
        }

        /// <summary>Una explosión abre las alambradas que tiene muy cerca.</summary>
        private void BlastWires(Grenade g)
        {
            for (int i = 0; i < World.Wires.Length; i++)
                if (!World.Wires[i].Cut && World.Wires[i].DistanceTo(g.X, g.Y) <= (g.Shell ? 3.5 : 2.0)) CutWire(i, g.Owner);
        }

        private void SyncClose(StateCodec c)
        {
            int count = c.Whole(World.Wires.Length);
            for (int i = 0; i < count; i++)
            {
                bool had = i < World.Wires.Length && World.Wires[i].Cut;
                bool cut = c.Flag(had);
                if (!c.Writing() && i < World.Wires.Length) World.CutWire(World.Wires[i], cut);
            }
        }
    }
}
