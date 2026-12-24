using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Marca visible en el HUD de un bando: un enemigo señalado y hasta cuándo.</summary>
    public sealed class SpotMark
    {
        public int Target;
        public int Side;
        public int Spotter;
        public int Until;
    }

    /// <summary>
    /// Revisión 5: marcar enemigos, como el «spotting» de Battlefield pero sin radio de 1936. Quien marca debe tener
    /// al enemigo delante, a la vista y a menos de SpotRange. La marca solo llega a los compañeros de su escuadra a
    /// menos de SpotShare (a voces), con la posición de ese momento: la IA no gana información que nadie haya visto.
    /// Los francotiradores bot avisan igual de lo que ven. El HUD muestra las marcas del bando durante SpotTicks.
    /// </summary>
    public sealed partial class Simulation
    {
        public const double SpotRange = 150.0;
        public const double SpotShare = 60.0;
        public const double SpotCone = 0.9945; // coseno de unos 6 grados
        public const int SpotTicks = 8 * TicksPerSecond;
        public const int SniperCallTicks = 5 * TicksPerSecond;

        /// <summary>No se guardan: solo dibujan el HUD y caducan en segundos.</summary>
        public readonly List<SpotMark> Spots = new List<SpotMark>();

        /// <summary>Enemigo vivo más centrado en la mirada de s, con línea de vista y al alcance; -1 si no hay.</summary>
        public int SpotTarget(Soldier s)
        {
            int best = -1;
            double bestCos = SpotCone;
            double n = Math.Sqrt(s.LookX * s.LookX + s.LookY * s.LookY);
            if (n < 1e-6) return -1;
            foreach (Soldier e in Soldiers)
            {
                if (!e.Alive || e.Side == s.Side) continue;
                double dx = e.X - s.X, dy = e.Y - s.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 1.0 || d > SpotRange) continue;
                double cos = (dx * s.LookX + dy * s.LookY) / (d * n);
                if (cos < bestCos || !World.LineOfSight(s.EyeX, s.EyeY, e.X, e.Y)) continue;
                bestCos = cos;
                best = e.Id;
            }
            return best;
        }

        /// <summary>El jugador marca lo que tiene delante. Devuelve el marcado o -1.</summary>
        public int Spot(int controllerId, int soldierId)
        {
            Soldier s = Soldiers[soldierId];
            if (controllerId == Soldier.AiController || s.ControllerId != controllerId || !s.Alive) return -1;
            int target = SpotTarget(s);
            if (target >= 0) Mark(s, target);
            return target;
        }

        private void Mark(Soldier spotter, int target, double confidence = 0.8, double share = SpotShare)
        {
            Soldier e = Soldiers[target];
            foreach (Soldier m in Soldiers)
            {
                if (m == spotter || !m.Alive || m.Side != spotter.Side || m.SquadIndex != spotter.SquadIndex) continue;
                if (DistanceSquared(m.X, m.Y, spotter.X, spotter.Y) > share * share) continue;
                if (m.Knowledge.Visible[target] || m.Knowledge.Tick[target] >= Tick) continue;
                m.Knowledge.Learn(target, e.X, e.Y, Tick, confidence);
            }
            Spots.RemoveAll(k => k.Target == target && k.Side == spotter.Side);
            Spots.Add(new SpotMark { Target = target, Side = spotter.Side, Spotter = spotter.Id, Until = Tick + SpotTicks });
            Metrics.Spots++;
            Events.Add(new GameEvent(Tick, GameEvent.Spotted, target, spotter.Id, e.X, e.Y));
        }

        /// <summary>Los francotiradores bot avisan a su escuadra del enemigo visible más cercano.</summary>
        private void SniperCallouts()
        {
            Spots.RemoveAll(k => Tick >= k.Until || !Soldiers[k.Target].Alive);
            if (Tick % SniperCallTicks != 0) return;
            foreach (Soldier s in Soldiers)
            {
                if (!s.Alive || s.Kind != Arsenal.Sniper || s.ControllerId != Soldier.AiController || s.Riding >= 0) continue;
                int best = -1;
                double bestD = SpotRange * SpotRange;
                for (int e = 0; e < s.Knowledge.Visible.Length; e++)
                {
                    if (!s.Knowledge.Visible[e] || !Soldiers[e].Alive) continue;
                    double d = DistanceSquared(s.X, s.Y, Soldiers[e].X, Soldiers[e].Y);
                    if (d >= bestD) continue;
                    bestD = d;
                    best = e;
                }
                if (best >= 0) Mark(s, best, 0.45, 35.0);
            }
        }
    }
}
