using System;

namespace Frente.Core
{
    /// <summary>
    /// Ánimo de la escuadra y rendición. Todo sale de lo que el soldado vive y percibe: compañeros a su lado,
    /// el jefe cerca, el fuego que recibe y los enemigos que ve.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Lo que tarda en entregarse: en ese tiempo los suyos aún pueden rescatarlo.</summary>
        public const int SurrenderTicks = 6 * TicksPerSecond;
        public const double RallyRange = 15.0;
        public const double MateRange = 22.0;

        /// <summary>Cada medio segundo: el jefe cercano rehace a los suyos y quedarse solo bajo el fuego desgasta.</summary>
        private void Cohesion(Squad q)
        {
            foreach (Soldier s in q.Members)
            {
                if (!s.Alive || s.Riding >= 0) continue;
                bool led = false, alone = true;
                foreach (Soldier m in q.Members)
                {
                    if (m == s || !m.Alive || m.Surrendered) continue;
                    double d = DistanceSquared(s.X, s.Y, m.X, m.Y);
                    if (d < MateRange * MateRange) alone = false;
                    if (m.Id == q.LeaderId && !m.Mind.Shaken && d < RallyRange * RallyRange) led = true;
                }
                double change = (led ? 0.004 : 0.0) - (alone && s.Suppression > 0.3 ? 0.008 : 0.0) - (s.Winded ? 0.002 : 0.0);
                s.Morale = Math.Max(0.0, Math.Min(1.0, s.Morale + change));
            }
        }

        /// <summary>
        /// Se entrega quien ya no puede más: sin ánimo, herido o sin munición, solo y con dos enemigos encima a la vista.
        /// Solo los bots: el jugador decide por sí mismo.
        /// </summary>
        private bool GivesUp(Soldier s)
        {
            if (!s.Mind.Shaken || s.Riding >= 0 || (s.Health >= 45.0 && !s.PrimaryDry) || s.Temper > 0.6) return false;
            int near = 0;
            for (int e = 0; e < s.Knowledge.Tick.Length; e++)
                if (s.Knowledge.Visible[e] && DistanceSquared(s.X, s.Y, s.Knowledge.X[e], s.Knowledge.Y[e]) < 20.0 * 20.0) near++;
            return near >= 2 && !FriendWithin(s, MateRange);
        }

        private bool FriendWithin(Soldier s, double range)
        {
            foreach (Soldier f in Soldiers)
                if (f != s && f.Side == s.Side && f.Alive && !f.Surrendered && DistanceSquared(s.X, s.Y, f.X, f.Y) < range * range) return true;
            return false;
        }

        /// <summary>Con los brazos en alto: ni anda ni dispara. Si llegan los suyos, vuelve a la lucha; si no, queda prisionero.</summary>
        private void UpdateSurrenders()
        {
            foreach (Soldier s in Soldiers)
            {
                if (!s.Surrendered) continue;
                if (!s.Alive || s.ControllerId != Soldier.AiController || FriendWithin(s, 8.0))
                {
                    s.SurrenderUntil = 0;
                    if (s.Alive) s.Morale = Math.Max(s.Morale, 0.4);
                    continue;
                }
                if (Tick < s.SurrenderUntil) continue;
                s.SurrenderUntil = 0;
                s.Alive = false;
                s.Deaths++;
                s.DownedAt = -1;
                s.Speed = s.VelX = s.VelY = 0.0;
                s.RespawnTick = Tick + 100;
                Undeploy(s);
                Metrics.Surrenders++;
                Squads[ViewIndex(s)].LossesSinceOrder++;
                Events.Add(new GameEvent(Tick, GameEvent.Surrendered, s.Id, -1, s.X, s.Y));
            }
        }

        /// <summary>
        /// Calidad de las decisiones de un bot: -1 torpe, 0 normal, 1 hábil. Solo cambia para los enemigos del jugador
        /// y nunca da información: afecta a la reacción y a si espera a que le cubran para saltar.
        /// </summary>
        private int SkillOf(Soldier s)
        {
            if (humanSide < 0 || s.Side == humanSide) return 0;
            return difficulty <= 0 ? -1 : difficulty >= 2 ? 1 : 0;
        }
    }
}
