using System;

namespace Frente.Core
{
    /// <summary>
    /// Único punto donde la verdad del escenario se convierte en conocimiento de un soldado.
    /// La IA nunca consulta a los adversarios: solo lo que esta clase les haya dejado aprender.
    /// </summary>
    public sealed class Perception
    {
        public const double ViewRange = 65.0;
        public const double ViewCosine = 0.35;
        private const int ForgetTicks = 500;

        /// <summary>Parte del alcance que deja el tiempo que hace (1, despejado).</summary>
        public double Sight = 1.0, Hearing = 1.0;

        private readonly World world;
        private readonly Rng rng;

        public Perception(World world, Rng rng)
        {
            this.world = world;
            this.rng = rng;
        }

        public void Observe(Soldier observer, Soldier[] soldiers, int tick)
        {
            Knowledge k = observer.Knowledge;
            foreach (Soldier enemy in soldiers)
            {
                if (enemy.Side == observer.Side) continue;
                int id = enemy.Id;
                bool sees = enemy.Alive && !enemy.Surrendered && CanSee(observer, enemy, tick) && (k.Visible[id] || Notices(observer, enemy, tick));
                if (sees)
                {
                    if (!k.Visible[id]) k.SeenSince[id] = tick;
                    k.Visible[id] = true;
                    k.Learn(id, enemy.X, enemy.Y, tick, 1.0);
                    continue;
                }
                k.Visible[id] = false;
                if (k.Tick[id] < 0) continue;
                k.Confidence[id] *= 0.985;
                // Mira donde lo recordaba y ya no está: pierde confianza deprisa.
                if (Looks(observer, k.X[id], k.Y[id], 60.0) && world.LineOfSight(observer.X, observer.Y, k.X[id], k.Y[id]))
                {
                    k.Confidence[id] *= 0.8;
                }
                if (k.Confidence[id] < 0.12 || tick - k.Tick[id] > ForgetTicks) k.Forget(id);
            }
        }

        private static bool Looks(Soldier s, double x, double y, double range)
        {
            double dx = x - s.X;
            double dy = y - s.Y;
            double d = Math.Sqrt(dx * dx + dy * dy);
            if (d > range) return false;
            return d < 5.0 || (dx * s.LookX + dy * s.LookY) / d >= ViewCosine;
        }

        private bool CanSee(Soldier observer, Soldier enemy, int tick)
        {
            if (enemy.Enclosed || !Looks(observer, enemy.X, enemy.Y, ViewRange * Sight)) return false;
            if (!world.LineOfSight(observer.X, observer.Y, enemy.X, enemy.Y)) return false;
            bool gaveAway = tick - enemy.LastShotTick < 40;
            if (enemy.Crouched && !gaveAway)
            {
                double dx = enemy.X - observer.X;
                double dy = enemy.Y - observer.Y;
                bool close = dx * dx + dy * dy < 64.0;
                if (!close && world.CoverAgainst(enemy.X, enemy.Y, observer.X, observer.Y) > 0) return false;
            }
            return true;
        }

        private bool Notices(Soldier observer, Soldier enemy, int tick)
        {
            double dx = enemy.X - observer.X;
            double dy = enemy.Y - observer.Y;
            double chance = Math.Max(0.06, 1.1 - Math.Sqrt(dx * dx + dy * dy) / (ViewRange * Sight));
            if (enemy.Crouched) chance *= 0.5;
            if (enemy.Prone) chance *= 0.5;
            if (enemy.Speed > 2.0) chance *= 1.3;
            if (tick - enemy.LastShotTick < 20) chance *= 2.0;
            return rng.NextDouble() < chance;
        }

        /// <summary>Un disparo se oye, pero solo da una posición aproximada.</summary>
        public void Hear(Soldier shooter, Soldier[] soldiers, int tick)
        {
            foreach (Soldier s in soldiers)
            {
                if (s.Side == shooter.Side || !s.Alive) continue;
                double dx = shooter.X - s.X;
                double dy = shooter.Y - s.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 120.0 * Hearing) continue;
                Knowledge k = s.Knowledge;
                if (k.Tick[shooter.Id] >= 0 && k.Confidence[shooter.Id] > 0.4) continue;
                double error = 3.0 + d * 0.12;
                double hx = shooter.X + rng.NextCentered() * error;
                double hy = shooter.Y + rng.NextCentered() * error;
                // Con cada disparo afina de dónde viene. Antes cada uno cambiaba la posición entera y el que lo oía
                // cambiaba de cobertura una y otra vez.
                if (k.Tick[shooter.Id] >= 0 && tick - k.Tick[shooter.Id] < 200)
                {
                    hx = k.X[shooter.Id] * 0.65 + hx * 0.35;
                    hy = k.Y[shooter.Id] * 0.65 + hy * 0.35;
                }
                k.Learn(shooter.Id, hx, hy, tick, 0.35);
            }
        }

        /// <summary>Los miembros próximos de una escuadra se cuentan lo que saben, con algo de pérdida.</summary>
        public void Share(Squad squad, int tick)
        {
            foreach (Soldier from in squad.Members)
            {
                if (!from.Alive) continue;
                foreach (Soldier to in squad.Members)
                {
                    if (to == from || !to.Alive) continue;
                    double dx = to.X - from.X;
                    double dy = to.Y - from.Y;
                    if (dx * dx + dy * dy > 35.0 * 35.0) continue;
                    Knowledge a = from.Knowledge;
                    Knowledge b = to.Knowledge;
                    for (int e = 0; e < a.Tick.Length; e++)
                    {
                        if (a.Tick[e] < 0 || a.Confidence[e] < 0.5 || tick - a.Tick[e] > 60) continue;
                        if (b.Visible[e] || b.Tick[e] >= a.Tick[e] - 20) continue;
                        b.Learn(e, a.X[e], a.Y[e], a.Tick[e], a.Confidence[e] * 0.85);
                    }
                }
            }
        }
    }
}
