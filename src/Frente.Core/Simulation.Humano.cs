using System;

namespace Frente.Core
{
    /// <summary>Pulso y piernas de los bots en los mapas v2. Las mismas reglas para los dos bandos; el jugador no pasa por aquí.</summary>
    public sealed partial class Simulation
    {
        /// <summary>Lo que pierde y lo que gana de velocidad en un paso, en metros por segundo.</summary>
        private const double Push = 0.75, Brake = 1.5;
        /// <summary>Pasos en que el error de recién visto se queda en un tercio.</summary>
        public const double AimSettle = 26.0;

        /// <summary>
        /// Error de mano de un bot, en radianes: grande al descubrir al blanco, menor según lo sigue viendo y nunca perfecto. Crece
        /// si el blanco cruza deprisa o si tira andando. 'lean' es hacia dónde se le va: las primeras balas pasan a un lado
        /// y se van acercando.
        /// </summary>
        private double AiHand(Soldier s, out double lean)
        {
            Soldier target = null;
            double best = 0.96, distance = 1.0;
            foreach (Soldier t in Soldiers)
            {
                if (t.Side == s.Side || !t.Alive || !s.Knowledge.Visible[t.Id]) continue;
                double dx = t.X - s.X, dy = t.Y - s.Y, d = Math.Max(0.5, Math.Sqrt(dx * dx + dy * dy)), facing = (dx * s.LookX + dy * s.LookY) / d;
                if (facing <= best) continue;
                best = facing;
                distance = d;
                target = t;
            }
            double skill = AiError(s), hand = 0.085 + 0.055 * (1.0 - s.Experience);
            lean = 0.0;
            // A quien no ve le tira a bulto.
            if (target == null) return (hand + 0.05) * skill;
            double fresh = Math.Exp(-(Tick - s.Knowledge.SeenSince[target.Id]) / AimSettle);
            double across = Math.Abs(target.VelX * s.LookY - target.VelY * s.LookX);
            hand += 0.10 * fresh + 0.045 * Math.Min(1.0, across / 4.0);
            // Al lado no hay quien falle por el pulso: lo que se tarda es en encarar.
            hand *= Math.Min(1.25, 0.8 + distance / 90.0);
            lean = 0.075 * fresh * (BotBrain.Quirk(s.Id, target.Id + s.Knowledge.SeenSince[target.Id]) < 0.0 ? -1.0 : 1.0) * skill;
            return hand * skill;
        }

        /// <summary>
        /// Arranca, frena y dobla como alguien con peso: la velocidad cambia poco a poco y en los giros cerrados se afloja.
        /// Devuelve el desplazamiento de este paso.
        /// </summary>
        private void Stride(Soldier s, double dirX, double dirY, double limit, out double stepX, out double stepY)
        {
            limit *= 1.0 + 0.06 * BotBrain.Quirk(s.Id, 7);
            double speed = Math.Sqrt(s.VelX * s.VelX + s.VelY * s.VelY);
            if (speed > 1.0)
            {
                double along = (s.VelX * dirX + s.VelY * dirY) / speed;
                // En una esquina estrecha no hay sitio para abrirse: gira sobre los pies.
                if (along < 0.9 && World.IsNarrow(World.CellAt(s.X, s.Y)))
                {
                    double keep = Math.Max(0.35, along) * speed;
                    s.VelX = dirX * keep;
                    s.VelY = dirY * keep;
                }
                else if (along < 0.7) limit = Math.Max(1.4, limit * Math.Max(0.4, along + 0.2));
            }
            double wx = dirX * limit - s.VelX, wy = dirY * limit - s.VelY, n = Math.Sqrt(wx * wx + wy * wy);
            double most = s.VelX * dirX + s.VelY * dirY > limit ? Brake : Push;
            if (n > most) { wx *= most / n; wy *= most / n; }
            stepX = (s.VelX + wx) / TicksPerSecond;
            stepY = (s.VelY + wy) / TicksPerSecond;
        }

        /// <summary>Se vuelve deprisa al principio y afina al final; nadie se encara de un tirón.</summary>
        private static void TurnLikeABody(Soldier s, double x, double y)
        {
            double off = Math.Atan2(s.LookX * y - s.LookY * x, s.LookX * x + s.LookY * y), most = Math.Max(0.03, Math.Min(0.26, Math.Abs(off) * 0.3));
            if (Math.Abs(off) <= most) { s.LookX = x; s.LookY = y; return; }
            double a = off > 0.0 ? most : -most, c = Math.Cos(a), k = Math.Sin(a), lx = s.LookX * c - s.LookY * k, ly = s.LookX * k + s.LookY * c, n = Math.Sqrt(lx * lx + ly * ly);
            s.LookX = lx / n;
            s.LookY = ly / n;
        }
    }
}
