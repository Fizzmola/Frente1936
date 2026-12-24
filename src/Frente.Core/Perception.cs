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

        /// <summary>Lo que hay que distinguir a alguien para reconocerlo. Con 0,8 se tarda de media lo mismo que antes.</summary>
        public const double Recognized = 0.8;
        private const double SuspectAt = 0.35;
        private const double SightLoss = 0.1;
        /// <summary>Retraso al sorprender a quien estaba en calma o solo sospechaba.</summary>
        public const int CalmSurprise = 30;
        public const int SuspectSurprise = 12;
        /// <summary>El aviso tarda un segundo y se oye a esta distancia; la mitad si hay un muro en medio.</summary>
        public const int ShoutDelay = Simulation.TicksPerSecond;
        public const double ShoutRange = 50.0;
        /// <summary>A qué distancia se oye correr, andar, ir agachado y arrastrarse.</summary>
        public const double RunNoise = 28.0;
        public const double WalkNoise = 12.0;
        public const double CrouchNoise = 5.0;
        public const double ProneNoise = 3.0;

        /// <summary>Parte del alcance normal a la que se ve con el tiempo que hace. Una bengala devuelve el alcance entero.</summary>
        public double Sight = 1.0;
        /// <summary>De donde salen el humo y las bengalas; sin ella no hay ni unas ni otras.</summary>
        public Simulation Conditions;
        public bool Gradual = true;
        public bool Alerts = true;
        /// <summary>Avisos dados desde el último paso, para contarlos y que se oigan.</summary>
        public readonly System.Collections.Generic.List<Soldier> Shouts = new System.Collections.Generic.List<Soldier>();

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
            if (k.ShoutTick > 0 && tick >= k.ShoutTick) Shout(observer, soldiers, tick);
            foreach (Soldier enemy in soldiers)
            {
                if (enemy.Side == observer.Side) continue;
                int id = enemy.Id;
                bool inSight = enemy.Alive && !enemy.Surrendered && CanSee(observer, enemy, tick);
                bool sees = inSight && (k.Visible[id] || (Gradual ? Recognizes(observer, enemy, tick) : Notices(observer, enemy, tick)));
                if (!inSight) k.Sight[id] = Math.Max(0.0, k.Sight[id] - SightLoss);
                if (sees)
                {
                    if (!k.Visible[id]) k.SeenSince[id] = tick + Surprise(k, id, tick);
                    k.AlarmTick = tick;
                    k.Visible[id] = true;
                    // De quien se asoma por una esquina se sabe dónde tiene la cabeza, no el cuerpo escondido.
                    double seenX, seenY;
                    Simulation.Exposes(world, observer.EyeX, observer.EyeY, enemy, out seenX, out seenY);
                    if (enemy.Lean == 0.0) k.Learn(id, enemy.X, enemy.Y, tick, 1.0);
                    else k.Learn(id, seenX, seenY, tick, 1.0);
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
            double range = Sight >= 1.0 || Conditions != null && Conditions.Lit(enemy.X, enemy.Y) ? ViewRange : ViewRange * Sight;
            if (!Looks(observer, enemy.X, enemy.Y, range)) return false;
            if (!Simulation.Exposes(world, observer.EyeX, observer.EyeY, enemy, out _, out _)) return false;
            if (Conditions != null && Conditions.Smoked(observer.X, observer.Y, enemy.X, enemy.Y)) return false;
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

        /// <summary>Con la alarma dada no hay sorpresa. En calma se tarda en reaccionar y, un segundo después, se avisa.</summary>
        private int Surprise(Knowledge k, int id, int tick)
        {
            if (!Alerts) return 0;
            int alert = k.Alert(tick);
            if (alert == 2) return 0;
            k.ShoutTick = tick + ShoutDelay;
            k.ShoutAbout = id;
            return alert == 1 ? SuspectSurprise : CalmSurprise;
        }

        /// <summary>La voz de alarma: los compañeros que la oyen dejan de estar en calma y saben más o menos dónde.</summary>
        private void Shout(Soldier from, Soldier[] soldiers, int tick)
        {
            Knowledge a = from.Knowledge;
            int id = a.ShoutAbout;
            a.ShoutTick = 0;
            a.ShoutAbout = -1;
            if (id < 0 || a.Tick[id] < 0) return;
            Shouts.Add(from);
            foreach (Soldier s in soldiers)
            {
                if (s == from || s.Side != from.Side || !s.Alive || s.Surrendered) continue;
                double dx = s.X - from.X;
                double dy = s.Y - from.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > ShoutRange || (d > ShoutRange / 2.0 && !world.LineOfSight(s.X, s.Y, from.X, from.Y))) continue;
                Knowledge b = s.Knowledge;
                b.AlarmTick = tick;
                double error = 2.0 + d * 0.1;
                double x = a.X[id] + rng.NextCentered() * error;
                double y = a.Y[id] + rng.NextCentered() * error;
                if (b.Tick[id] < 0) b.Learn(id, x, y, tick, 0.4);
            }
        }

        /// <summary>
        /// Distinguir lleva tiempo: cada mirada suma según distancia, postura, movimiento y experiencia de quien mira,
        /// y al perderlo de vista se va olvidando. A medio camino solo sospecha y mira hacia allí.
        /// </summary>
        private bool Recognizes(Soldier observer, Soldier enemy, int tick)
        {
            Knowledge k = observer.Knowledge;
            int id = enemy.Id;
            double before = k.Sight[id];
            double gain = Clarity(observer, enemy, tick) * (0.75 + 0.5 * observer.Experience) * (0.6 + 0.8 * rng.NextDouble());
            k.Sight[id] = Math.Min(1.0, before + gain);
            if (k.Sight[id] >= Recognized) return true;
            if (before < SuspectAt && k.Sight[id] >= SuspectAt)
                k.Suspect(enemy.X + rng.NextCentered() * 6.0, enemy.Y + rng.NextCentered() * 6.0, tick);
            return false;
        }

        /// <summary>
        /// Correr se oye; agacharse casi no. Solo da un sitio aproximado, con la mitad de alcance tras un muro o si a
        /// quien escucha le están disparando. Los disparos van aparte, en <see cref="Hear"/>.
        /// </summary>
        public void Footsteps(Soldier[] soldiers, int tick)
        {
            foreach (Soldier walker in soldiers)
            {
                if (!walker.Alive || walker.Riding >= 0 || walker.Surrendered || walker.Speed < 0.5) continue;
                double noise = world.InWire(walker.X, walker.Y) ? Wire.Noise : walker.Prone ? ProneNoise : walker.Crouched ? CrouchNoise : walker.Speed > 3.5 ? RunNoise : WalkNoise;
                foreach (Soldier s in soldiers)
                {
                    if (s.Side == walker.Side || !s.Alive || s.Surrendered) continue;
                    double dx = walker.X - s.X;
                    double dy = walker.Y - s.Y;
                    if (dx * dx + dy * dy > noise * noise) continue;
                    Knowledge k = s.Knowledge;
                    if (k.Visible[walker.Id] || (k.Tick[walker.Id] >= 0 && k.Confidence[walker.Id] > 0.3)) continue;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > noise / 2.0 && (s.Suppression > 0.2 || !world.LineOfSight(s.X, s.Y, walker.X, walker.Y))) continue;
                    double error = 1.5 + d * 0.15;
                    double x = walker.X + rng.NextCentered() * error;
                    double y = walker.Y + rng.NextCentered() * error;
                    k.Learn(walker.Id, x, y, tick, 0.3);
                    k.Suspect(x, y, tick);
                }
            }
        }

        private bool Notices(Soldier observer, Soldier enemy, int tick)
        {
            return rng.NextDouble() < Clarity(observer, enemy, tick);
        }

        private static double Clarity(Soldier observer, Soldier enemy, int tick)
        {
            double dx = enemy.X - observer.X;
            double dy = enemy.Y - observer.Y;
            double chance = Math.Max(0.06, 1.1 - Math.Sqrt(dx * dx + dy * dy) / ViewRange);
            if (enemy.Crouched) chance *= 0.5;
            if (enemy.Prone) chance *= 0.5;
            if (enemy.Speed > 2.0) chance *= 1.3;
            if (tick - enemy.LastShotTick < 20) chance *= 2.0;
            return chance;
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
                if (d > 120.0) continue;
                Knowledge k = s.Knowledge;
                k.AlarmTick = tick;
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
                        b.AlarmTick = tick;
                    }
                }
            }
        }
    }
}
